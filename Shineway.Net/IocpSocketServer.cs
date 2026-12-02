using System.Buffers;
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;

namespace Shineway.Net;

/// <summary>支持 TCP/UDP、可选 TLS 和帧解析的 IOCP 服务器。</summary>
public sealed class IocpSocketServer : IDisposable
{
    private readonly BufferManager _bufferManager;
    private readonly SocketAsyncEventArgsPool _receivePool = new();
    private readonly SocketAsyncEventArgsPool _sendPool = new();
    private readonly ArrayPool<byte> _sendBufferPool = ArrayPool<byte>.Shared;
    private readonly IocpServerOptions _options;
    private readonly PerformanceMetrics _metrics = new();
    private readonly ConcurrentDictionary<Socket, Connection> _connections = new();
    private readonly object _lifecycle = new();
    private volatile bool _disposing;
    private Socket? _listenSocket;
    private Socket? _udpSocket;

    // 接收循环独占 Parser 和 ReceiveArgs；Close 只取消 I/O，不回收正在使用的对象。
    private sealed class Connection
    {
        internal readonly Socket Socket;
        internal readonly SendFlowController Sends;
        internal readonly SendFlowController TlsWriter = new(1);
        internal readonly CancellationTokenSource Lifetime = new();
        internal readonly object Gate = new();
        internal IFrameParser? Parser;
        internal SslStream? Tls;
        internal bool TlsReady;
        internal SocketAsyncEventArgs? ReceiveArgs;
        internal int Closed;
        internal int ReceiveFinished;
        internal bool LifetimeCanceling;
        internal bool LifetimeDisposed;
        internal Connection(Socket socket, int maxSends) { Socket = socket; Sends = new(maxSends); }
    }

    private sealed class SendOperation(Connection connection, int count, byte[] buffer)
    {
        internal readonly Connection Connection = connection;
        internal readonly int Count = count;
        internal readonly byte[] Buffer = buffer;
        internal bool OwnsBuffer = true;
        internal readonly TaskCompletionSource<bool> Completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private sealed class UdpReceive(Socket socket)
    {
        internal readonly Socket Socket = socket;
        internal int Finished;
    }

    public int ConnectionCount => _connections.Count;
    public bool EnableTls => _options.EnableTls;
    public PerformanceMetrics Metrics => _metrics;
    public Action<Socket>? OnClientConnected;
    public Action<Socket>? OnClientDisconnected;
    /// <summary>内存仅在同步回调期间有效；异步保存前请复制。</summary>
    public Action<Socket, ReadOnlyMemory<byte>>? OnReceived;
    public Action<Socket, Exception>? OnError;
    public Func<Socket, IFrameParser?>? FrameParserFactory { get; set; }

    public IocpSocketServer(IocpServerOptions? options = null)
    {
        _options = options ?? new();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(_options.MaxConnections);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(_options.MaxPendingSends);
        ArgumentOutOfRangeException.ThrowIfNegative(_options.PreallocatedSaeaCount);
        if (_options.TlsHandshakeTimeout != Timeout.InfiniteTimeSpan &&
            (_options.TlsHandshakeTimeout <= TimeSpan.Zero || _options.TlsHandshakeTimeout.TotalMilliseconds > uint.MaxValue - 1))
            throw new ArgumentOutOfRangeException(nameof(options), "TLS 握手超时必须为有效的正时长或 InfiniteTimeSpan。");
        _bufferManager = new(_options.BufferSize);
        FrameParserFactory = _options.FrameParserFactory ?? (_options.FrameParserMode switch
        {
            FrameParserMode.LengthPrefixed => _ => new LengthPrefixedFrameParser(_options.FrameParserInitialCapacity, _options.FrameParserMaxMessageSize),
            FrameParserMode.Delimiter => _ => new DelimiterFrameParser(_options.FrameParserDelimiter ?? [(byte)'\n'], _options.FrameParserInitialCapacity, _options.FrameParserMaxMessageSize),
            _ => (Func<Socket, IFrameParser?>?)null
        });
        for (int i = 0; i < _options.PreallocatedSaeaCount; i++)
        {
            var receive = CreateReceiveArgs();
            _bufferManager.SetBuffer(receive);
            _receivePool.Push(receive);
            _sendPool.Push(CreateSendArgs());
        }
    }

    public IocpSocketServer(int maxConnections, int bufferSize = 65536)
        : this(new IocpServerOptions { MaxConnections = maxConnections, BufferSize = bufferSize }) { }

    public void StartTcp(IPAddress ip, int port, int backlog = 100)
    {
        SocketAsyncEventArgs accept;
        lock (_lifecycle)
        {
            ObjectDisposedException.ThrowIf(_disposing, this);
            if (_listenSocket is not null) throw new InvalidOperationException("TCP 已启动");
            if (_options.EnableTls && _options.ServerCertificate is null)
                throw new InvalidOperationException("启用 TLS 时必须提供 ServerCertificate。");
            var listener = new Socket(ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
            try { listener.ConfigureServerSocket(backlog); listener.Bind(new IPEndPoint(ip, port)); listener.Listen(backlog); }
            catch { listener.Dispose(); throw; }
            _listenSocket = listener;
            accept = new SocketAsyncEventArgs();
            accept.Completed += AcceptCompleted;
        }
        PostAccept(accept);
    }

    private void AcceptCompleted(object? sender, SocketAsyncEventArgs e)
    {
        ProcessAccept(e);
        PostAccept(e);
    }

    private void PostAccept(SocketAsyncEventArgs e)
    {
        while (!_disposing)
        {
            e.AcceptSocket = null;
            try
            {
                if (_listenSocket!.AcceptAsync(e)) return;
                ProcessAccept(e);
            }
            catch (Exception ex)
            {
                if (!_disposing) ReportError(_listenSocket!, ex);
                e.Dispose();
                return;
            }
        }
        e.AcceptSocket?.Dispose();
        e.Dispose();
    }

    private void ProcessAccept(SocketAsyncEventArgs e)
    {
        var socket = e.AcceptSocket;
        if (e.SocketError != SocketError.Success || socket is null)
        {
            socket?.Dispose();
            if (!_disposing && e.SocketError != SocketError.Success)
                ReportError(_listenSocket!, new SocketException((int)e.SocketError));
            return;
        }
        Connection connection;
        lock (_lifecycle)
        {
            if (_disposing || _connections.Count >= _options.MaxConnections) { socket.Dispose(); return; }
            connection = new(socket, _options.MaxPendingSends);
            _connections.TryAdd(socket, connection);
            if (_options.EnableMetrics) _metrics.RecordConnectionAccepted();
        }
        try
        {
            socket.ConfigureHighPerformance();
            connection.Parser = FrameParserFactory?.Invoke(socket);
            if (Volatile.Read(ref connection.Closed) != 0) { FinishReceive(connection); return; }
            if (_options.EnableTls) { _ = HandleTlsConnectionAsync(connection); return; }
            var receive = _receivePool.Pop() ?? CreateReceiveArgs();
            connection.ReceiveArgs = receive;
            _bufferManager.SetBuffer(receive);
            receive.UserToken = connection;
            InvokeConnected(connection);
            Receive(connection, receive, hasCompletion: false);
        }
        catch (Exception ex)
        {
            if (Volatile.Read(ref connection.Closed) == 0) ReportError(socket, ex);
            FinishReceive(connection);
        }
    }

    private SocketAsyncEventArgs CreateReceiveArgs()
    {
        var e = new SocketAsyncEventArgs();
        e.Completed += ReceiveCompleted;
        return e;
    }

    private void ReceiveCompleted(object? sender, SocketAsyncEventArgs e) => Receive((Connection)e.UserToken!, e, hasCompletion: true);

    private void Receive(Connection connection, SocketAsyncEventArgs e, bool hasCompletion)
    {
        try
        {
            while (Volatile.Read(ref connection.Closed) == 0)
            {
                if (hasCompletion)
                {
                    if (e.SocketError != SocketError.Success || e.BytesTransferred == 0) break;
                    Deliver(connection, e.Buffer!, e.Offset, e.BytesTransferred);
                    if (Volatile.Read(ref connection.Closed) != 0) break;
                }
                if (connection.Socket.ReceiveAsync(e)) return;
                hasCompletion = true;
            }
        }
        catch (Exception ex)
        {
            if (Volatile.Read(ref connection.Closed) == 0) ReportError(connection.Socket, ex);
        }
        FinishReceive(connection);
    }

    private void Deliver(Connection connection, byte[] bytes, int offset, int count)
    {
        if (_options.EnableMetrics) _metrics.RecordBytesReceived(count);
        if (connection.Parser is not { } parser) { InvokeReceived(connection.Socket, bytes.AsMemory(offset, count)); return; }
        parser.Append(bytes, offset, count);
        while (Volatile.Read(ref connection.Closed) == 0 && parser.TryReadFrame(out var frame))
            InvokeReceived(connection.Socket, frame);
    }

    private async Task HandleTlsConnectionAsync(Connection connection)
    {
        byte[]? buffer = null;
        try
        {
            var ssl = new SslStream(new NetworkStream(connection.Socket, ownsSocket: false), leaveInnerStreamOpen: false);
            lock (connection.Gate)
            {
                if (connection.Closed != 0) { ssl.Dispose(); return; }
                connection.Tls = ssl;
            }
            using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(connection.Lifetime.Token))
            {
                timeout.CancelAfter(_options.TlsHandshakeTimeout);
                await ssl.AuthenticateAsServerAsync(new SslServerAuthenticationOptions
                {
                    ServerCertificate = _options.ServerCertificate,
                    EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
                    ClientCertificateRequired = false
                }, timeout.Token).ConfigureAwait(false);
            }
            lock (connection.Gate)
            {
                if (connection.Closed != 0) return;
                connection.TlsReady = true;
            }
            InvokeConnected(connection);
            if (Volatile.Read(ref connection.Closed) != 0) return;
            buffer = _bufferManager.RentManaged();
            while (Volatile.Read(ref connection.Closed) == 0)
            {
                int count = await ssl.ReadAsync(buffer.AsMemory(0, _options.BufferSize), connection.Lifetime.Token).ConfigureAwait(false);
                if (count == 0) break;
                Deliver(connection, buffer, 0, count);
            }
        }
        catch (Exception ex)
        {
            if (Volatile.Read(ref connection.Closed) == 0) ReportError(connection.Socket, ex);
        }
        finally
        {
            if (buffer is not null) _bufferManager.ReturnManaged(buffer);
            FinishReceive(connection);
        }
    }

    private void FinishReceive(Connection connection)
    {
        if (Interlocked.Exchange(ref connection.ReceiveFinished, 1) != 0) return;
        CloseConnection(connection);
        try { connection.Parser?.Dispose(); } catch (Exception ex) { ReportError(connection.Socket, ex); }
        if (connection.ReceiveArgs is { } e)
        {
            _bufferManager.FreeBuffer(e);
            _receivePool.Push(e);
            connection.ReceiveArgs = null;
        }
        // Cancel 的同步 continuation 可以重入当前锁；必须等 Cancel 返回再 Dispose。
        lock (connection.Gate) DisposeLifetimeIfFinished(connection);
    }

    // 调用方持有 Gate。
    private static void DisposeLifetimeIfFinished(Connection connection)
    {
        if (connection.ReceiveFinished != 0 && !connection.LifetimeCanceling && !connection.LifetimeDisposed)
        {
            connection.LifetimeDisposed = true;
            connection.Lifetime.Dispose();
        }
    }

    public bool Close(Socket socket)
    {
        ArgumentNullException.ThrowIfNull(socket);
        return _connections.TryGetValue(socket, out var connection) && CloseConnection(connection);
    }

    private bool CloseConnection(Connection connection)
    {
        lock (connection.Gate)
        {
            if (connection.Closed != 0) return false;
            Volatile.Write(ref connection.Closed, 1);
            _connections.TryRemove(connection.Socket, out _);
            if (_options.EnableMetrics) _metrics.RecordConnectionClosed();
            connection.Sends.Dispose();
            connection.TlsWriter.Dispose();
            connection.LifetimeCanceling = true;
            try { connection.Lifetime.Cancel(); }
            finally
            {
                connection.LifetimeCanceling = false;
                DisposeLifetimeIfFinished(connection);
            }
            try { connection.Tls?.Dispose(); } catch { }
            try { connection.Socket.Shutdown(SocketShutdown.Both); } catch { }
            connection.Socket.Dispose();
        }
        try { OnClientDisconnected?.Invoke(connection.Socket); } catch (Exception ex) { ReportError(connection.Socket, ex); }
        return true;
    }

    public void CloseAll()
    {
        foreach (var connection in _connections.Values) CloseConnection(connection);
    }

    public Task<bool> SendTlsAsync(Socket socket, byte[] data, CancellationToken cancellationToken = default)
    {
        if (socket is null) return Task.FromException<bool>(new ArgumentNullException(nameof(socket)));
        if (data is null) return Task.FromException<bool>(new ArgumentNullException(nameof(data)));
        if (!_options.EnableTls) return Task.FromException<bool>(new InvalidOperationException("Server 未启用 TLS。"));
        return _connections.TryGetValue(socket, out var connection)
            ? SendTlsCoreAsync(connection, data, cancellationToken)
            : Task.FromResult(false);
    }

    private async Task<bool> SendTlsCoreAsync(Connection connection, ReadOnlyMemory<byte> data, CancellationToken cancellationToken)
    {
        bool acquired = false;
        try
        {
            await connection.TlsWriter.WaitAsync(cancellationToken).ConfigureAwait(false);
            acquired = true;
            SslStream? ssl;
            lock (connection.Gate) ssl = connection.Closed == 0 && connection.TlsReady ? connection.Tls : null;
            if (ssl is null) return false;
            await ssl.WriteAsync(data, cancellationToken).ConfigureAwait(false);
            RecordSent(data.Length);
            return true;
        }
        catch (OperationCanceledException) { return false; }
        catch (Exception ex)
        {
            // 先移除失败连接并取消其写入等待，再调用可同步重入发送的用户回调。
            if (CloseConnection(connection)) ReportError(connection.Socket, ex);
            return false;
        }
        finally { if (acquired) connection.TlsWriter.Release(); }
    }

    public bool SendTls(Socket socket, byte[] data) => SendTlsAsync(socket, data).GetAwaiter().GetResult();
    public bool Send(Socket socket, byte[] data, int offset, int count) => SendAsync(socket, data, offset, count).GetAwaiter().GetResult();
    public Task<bool> SendAsync(Socket socket, byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return SendAsync(socket, data, 0, data.Length);
    }

    public Task<bool> SendAsync(Socket socket, byte[] data, int offset, int count)
    {
        if (socket is null) return Task.FromException<bool>(new ArgumentNullException(nameof(socket)));
        if (data is null) return Task.FromException<bool>(new ArgumentNullException(nameof(data)));
        if ((uint)offset > (uint)data.Length || (uint)count > (uint)(data.Length - offset))
            return Task.FromException<bool>(new ArgumentOutOfRangeException());
        return SendSnapshotAsync(socket, data.AsMemory(offset, count), snapshotImmediately: false);
    }

    /// <summary>
    /// 借用调用方缓冲区发送指定范围；返回的任务完成前不得修改或归还该缓冲区。
    /// TLS 和 TCP 均保持 offset/count，且仅在整个范围完成后返回成功。
    /// </summary>
    public Task<bool> SendAsyncNoCopy(Socket socket, byte[] data, int offset, int count)
    {
        if (socket is null) return Task.FromException<bool>(new ArgumentNullException(nameof(socket)));
        if (data is null) return Task.FromException<bool>(new ArgumentNullException(nameof(data)));
        if ((uint)offset > (uint)data.Length || (uint)count > (uint)(data.Length - offset))
            return Task.FromException<bool>(new ArgumentOutOfRangeException());
        if (!_connections.TryGetValue(socket, out var connection)) return Task.FromResult(false);
        var memory = data.AsMemory(offset, count);
        return _options.EnableTls
            ? SendTlsCoreAsync(connection, memory, CancellationToken.None)
            : SendNonTlsAsync(connection, memory, snapshotImmediately: false, data, offset);
    }

    /// <summary>借用整个数组；调用方保留缓冲区所有权，直到返回的任务完成。</summary>
    public Task<bool> SendAsyncNoCopy(Socket socket, byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return SendAsyncNoCopy(socket, data, 0, data.Length);
    }

    /// <summary>
    /// 以现有四字节小端长度前缀发送载荷。在返回任务前完成载荷快照，
    /// 池化帧只在底层发送完成后归还；取消调用方对任务的等待不会提前归还缓冲区。
    /// </summary>
    public async Task<bool> SendLengthPrefixedAsync(Socket socket, byte[] payload)
    {
        ArgumentNullException.ThrowIfNull(socket);
        ArgumentNullException.ThrowIfNull(payload);
        int count = checked(4 + payload.Length);
        byte[] frame = _sendBufferPool.Rent(count);
        try
        {
            BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(0, 4), payload.Length);
            payload.CopyTo(frame, 4);
            return await SendAsyncNoCopy(socket, frame, 0, count).ConfigureAwait(false);
        }
        finally { _sendBufferPool.Return(frame); }
    }

    private Task<bool> SendSnapshotAsync(Socket socket, ReadOnlyMemory<byte> data, bool snapshotImmediately)
    {
        if (!_connections.TryGetValue(socket, out var connection)) return Task.FromResult(false);
        return _options.EnableTls
            ? SendTlsSnapshotAsync(connection, data)
            : SendNonTlsAsync(connection, data, snapshotImmediately);
    }

    private byte[] RentSnapshot(ReadOnlyMemory<byte> data)
    {
        var buffer = _sendBufferPool.Rent(data.Length);
        try { data.Span.CopyTo(buffer); return buffer; }
        catch { _sendBufferPool.Return(buffer); throw; }
    }

    private async Task<bool> SendTlsSnapshotAsync(Connection connection, ReadOnlyMemory<byte> data)
    {
        // 通用 TLS 发送保持调用时的快照；显式 SendTlsAsync 仍借用调用方的内存。
        var buffer = RentSnapshot(data);
        try { return await SendTlsCoreAsync(connection, buffer.AsMemory(0, data.Length), CancellationToken.None).ConfigureAwait(false); }
        finally { _sendBufferPool.Return(buffer); }
    }

    private async Task<bool> SendNonTlsAsync(Connection connection, ReadOnlyMemory<byte> data,
        bool snapshotImmediately, byte[]? borrowedBuffer = null, int borrowedOffset = 0)
    {
        bool acquired = false;
        bool ownsBuffer = borrowedBuffer is null;
        byte[]? buffer = borrowedBuffer;
        SocketAsyncEventArgs? args = null;
        try
        {
            // 非数组内存原先在进入发送队列前 ToArray；保持其快照时机，只复制一次。
            if (snapshotImmediately) buffer = RentSnapshot(data);
            await connection.Sends.WaitAsync().ConfigureAwait(false);
            acquired = true;
            if (Volatile.Read(ref connection.Closed) != 0) return false;
            buffer ??= RentSnapshot(data);
            var operation = new SendOperation(connection, data.Length, buffer) { OwnsBuffer = ownsBuffer };
            args = _sendPool.Pop() ?? CreateSendArgs();
            args.SetBuffer(buffer, ownsBuffer ? 0 : borrowedOffset, data.Length);
            args.UserToken = operation;
            bool pending = connection.Socket.SendAsync(args);
            // 投递成功后，完成路径独占 args、缓冲借用期和配额。Close 不归还在途缓冲。
            var posted = args;
            args = null;
            buffer = null;
            acquired = false;
            if (!pending) ProcessSend(posted);
            return await operation.Completion.Task.ConfigureAwait(false);
        }
        catch (OperationCanceledException) { return false; }
        catch (Exception ex)
        {
            if (CloseConnection(connection)) ReportError(connection.Socket, ex);
            return false;
        }
        finally
        {
            if (args is not null) ReturnSendArgs(args);
            if (buffer is not null && ownsBuffer) _sendBufferPool.Return(buffer);
            if (acquired) connection.Sends.Release();
        }
    }

    public Task<bool> SendAsync(Socket socket, ReadOnlyMemory<byte> data)
    {
        if (socket is null) return Task.FromException<bool>(new ArgumentNullException(nameof(socket)));
        bool snapshotImmediately = !System.Runtime.InteropServices.MemoryMarshal.TryGetArray(data, out _);
        return SendSnapshotAsync(socket, data, snapshotImmediately);
    }

    private SocketAsyncEventArgs CreateSendArgs()
    {
        var e = new SocketAsyncEventArgs();
        e.Completed += (_, args) => ProcessSend(args);
        return e;
    }

    private void ProcessSend(SocketAsyncEventArgs e)
    {
        var operation = (SendOperation)e.UserToken!;
        bool success = false;
        Exception? error = null;
        try
        {
            while (e.SocketError == SocketError.Success)
            {
                if (e.BytesTransferred == e.Count) { success = true; break; }
                // 非空范围没有进展时不能报告成功，也不能无限续投。
                if (e.BytesTransferred <= 0 || e.BytesTransferred > e.Count) break;
                e.SetBuffer(e.Offset + e.BytesTransferred, e.Count - e.BytesTransferred);
                if (operation.Connection.Socket.SendAsync(e)) return;
                // 同步完成继续循环；异步完成由 Completed 接续，始终只有一个清理者。
            }
        }
        catch (Exception ex) { error = ex; }
        ReturnSendArgs(e);
        if (operation.OwnsBuffer) _sendBufferPool.Return(operation.Buffer);
        operation.Connection.Sends.Release();
        if (success) RecordSent(operation.Count);
        else if (CloseConnection(operation.Connection) && error is not null)
            ReportError(operation.Connection.Socket, error);
        operation.Completion.TrySetResult(success);
    }

    private void ReturnSendArgs(SocketAsyncEventArgs args)
    {
        args.SetBuffer((byte[]?)null, 0, 0);
        args.UserToken = null;
        _sendPool.Push(args);
    }

    public void StartUdp(IPAddress ip, int port, int prepostReceives = 4)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(prepostReceives);
        var receives = new List<SocketAsyncEventArgs>();
        lock (_lifecycle)
        {
            ObjectDisposedException.ThrowIf(_disposing, this);
            if (_udpSocket is not null) throw new InvalidOperationException("UDP 已启动");
            var socket = new Socket(ip.AddressFamily, SocketType.Dgram, ProtocolType.Udp);
            try
            {
                socket.Bind(new IPEndPoint(ip, port));
                for (int i = 0; i < prepostReceives; i++)
                {
                    var e = new SocketAsyncEventArgs();
                    receives.Add(e);
                    _bufferManager.SetBuffer(e);
                    e.UserToken = new UdpReceive(socket);
                    e.RemoteEndPoint = new IPEndPoint(ip.AddressFamily == AddressFamily.InterNetworkV6 ? IPAddress.IPv6Any : IPAddress.Any, 0);
                    e.Completed += UdpCompleted;
                }
                _udpSocket = socket;
            }
            catch
            {
                socket.Dispose();
                foreach (var e in receives) DestroyReceiveArgs(e);
                throw;
            }
        }
        foreach (var e in receives) ReceiveUdp(e, hasCompletion: false);
    }

    private void UdpCompleted(object? sender, SocketAsyncEventArgs e) => ReceiveUdp(e, hasCompletion: true);

    private void ReceiveUdp(SocketAsyncEventArgs e, bool hasCompletion)
    {
        var receive = (UdpReceive)e.UserToken!;
        try
        {
            while (!_disposing)
            {
                if (hasCompletion)
                {
                    if (e.SocketError == SocketError.Success)
                    {
                        if (_options.EnableMetrics) _metrics.RecordBytesReceived(e.BytesTransferred);
                        InvokeReceived(receive.Socket, e.Buffer!.AsMemory(e.Offset, e.BytesTransferred));
                    }
                    else ReportError(receive.Socket, new SocketException((int)e.SocketError));
                    if (_disposing) break;
                }
                if (receive.Socket.ReceiveFromAsync(e)) return;
                hasCompletion = true;
            }
        }
        catch (Exception ex) { if (!_disposing) ReportError(receive.Socket, ex); }
        if (Interlocked.Exchange(ref receive.Finished, 1) == 0) DestroyReceiveArgs(e);
    }

    private void InvokeConnected(Connection connection)
    {
        if (Volatile.Read(ref connection.Closed) != 0) return;
        try { OnClientConnected?.Invoke(connection.Socket); }
        catch (Exception ex) { ReportError(connection.Socket, ex); CloseConnection(connection); }
    }

    private void InvokeReceived(Socket socket, ReadOnlyMemory<byte> data)
    {
        if (_options.EnableMetrics) _metrics.RecordMessageReceived();
        try { OnReceived?.Invoke(socket, data); }
        catch (Exception ex) { ReportError(socket, ex); }
    }

    private void ReportError(Socket socket, Exception exception)
    {
        if (_options.EnableMetrics) _metrics.RecordError();
        try { OnError?.Invoke(socket, exception); } catch { }
    }

    private void RecordSent(int count)
    {
        if (!_options.EnableMetrics) return;
        _metrics.RecordBytesSent(count);
        _metrics.RecordMessageSent();
    }

    private void DestroyReceiveArgs(SocketAsyncEventArgs e)
    {
        _bufferManager.FreeBuffer(e);
        e.Dispose();
    }

    public void Dispose()
    {
        lock (_lifecycle)
        {
            if (_disposing) return;
            _disposing = true;
            _listenSocket?.Dispose();
            _udpSocket?.Dispose();
        }
        CloseAll();
        _receivePool.Dispose(DestroyReceiveArgs);
        _sendPool.Dispose();
        _bufferManager.Dispose();
    }
}
