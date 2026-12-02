using System.Buffers;
using System.Buffers.Binary;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;

namespace Shineway.Net;

/// <summary>
/// TCP 客户端：非 TLS 使用 SocketAsyncEventArgs，TLS 使用 SslStream。
/// 每次连接拥有独立的取消、接收和发送生命周期。
/// </summary>
public sealed class IocpSocketClient : IDisposable
{
    private readonly object _stateLock = new();
    private readonly BufferManager _bufferManager;
    private readonly SocketAsyncEventArgsPool _sendPool = new();
    private readonly IocpClientOptions _options;
    private readonly PerformanceMetrics _metrics = new();
    private readonly bool _enableMetrics;
    private Session? _session;
    private bool _isDisposed;

    private sealed class Session
    {
        public readonly Socket Socket;
        public readonly bool EnableTls;
        public readonly CancellationTokenSource Lifetime = new();
        public readonly SendFlowController Flow;
        public readonly SemaphoreSlim TlsWriter = new(1, 1);
        public readonly byte[]? PullHeader;
        public readonly int PullFrameLimit;
        public SslStream? SslStream;
        public IFrameParser? Parser;
        public SocketAsyncEventArgs? ReceiveArgs;
        public volatile bool Connected;
        public volatile bool Closed;
        public bool Accepted;
        // One reference for the client and one for ConnectAsync; each I/O adds its own.
        public int References = 2;
        public int ReceiveFinished;
        public int ReadingPullFrame;

        public Session(Socket socket, IocpClientOptions options, int? pullFrameLimit)
        {
            Socket = socket;
            EnableTls = options.EnableTls;
            Flow = new SendFlowController(options.MaxPendingSends);
            if (pullFrameLimit is { } limit)
            {
                PullHeader = new byte[sizeof(int)];
                PullFrameLimit = limit;
            }
        }
    }

    private sealed record SendOperation(Session Session, int Count);

    public bool IsConnected => Volatile.Read(ref _session) is { Connected: true, Closed: false };
    public PerformanceMetrics Metrics => _metrics;
    public EndPoint? RemoteEndPoint => GetEndPoint(remote: true);
    public EndPoint? LocalEndPoint => GetEndPoint(remote: false);

    public Action? OnConnected;
    public Action? OnDisconnected;
    /// <summary>接收数据仅在当前同步回调期间有效；需要保留时请复制。</summary>
    public Action<ReadOnlyMemory<byte>>? OnReceived;
    public Action<Exception>? OnError;

    public IocpSocketClient(IocpClientOptions? options = null)
    {
        _options = options ?? new IocpClientOptions();
        if (_options.MaxPendingSends <= 0) throw new ArgumentOutOfRangeException(nameof(options), "MaxPendingSends must be positive.");
        if (_options.PreallocatedSaeaCount < 0) throw new ArgumentOutOfRangeException(nameof(options), "PreallocatedSaeaCount must not be negative.");
        ValidateHandshakeTimeout(_options.TlsHandshakeTimeout);
        _enableMetrics = _options.EnableMetrics;
        _bufferManager = new BufferManager(_options.BufferSize);
        for (int i = 0; i < _options.PreallocatedSaeaCount; i++) _sendPool.Push(CreateSendArgs());
    }

    public Task<bool> ConnectAsync(string host, int port, CancellationToken cancellationToken = default)
        => ConnectCoreAsync(host, port, pullReceive: false, cancellationToken);

    /// <summary>连接后由调用者读取长度前缀帧。此连接不启动后台接收或触发 OnReceived。</summary>
    public Task<bool> ConnectForLengthPrefixedReceiveAsync(string host, int port, CancellationToken cancellationToken = default)
        => ConnectCoreAsync(host, port, pullReceive: true, cancellationToken);

    private async Task<bool> ConnectCoreAsync(string host, int port, bool pullReceive, CancellationToken cancellationToken)
    {
        Session session;
        lock (_stateLock)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            if (_session != null) throw new InvalidOperationException("已连接或正在连接");
            int? frameLimit = pullReceive ? _options.FrameParserMaxMessageSize : null;
            if (frameLimit is { } limit)
                ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit, nameof(IocpClientOptions.FrameParserMaxMessageSize));
            var socket = pullReceive ? new Socket(SocketType.Stream, ProtocolType.Tcp)
                : new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            try
            {
                socket.ConfigureHighPerformance();
                session = new Session(socket, _options, frameLimit);
                _session = session;
            }
            catch { socket.Dispose(); throw; }
        }

        try
        {
            _options.ConfigureSocket?.Invoke(session.Socket);
            using var connecting = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, session.Lifetime.Token);
            if (pullReceive) connecting.Token.ThrowIfCancellationRequested();
            await session.Socket.ConnectAsync(host, port, connecting.Token).ConfigureAwait(false);
            connecting.Token.ThrowIfCancellationRequested();
            if (!pullReceive) session.Parser = CreateFrameParser();
            if (session.EnableTls) await InitializeTlsAsync(session, host, connecting.Token).ConfigureAwait(false);

            lock (_stateLock)
            {
                if (session.Closed || _session != session || connecting.IsCancellationRequested) return false;
                session.Connected = true;
                session.Accepted = true;
                if (_enableMetrics) _metrics.RecordConnectionAccepted();
            }

            // Publish the connection before any receive can complete synchronously.
            try { OnConnected?.Invoke(); } catch (Exception ex) { SafeInvokeOnError(ex); }
            if (!pullReceive) StartReceiving(session);
            return !session.Closed;
        }
        catch (OperationCanceledException) { return false; }
        catch (Exception ex)
        {
            if (!session.Closed) SafeInvokeOnError(ex);
            return false;
        }
        finally
        {
            if (!session.Accepted) CloseSession(session);
            ReleaseSession(session);
        }
    }

    public bool Connect(string host, int port) => ConnectAsync(host, port).GetAwaiter().GetResult();

    /// <summary>读取一个长度前缀帧的载荷。返回 0 表示空帧，null 表示帧之间的正常 EOF。</summary>
    /// <remarks>每个连接同一时间只能有一个读取者。请在操作完成前保留目标内存供接收使用。</remarks>
    public async ValueTask<int?> ReceiveLengthPrefixedAsync(Memory<byte> destination, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var session = AcquireConnectedSession() ?? throw new InvalidOperationException("客户端未连接。");
        if (session.PullHeader is not { } header || Interlocked.CompareExchange(ref session.ReadingPullFrame, 1, 0) != 0)
        {
            ReleaseSession(session);
            throw new InvalidOperationException("当前连接未启用长度前缀读取，或已有读取正在进行。");
        }

        CancellationToken receivingToken = session.Lifetime.Token;
        CancellationTokenSource? linkedLifetime = null;
        bool readingStarted = false;
        try
        {
            if (cancellationToken.CanBeCanceled)
            {
                linkedLifetime = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, receivingToken);
                receivingToken = linkedLifetime.Token;
            }
            receivingToken.ThrowIfCancellationRequested();

            readingStarted = true;
            int receivedHeader = await ReadPullBytesAsync(session, header, receivingToken).ConfigureAwait(false);
            if (receivedHeader == 0)
            {
                CloseSession(session);
                return null;
            }
            if (receivedHeader != header.Length)
                throw new EndOfStreamException("长度前缀未完整接收。");

            int length = BinaryPrimitives.ReadInt32LittleEndian(header);
            if ((uint)length > (uint)Math.Min(session.PullFrameLimit, destination.Length))
                throw new InvalidDataException("载荷长度无效或超过接收上限。");
            if (await ReadPullBytesAsync(session, destination[..length], receivingToken).ConfigureAwait(false) != length)
                throw new EndOfStreamException("载荷未完整接收。");

            receivingToken.ThrowIfCancellationRequested();
            if (_enableMetrics) _metrics.RecordMessageReceived();
            return length;
        }
        catch (Exception ex) when (readingStarted)
        {
            bool canceled = receivingToken.IsCancellationRequested;
            bool reportError = !session.Closed && !canceled && ex is not OperationCanceledException;
            CloseSession(session);
            if (reportError) SafeInvokeOnError(ex);
            if (canceled && ex is not OperationCanceledException)
                throw new OperationCanceledException("长度前缀读取已取消。", ex, receivingToken);
            throw;
        }
        finally
        {
            linkedLifetime?.Dispose();
            Volatile.Write(ref session.ReadingPullFrame, 0);
            ReleaseSession(session);
        }
    }

    private async ValueTask<int> ReadPullBytesAsync(Session session, Memory<byte> destination, CancellationToken cancellationToken)
    {
        int received = 0;
        while (received < destination.Length)
        {
            int size = session.EnableTls
                ? await session.SslStream!.ReadAsync(destination[received..], cancellationToken).ConfigureAwait(false)
                : await session.Socket.ReceiveAsync(destination[received..], SocketFlags.None, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            if (size == 0) break;

            if (_enableMetrics) _metrics.RecordBytesReceived(size);
            received += size;
        }
        return received;
    }

    public void Disconnect()
    {
        Session? session;
        lock (_stateLock) session = _session;
        if (session != null) CloseSession(session);
    }

    private void CloseSession(Session session)
    {
        lock (_stateLock)
        {
            if (session.Closed) return;
            session.Closed = true;
            session.Connected = false;
            if (_session == session) _session = null;
        }

        // Abort I/O and waiters first. Their references keep parser/buffers alive until completion.
        try { session.Lifetime.Cancel(); } catch { }
        session.Flow.Dispose();
        try { session.Socket.Shutdown(SocketShutdown.Both); } catch { }
        try { session.Socket.Dispose(); } catch { }
        try { session.SslStream?.Dispose(); } catch { }
        try
        {
            if (session.Accepted)
            {
                if (_enableMetrics) _metrics.RecordConnectionClosed();
                try { OnDisconnected?.Invoke(); } catch (Exception ex) { SafeInvokeOnError(ex); }
            }
        }
        finally { ReleaseSession(session); }
    }

    private Session? AcquireConnectedSession()
    {
        lock (_stateLock)
        {
            if (_isDisposed || _session is not { Connected: true, Closed: false } session) return null;
            Interlocked.Increment(ref session.References);
            return session;
        }
    }

    private void ReleaseSession(Session session)
    {
        if (Interlocked.Decrement(ref session.References) != 0) return;
        if (session.ReceiveArgs is { } args)
        {
            args.Completed -= OnReceiveCompleted;
            _bufferManager.FreeBuffer(args);
            args.Dispose();
        }
        try { session.Parser?.Dispose(); } catch { }
        try { session.SslStream?.Dispose(); } catch { }
        session.Flow.Dispose();
        session.TlsWriter.Dispose();
        session.Lifetime.Dispose();
    }

    private EndPoint? GetEndPoint(bool remote)
    {
        var session = Volatile.Read(ref _session);
        if (session == null || session.Closed) return null;
        try { return remote ? session.Socket.RemoteEndPoint : session.Socket.LocalEndPoint; }
        catch (ObjectDisposedException) { return null; }
        catch (SocketException) { return null; }
    }

    private IFrameParser? CreateFrameParser() => _options.FrameParserMode switch
    {
        FrameParserMode.LengthPrefixed => new LengthPrefixedFrameParser(_options.FrameParserInitialCapacity, _options.FrameParserMaxMessageSize),
        FrameParserMode.Delimiter => new DelimiterFrameParser(_options.FrameParserDelimiter ?? [(byte)'\n'], _options.FrameParserInitialCapacity, _options.FrameParserMaxMessageSize),
        _ => null
    };

    private async Task InitializeTlsAsync(Session session, string targetHost, CancellationToken cancellationToken)
    {
        var stream = new SslStream(new NetworkStream(session.Socket, ownsSocket: false), leaveInnerStreamOpen: false, ValidateServerCertificate);
        lock (_stateLock)
        {
            if (session.Closed) { stream.Dispose(); throw new OperationCanceledException(cancellationToken); }
            session.SslStream = stream;
        }
        ValidateHandshakeTimeout(_options.TlsHandshakeTimeout);
        using var handshake = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        handshake.CancelAfter(_options.TlsHandshakeTimeout);
        await stream.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
        {
            TargetHost = targetHost,
            ClientCertificates = _options.ClientCertificates == null ? null : new X509CertificateCollection(_options.ClientCertificates),
            EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
            CertificateRevocationCheckMode = _options.CheckCertificateRevocation ? X509RevocationMode.Online : X509RevocationMode.NoCheck
        }, handshake.Token).ConfigureAwait(false);
    }

    private static void ValidateHandshakeTimeout(TimeSpan timeout)
    {
        if (timeout != Timeout.InfiniteTimeSpan && (timeout <= TimeSpan.Zero || timeout.TotalMilliseconds > uint.MaxValue - 1))
            throw new ArgumentOutOfRangeException(nameof(IocpClientOptions.TlsHandshakeTimeout));
    }

    private bool ValidateServerCertificate(object sender, X509Certificate? certificate, X509Chain? chain, SslPolicyErrors errors) =>
        _options.ServerCertificateValidationCallback?.Invoke(sender, certificate, chain, errors) ??
        (_options.AcceptAllCertificates || errors == SslPolicyErrors.None);

    private void StartReceiving(Session session)
    {
        lock (_stateLock)
        {
            if (session.Closed || _session != session) return;
            Interlocked.Increment(ref session.References);
        }
        if (session.EnableTls)
        {
            _ = TlsReceiveLoopAsync(session);
            return;
        }
        try
        {
            var args = new SocketAsyncEventArgs();
            session.ReceiveArgs = args;
            _bufferManager.SetBuffer(args);
            args.UserToken = session;
            args.Completed += OnReceiveCompleted;
            ReceiveNext(session, args, completed: false);
        }
        catch (Exception ex)
        {
            if (!session.Closed) SafeInvokeOnError(ex);
            CloseSession(session);
            FinishReceiving(session);
        }
    }

    private async Task TlsReceiveLoopAsync(Session session)
    {
        byte[]? buffer = null;
        try
        {
            buffer = _bufferManager.RentManaged();
            SslStream stream = session.SslStream!;
            while (!session.Closed)
            {
                int read = await stream.ReadAsync(buffer.AsMemory(), session.Lifetime.Token).ConfigureAwait(false);
                if (read == 0 || session.Closed) break;
                ProcessReceivedData(session, buffer, 0, read);
            }
        }
        catch (OperationCanceledException) when (session.Lifetime.IsCancellationRequested) { }
        catch (Exception ex) { if (!session.Closed) SafeInvokeOnError(ex); }
        finally
        {
            if (buffer != null) _bufferManager.ReturnManaged(buffer);
            CloseSession(session);
            FinishReceiving(session);
        }
    }

    private void OnReceiveCompleted(object? sender, SocketAsyncEventArgs args)
    {
        if (args.UserToken is Session session) ReceiveNext(session, args, completed: true);
    }

    private void ReceiveNext(Session session, SocketAsyncEventArgs args, bool completed)
    {
        try
        {
            while (!session.Closed)
            {
                if (completed)
                {
                    if (args.SocketError != SocketError.Success || args.BytesTransferred == 0) break;
                    ProcessReceivedData(session, args.Buffer!, args.Offset, args.BytesTransferred);
                    if (session.Closed) break;
                }
                if (session.Socket.ReceiveAsync(args)) return;
                completed = true;
            }
        }
        catch (Exception ex) { if (!session.Closed) SafeInvokeOnError(ex); }
        CloseSession(session);
        FinishReceiving(session);
    }

    private void FinishReceiving(Session session)
    {
        if (Interlocked.Exchange(ref session.ReceiveFinished, 1) == 0) ReleaseSession(session);
    }

    private void ProcessReceivedData(Session session, byte[] buffer, int offset, int count)
    {
        if (_enableMetrics) _metrics.RecordBytesReceived(count);
        if (session.Parser == null)
        {
            InvokeReceived(new ReadOnlyMemory<byte>(buffer, offset, count));
            return;
        }
        session.Parser.Append(buffer, offset, count);
        while (!session.Closed && session.Parser.TryReadFrame(out var frame)) InvokeReceived(frame);
    }

    private void InvokeReceived(ReadOnlyMemory<byte> data)
    {
        if (_enableMetrics) _metrics.RecordMessageReceived();
        try { OnReceived?.Invoke(data); } catch (Exception ex) { SafeInvokeOnError(ex); }
    }

    public bool Send(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return Send(data, 0, data.Length);
    }

    public bool Send(byte[] data, int offset, int count)
    {
        ValidateRange(data, offset, count);
        var session = AcquireConnectedSession();
        if (session == null) return false;
        bool acquired = false;
        try
        {
            session.Flow.WaitAsync(session.Lifetime.Token).GetAwaiter().GetResult();
            acquired = true;
            session.Lifetime.Token.ThrowIfCancellationRequested();
            if (session.EnableTls)
            {
                session.TlsWriter.Wait(session.Lifetime.Token);
                try
                {
                    session.Lifetime.Token.ThrowIfCancellationRequested();
                    session.SslStream!.Write(data, offset, count);
                    session.SslStream.Flush();
                }
                finally { session.TlsWriter.Release(); }
            }
            else
            {
                int sent = 0;
                while (sent < count)
                {
                    int bytes = session.Socket.Send(data, offset + sent, count - sent, SocketFlags.None);
                    if (bytes == 0) { CloseSession(session); return false; }
                    sent += bytes;
                }
            }
            RecordSent(count);
            return true;
        }
        catch (OperationCanceledException) { return false; }
        catch (Exception ex)
        {
            bool reportError = !session.Closed;
            // User callbacks may send again synchronously. Detach/cancel this session first.
            CloseSession(session);
            if (reportError) SafeInvokeOnError(ex);
            return false;
        }
        finally
        {
            if (acquired) session.Flow.Release();
            ReleaseSession(session);
        }
    }

    public Task<bool> SendAsync(byte[] data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        return SendAsync(data, 0, data.Length, cancellationToken);
    }

    public async Task<bool> SendAsync(byte[] data, int offset, int count, CancellationToken cancellationToken = default)
    {
        ValidateRange(data, offset, count);
        var session = AcquireConnectedSession();
        if (session == null) return false;
        bool acquired = false;
        bool writing = false;
        try
        {
            // 当前发送持有 session 引用，Lifetime 直到本次发送退出才可能 Dispose。
            // 无调用方取消令牌时，直接使用连接生命周期，省去每次发送的 linked CTS。
            using var sending = cancellationToken.CanBeCanceled
                ? CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, session.Lifetime.Token)
                : null;
            var sendingToken = sending?.Token ?? session.Lifetime.Token;
            await session.Flow.WaitAsync(sendingToken).ConfigureAwait(false);
            acquired = true;
            sendingToken.ThrowIfCancellationRequested();
            if (session.EnableTls)
            {
                await session.TlsWriter.WaitAsync(sendingToken).ConfigureAwait(false);
                try
                {
                    sendingToken.ThrowIfCancellationRequested();
                    writing = true;
                    await session.SslStream!.WriteAsync(data.AsMemory(offset, count), sendingToken).ConfigureAwait(false);
                    await session.SslStream.FlushAsync(sendingToken).ConfigureAwait(false);
                }
                finally { session.TlsWriter.Release(); }
            }
            else
            {
                writing = true;
                int sent = 0;
                while (sent < count)
                {
                    int written = await session.Socket.SendAsync(data.AsMemory(offset + sent, count - sent),
                        SocketFlags.None, sendingToken).ConfigureAwait(false);
                    if (written == 0)
                        throw new SocketException((int)SocketError.ConnectionReset);
                    sent += written;
                }
            }
            RecordSent(count);
            return true;
        }
        catch (OperationCanceledException)
        {
            // Once a write starts, cancellation may leave a partial application frame on the wire.
            if (writing) CloseSession(session);
            return false;
        }
        catch (Exception ex)
        {
            bool reportError = !session.Closed;
            // User callbacks may send again synchronously. Detach/cancel this session first.
            CloseSession(session);
            if (reportError) SafeInvokeOnError(ex);
            return false;
        }
        finally
        {
            if (acquired) session.Flow.Release();
            ReleaseSession(session);
        }
    }

    /// <summary>
    /// 非 TLS 零拷贝发送，不受流控限制。返回 true 表示已提交。
    /// 调用者必须保证发送完成前不修改 data。
    /// </summary>
    public bool SendZeroCopy(byte[] data, int offset, int count)
    {
        ValidateRange(data, offset, count);
        var session = AcquireConnectedSession();
        if (session == null) return false;
        SocketAsyncEventArgs? args = null;
        try
        {
            if (session.EnableTls) throw new InvalidOperationException("TLS 模式不支持零拷贝发送");
            args = _sendPool.Pop() ?? CreateSendArgs();
            args.SetBuffer(data, offset, count);
            args.UserToken = new SendOperation(session, count);
            session.Lifetime.Token.ThrowIfCancellationRequested();
            if (!session.Socket.SendAsync(args)) return CompleteSend(args);
            return true;
        }
        catch (Exception ex)
        {
            if (args != null) RecycleSendArgs(args);
            ReleaseSession(session);
            if (ex is InvalidOperationException && session.EnableTls) throw;
            bool reportError = !session.Closed && ex is not OperationCanceledException;
            CloseSession(session);
            if (reportError) SafeInvokeOnError(ex);
            return false;
        }
    }

    public async Task<bool> SendLengthPrefixedAsync(byte[] payload, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(payload);
        int count = checked(4 + payload.Length);
        var message = ArrayPool<byte>.Shared.Rent(count);
        try
        {
            BinaryPrimitives.WriteInt32LittleEndian(message.AsSpan(0, 4), payload.Length);
            payload.CopyTo(message, 4);
            return await SendAsync(message, 0, count, cancellationToken).ConfigureAwait(false);
        }
        finally { ArrayPool<byte>.Shared.Return(message); }
    }

    public async Task<bool> SendDelimitedAsync(byte[] payload, byte delimiter = (byte)'\n', CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(payload);
        int count = checked(payload.Length + 1);
        var message = ArrayPool<byte>.Shared.Rent(count);
        try
        {
            payload.CopyTo(message, 0);
            message[count - 1] = delimiter;
            return await SendAsync(message, 0, count, cancellationToken).ConfigureAwait(false);
        }
        finally { ArrayPool<byte>.Shared.Return(message); }
    }

    private SocketAsyncEventArgs CreateSendArgs()
    {
        var args = new SocketAsyncEventArgs();
        args.Completed += OnSendCompleted;
        return args;
    }

    private void OnSendCompleted(object? sender, SocketAsyncEventArgs args) => CompleteSend(args);

    private bool CompleteSend(SocketAsyncEventArgs args)
    {
        var operation = (SendOperation)args.UserToken!;
        try
        {
            if (args.SocketError != SocketError.Success)
            {
                bool reportError = !operation.Session.Closed;
                var error = new SocketException((int)args.SocketError);
                CloseSession(operation.Session);
                if (reportError) SafeInvokeOnError(error);
                return false;
            }
            RecordSent(operation.Count);
            return true;
        }
        finally
        {
            RecycleSendArgs(args);
            ReleaseSession(operation.Session);
        }
    }

    private void RecycleSendArgs(SocketAsyncEventArgs args)
    {
        args.UserToken = null;
        args.SetBuffer(null, 0, 0);
        _sendPool.Push(args);
    }

    private void DestroySendArgs(SocketAsyncEventArgs args)
    {
        args.Completed -= OnSendCompleted;
        args.UserToken = null;
        args.SetBuffer(null, 0, 0);
        args.Dispose();
    }

    private static void ValidateRange(byte[] data, int offset, int count)
    {
        ArgumentNullException.ThrowIfNull(data);
        if ((uint)offset > (uint)data.Length || (uint)count > (uint)(data.Length - offset)) throw new ArgumentOutOfRangeException();
    }

    private void RecordSent(int count)
    {
        if (!_enableMetrics) return;
        _metrics.RecordBytesSent(count);
        _metrics.RecordMessageSent();
    }

    private void SafeInvokeOnError(Exception exception)
    {
        if (_enableMetrics) _metrics.RecordError();
        try { OnError?.Invoke(exception); } catch { }
    }

    public void Dispose()
    {
        Session? session;
        lock (_stateLock)
        {
            if (_isDisposed) return;
            _isDisposed = true;
            session = _session;
        }
        if (session != null) CloseSession(session);
        _sendPool.Dispose(DestroySendArgs);
        _bufferManager.Dispose();
    }
}
