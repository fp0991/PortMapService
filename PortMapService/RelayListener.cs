using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Logging;
using Shineway.Net;

namespace PortMapService;

internal sealed class RelayListener
{
    private static readonly TimeSpan InitialAcceptDelay = TimeSpan.FromMilliseconds(150);
    private static readonly TimeSpan MaximumAcceptDelay = TimeSpan.FromSeconds(5);
    private readonly object _gate = new();
    private readonly IPEndPoint _endpoint;
    private readonly CancellationTokenSource _acceptCancellation = new();
    private readonly BufferManager _buffers;
    private readonly RelayConnectionBudget _connectionBudget;
    private readonly PendingSocketOperations _socketOperations;
    private readonly ILogger _logger;
    private readonly ClientEndpointRegistry? _endpointRegistry;
    private Socket? _listener;
    private RelayConfiguration _configuration;
    private RelaySessions _sessions = new();
    private Task _acceptLoop = Task.CompletedTask;
    private Task? _shutdown;
    private bool _stopping;
    private string? _error;
    private AdminIssue? _issue;

    public RelayListener(RelayConfiguration configuration, BufferManager buffers, RelayConnectionBudget connectionBudget,
        PendingSocketOperations socketOperations, ILogger logger, ClientEndpointRegistry? endpointRegistry)
    {
        _configuration = configuration;
        _buffers = buffers;
        _connectionBudget = connectionBudget;
        _socketOperations = socketOperations;
        _logger = logger;
        _endpointRegistry = endpointRegistry;
        _endpoint = configuration.Endpoint;
        try
        {
            _listener = Bind();
        }
        catch (Exception error)
        {
            _acceptCancellation.Dispose();
            _sessions.Cancellation.Dispose();
            if (error is SocketException socket)
            {
                throw new AdminListenException($"Mapping '{configuration.Rule.Id}' could not listen on {_endpoint}: {error.Message}",
                    new("errorListenAt", _endpoint.ToString()), socket);
            }
            throw;
        }
    }

    public bool HasFailed
    {
        get
        {
            lock (_gate)
                return !_stopping && _acceptLoop.IsCompleted;
        }
    }

    public void Start() => _acceptLoop = AcceptAsync();

    public MappingStatus GetStatus()
    {
        lock (_gate)
        {
            return new(_configuration.Rule.Id, _error is null ? "listening" : "error",
                _sessions.Active.Count, _sessions.Accepted, _sessions.Rejected, _error, _issue);
        }
    }

    public RuleTraffic GetTraffic()
    {
        lock (_gate)
        {
            return new(_configuration.Rule.Id, _sessions.Epoch, _sessions.Active.Count,
                Interlocked.Read(ref _sessions.UploadBytes), Interlocked.Read(ref _sessions.DownloadBytes));
        }
    }

    public RuleConnections GetConnections()
    {
        string ruleId;
        IPEndPoint[] peers;
        lock (_gate)
        {
            ruleId = _configuration.Rule.Id;
            peers = _sessions.Active.Select(connection => connection.Remote).ToArray();
        }

        var clients = new ActiveClient[peers.Length];
        for (var i = 0; i < clients.Length; i++)
        {
            var peer = peers[i];
            clients[i] = new(IpRange.Normalize(peer.Address).ToString(), peer.Port);
        }
        return new(ruleId, clients);
    }

    public Task Update(RelayConfiguration configuration)
    {
        RelaySessions? retired = null;
        lock (_gate)
        {
            var previous = _configuration.Rule;
            var next = configuration.Rule;
            if (!string.Equals(previous.Id, next.Id, StringComparison.OrdinalIgnoreCase))
            {
                retired = _sessions;
                _sessions = new();
            }
            else if (previous.AutoBanLimit != next.AutoBanLimit || previous.AutoBanMinutes != next.AutoBanMinutes)
            {
                _sessions.Rate = new();
            }
            _configuration = configuration;
        }
        return retired is null ? Task.CompletedTask : StopSessionsAsync(retired);
    }

    public Task StopAsync()
    {
        lock (_gate)
        {
            if (_shutdown is not null)
                return _shutdown;

            _stopping = true;
            var listener = _listener;
            _listener = null;
            CloseSocket(listener);
            _shutdown = FinishStopAsync(_sessions);
            return _shutdown;
        }
    }

    private async Task FinishStopAsync(RelaySessions sessions)
    {
        await Task.CompletedTask.ConfigureAwait(ConfigureAwaitOptions.ForceYielding);
        await Task.WhenAll(StopAcceptAsync(), StopSessionsAsync(sessions)).ConfigureAwait(false);
    }

    private async Task AcceptAsync()
    {
        await Task.CompletedTask.ConfigureAwait(ConfigureAwaitOptions.ForceYielding);
        var stopping = _acceptCancellation.Token;
        var retryDelay = InitialAcceptDelay;
        var clientFaultReported = false;
        try
        {
            while (!stopping.IsCancellationRequested)
            {
                Socket? listener = null;
                Socket client;
                try
                {
                    listener = GetListeningSocket();
                    if (listener is null)
                        return;
                    var accept = listener.AcceptAsync(stopping);
                    using (_socketOperations.Track(!accept.IsCompleted))
                        client = await accept.ConfigureAwait(false);
                }
                catch (SocketException error) when (error.SocketErrorCode is SocketError.ConnectionAborted or SocketError.ConnectionReset)
                {
                    continue;
                }
                catch (OperationCanceledException) when (stopping.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception error) when (error is SocketException or ObjectDisposedException)
                {
                    if (!RecordAcceptFailure(listener, error))
                        return;
                    await Task.Delay(retryDelay, stopping).ConfigureAwait(false);
                    retryDelay = TimeSpan.FromMilliseconds(Math.Min(retryDelay.TotalMilliseconds * 2,
                        MaximumAcceptDelay.TotalMilliseconds));
                    continue;
                }

                ClearAcceptFailure();
                retryDelay = InitialAcceptDelay;
                var accepted = false;
                try
                {
                    accepted = TryAccept(client);
                    clientFaultReported = false;
                }
                catch (Exception error)
                {
                    if (!clientFaultReported)
                    {
                        RelayDiagnostics.Log(_logger, LogLevel.Warning, error,
                            "Could not handle an incoming socket on {Endpoint}", _endpoint);
                        clientFaultReported = true;
                    }
                }
                finally
                {
                    if (!accepted)
                        CloseSocket(client);
                }
            }
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
        }
        catch (Exception error)
        {
            Socket? listener;
            string id;
            lock (_gate)
            {
                if (_stopping)
                    return;
                listener = _listener;
                _listener = null;
                SetAcceptError(error);
                id = _configuration.Rule.Id;
            }
            CloseSocket(listener);
            RelayDiagnostics.Log(_logger, LogLevel.Error, error, "Accept loop stopped for mapping {MappingId}", id);
        }
    }

    private Socket Bind()
    {
        var socket = new Socket(_endpoint.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
        try
        {
            socket.ExclusiveAddressUse = true;
            if (_endpoint.AddressFamily == AddressFamily.InterNetworkV6)
                socket.DualMode = false;
            socket.Bind(_endpoint);
            socket.Listen(256);
            return socket;
        }
        catch
        {
            CloseSocket(socket);
            throw;
        }
    }

    private Socket? GetListeningSocket()
    {
        Socket listener;
        lock (_gate)
        {
            if (_stopping)
                return null;
            if (_listener is not null)
                return _listener;
            listener = _listener = Bind();
        }
        ClearAcceptFailure();
        return listener;
    }

    private bool RecordAcceptFailure(Socket? listener, Exception error)
    {
        Socket? invalid = null;
        string? id = null;
        lock (_gate)
        {
            if (_stopping)
                return false;
            if (listener is not null && !IsTransientAcceptError(error))
            {
                invalid = _listener;
                _listener = null;
            }
            if (_error is null)
                id = _configuration.Rule.Id;
            SetAcceptError(error);
        }
        CloseSocket(invalid);
        if (id is not null)
        {
            RelayDiagnostics.Log(_logger, LogLevel.Warning, error,
                "Accept interrupted for mapping {MappingId} on {Endpoint}; retrying", id, _endpoint);
        }
        return true;
    }

    private static bool IsTransientAcceptError(Exception error) => error is SocketException
    {
        SocketErrorCode: SocketError.Interrupted or SocketError.WouldBlock or SocketError.TryAgain
            or SocketError.TooManyOpenSockets or SocketError.NoBufferSpaceAvailable or SocketError.NetworkDown
            or SocketError.NetworkReset or SocketError.TimedOut
    };

    private void SetAcceptError(Exception error)
    {
        _error = error.Message;
        var endpoint = _endpoint.ToString();
        _issue = error is SocketException socket
            ? new("errorListenSocket", endpoint, socket.SocketErrorCode.ToString())
            : new("errorListenAt", endpoint);
    }

    private void ClearAcceptFailure()
    {
        string id;
        lock (_gate)
        {
            if (_stopping || _error is null)
                return;
            _error = null;
            _issue = null;
            id = _configuration.Rule.Id;
        }
        RelayDiagnostics.Log(_logger, LogLevel.Information, null,
            "Accept recovered for mapping {MappingId} on {Endpoint}", id, _endpoint);
    }

    private void CloseSocket(Socket? socket)
    {
        try
        {
            socket?.Dispose();
        }
        catch (Exception error)
        {
            RelayDiagnostics.Log(_logger, LogLevel.Error, error, "Could not close a socket on {Endpoint}", _endpoint);
        }
    }

    private async Task StopAcceptAsync()
    {
        using var cancellation = _acceptCancellation;
        await CancelAsync(cancellation).ConfigureAwait(false);
        try
        {
            await _acceptLoop.ConfigureAwait(false);
        }
        catch (Exception error)
        {
            RelayDiagnostics.Log(_logger, LogLevel.Error, error, "Accept loop failed during shutdown on {Endpoint}", _endpoint);
        }
    }

    private bool TryAccept(Socket client)
    {
        lock (_gate)
        {
            if (_stopping)
                return false;

            var configuration = _configuration;
            var sessions = _sessions;
            var rule = configuration.Rule;
            if (client.RemoteEndPoint is not IPEndPoint remote
                || !configuration.Access.Allows(remote.Address, out var trusted)
                || (!trusted && !sessions.Rate.Allows(IpRange.Normalize(remote.Address), rule.AutoBanLimit, rule.AutoBanMinutes))
                || sessions.Active.Count >= rule.MaxConnections
                || !_connectionBudget.TryAcquire())
            {
                sessions.Rejected++;
                return false;
            }

            RelayConnection? connection = null;
            try
            {
                connection = new(client, remote);
                sessions.Active.Add(connection);
                connection.Completion = RelayAsync(connection, configuration, sessions);
                sessions.Accepted++;
                return true;
            }
            catch
            {
                if (connection is not null)
                    sessions.Active.Remove(connection);
                _connectionBudget.Release();
                throw;
            }
        }
    }

    private async Task StopSessionsAsync(RelaySessions sessions)
    {
        await Task.CompletedTask.ConfigureAwait(ConfigureAwaitOptions.ForceYielding);
        RelayConnection[] active;
        lock (_gate)
            active = [.. sessions.Active];

        using var cancellation = sessions.Cancellation;
        var cancel = CancelAsync(cancellation);
        foreach (var connection in active)
            CloseConnection(connection);
        await cancel.ConfigureAwait(false);
        try
        {
            await Task.WhenAll(active.Select(connection => connection.Completion)).ConfigureAwait(false);
        }
        catch (Exception error)
        {
            RelayDiagnostics.Log(_logger, LogLevel.Error, error, "An active relay failed during shutdown on {Endpoint}", _endpoint);
        }
    }

    private async Task CancelAsync(CancellationTokenSource cancellation)
    {
        try
        {
            await cancellation.CancelAsync().ConfigureAwait(false);
        }
        catch (Exception error)
        {
            RelayDiagnostics.Log(_logger, LogLevel.Error, error, "A relay cancellation callback failed on {Endpoint}", _endpoint);
        }
    }

    private async Task RelayAsync(RelayConnection connection, RelayConfiguration configuration,
        RelaySessions sessions)
    {
        try
        {
            await Task.CompletedTask.ConfigureAwait(ConfigureAwaitOptions.ForceYielding);
            var stopping = sessions.Cancellation.Token;
            stopping.ThrowIfCancellationRequested();
            var target = new Socket(SocketType.Stream, ProtocolType.Tcp);
            if (!connection.TryAttach(target))
            {
                CloseSocket(target);
                return;
            }
            using (var connect = TargetConnection.StartDeadline(stopping))
            {
                var connecting = target.ConnectAsync(configuration.TargetHost, configuration.Rule.TargetPort, connect.Token);
                using (_socketOperations.Track(!connecting.IsCompleted))
                    await connecting.ConfigureAwait(false);
            }

            stopping.ThrowIfCancellationRequested();
            if (_endpointRegistry is not null)
                connection.RegisterTargetEndpoint(_endpointRegistry);
            using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(stopping);
            lifetime.CancelAfter(configuration.IdleTimeout);
            await Task.WhenAll(
                PumpAsync(connection.Client, target, configuration, lifetime, sessions, upload: true),
                PumpAsync(target, connection.Client, configuration, lifetime, sessions, upload: false)).ConfigureAwait(false);
        }
        catch (Exception error) when (error is OperationCanceledException
            || (error is ObjectDisposedException && connection.IsClosed))
        {
            // Listener shutdown, the outbound connect timeout, or connection inactivity.
        }
        catch (SocketException error)
        {
            RelayDiagnostics.Log(_logger, LogLevel.Debug, error, "Socket closed for mapping {MappingId}", configuration.Rule.Id);
        }
        catch (Exception error)
        {
            RelayDiagnostics.Log(_logger, LogLevel.Error, error, "Relay failed for mapping {MappingId}", configuration.Rule.Id);
        }
        finally
        {
            CloseConnection(connection);
            lock (_gate)
            {
                sessions.Active.Remove(connection);
                _connectionBudget.Release();
            }
        }
    }

    private void CloseConnection(RelayConnection connection)
    {
        CloseSocket(connection.Client);
        try
        {
            connection.CloseTarget();
        }
        catch (Exception error)
        {
            RelayDiagnostics.Log(_logger, LogLevel.Error, error, "Could not close a relay target on {Endpoint}", _endpoint);
        }
    }

    private async Task PumpAsync(Socket source, Socket destination, RelayConfiguration configuration,
        CancellationTokenSource lifetime, RelaySessions sessions, bool upload)
    {
        byte[]? buffer = null;
        try
        {
            buffer = _buffers.RentManaged();
            var block = buffer.AsMemory(0, _buffers.BufferSize);
            var token = lifetime.Token;
            while (true)
            {
                var receive = source.ReceiveAsync(block, SocketFlags.None, token);
                int received;
                using (_socketOperations.Track(!receive.IsCompleted))
                    received = await receive.ConfigureAwait(false);
                if (received == 0)
                {
                    destination.Shutdown(SocketShutdown.Send);
                    return;
                }

                lifetime.CancelAfter(configuration.IdleTimeout);
                if (configuration.Rule.LegacyXor)
                {
                    for (var i = 0; i < received; i++)
                        buffer[i] ^= 105;
                }
                var remaining = block[..received];
                while (!remaining.IsEmpty)
                {
                    var send = destination.SendAsync(remaining, SocketFlags.None, token);
                    int written;
                    using (_socketOperations.Track(!send.IsCompleted))
                        written = await send.ConfigureAwait(false);
                    if (written == 0)
                        throw new IOException("A TCP send completed without transferring data.");
                    if (upload)
                        Interlocked.Add(ref sessions.UploadBytes, written);
                    else
                        Interlocked.Add(ref sessions.DownloadBytes, written);
                    lifetime.CancelAfter(configuration.IdleTimeout);
                    remaining = remaining[written..];
                }
            }
        }
        catch
        {
            await CancelAsync(lifetime).ConfigureAwait(false);
            throw;
        }
        finally
        {
            if (buffer is not null)
                _buffers.ReturnManaged(buffer);
        }
    }

    private sealed class RelaySessions
    {
        private static long _lastEpoch;

        public long Epoch { get; } = Interlocked.Increment(ref _lastEpoch);
        public CancellationTokenSource Cancellation { get; } = new();
        public HashSet<RelayConnection> Active { get; } = [];
        public ConnectionRate Rate { get; set; } = new();
        public long Accepted { get; set; }
        public long Rejected { get; set; }
        public long UploadBytes;
        public long DownloadBytes;
    }

    private sealed class RelayConnection(Socket client, IPEndPoint remote)
    {
        private readonly object _gate = new();
        private Socket? _target;
        private IDisposable? _endpointLease;
        private volatile bool _closed;

        public Socket Client { get; } = client;
        public IPEndPoint Remote { get; } = remote;
        public Task Completion { get; set; } = Task.CompletedTask;
        public bool IsClosed => _closed;

        public bool TryAttach(Socket target)
        {
            lock (_gate)
            {
                if (_closed)
                    return false;
                _target = target;
                return true;
            }
        }

        public void RegisterTargetEndpoint(ClientEndpointRegistry registry)
        {
            lock (_gate)
            {
                if (!_closed && _target?.LocalEndPoint is IPEndPoint forwarded)
                    _endpointLease = registry.Register(forwarded, Remote);
            }
        }

        public void CloseTarget()
        {
            lock (_gate)
            {
                if (_closed)
                    return;
                _closed = true;
                try
                {
                    _endpointLease?.Dispose();
                }
                finally
                {
                    _endpointLease = null;
                    var target = _target;
                    _target = null;
                    target?.Dispose();
                }
            }
        }
    }
}
