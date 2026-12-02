using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Connections;

namespace PortMapService;

internal sealed class LookupListenerStatus(AdminIssue? startupIssue)
{
    private Snapshot _current = new(null, startupIssue);

    public Snapshot Current => Volatile.Read(ref _current);

    public void Activate(IPEndPoint endpoint) => Volatile.Write(ref _current, new Snapshot(endpoint, null));

    public void Deactivate(AdminIssue issue) => Volatile.Write(ref _current, new Snapshot(null, issue));

    internal sealed record Snapshot(IPEndPoint? ActiveEndpoint, AdminIssue? Issue);
}

internal sealed class LookupListenerTransport(IConnectionListenerFactory inner, IPEndPoint requestedEndpoint,
    Socket reservedSocket, LookupListenerStatus status, ILogger<LookupListenerTransport> logger) : IConnectionListenerFactory
{
    public async ValueTask<IConnectionListener> BindAsync(EndPoint endpoint, CancellationToken cancellationToken = default)
    {
        if (!requestedEndpoint.Equals(endpoint))
            return await inner.BindAsync(endpoint, cancellationToken).ConfigureAwait(false);

        IConnectionListener listener;
        try
        {
            listener = await inner.BindAsync(endpoint, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested && IsRecoverable(error))
        {
            reservedSocket.Dispose();
            var address = requestedEndpoint.ToString();
            status.Deactivate(new AdminIssue("errorLookupStartup", address));
            HostDiagnostics.LogLookupStartupFailure(logger, address, error);
            return new InertListener(requestedEndpoint);
        }

        status.Activate((IPEndPoint)listener.EndPoint);
        return listener;
    }

    private static bool IsRecoverable(Exception error) => error is AddressInUseException or SocketException or NotSupportedException;

    private sealed class InertListener(EndPoint endpoint) : IConnectionListener
    {
        public EndPoint EndPoint => endpoint;

        public ValueTask<ConnectionContext?> AcceptAsync(CancellationToken cancellationToken = default) =>
            ValueTask.FromResult<ConnectionContext?>(null);

        public ValueTask UnbindAsync(CancellationToken cancellationToken = default) => ValueTask.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
