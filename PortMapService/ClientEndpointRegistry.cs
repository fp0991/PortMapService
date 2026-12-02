using System.Diagnostics.CodeAnalysis;
using System.Net;

namespace PortMapService;

internal sealed class ClientEndpointRegistry : IDisposable
{
    private static readonly TimeSpan Retention = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan SweepInterval = TimeSpan.FromMinutes(1);
    private readonly object _gate = new();
    private readonly Dictionary<IPEndPoint, Bucket> _entries = [];
    private readonly TimeProvider _time;
    private readonly ITimer _timer;
    private bool _disposed;
    private bool _sweepFailed;

    public ClientEndpointRegistry(TimeProvider? timeProvider = null)
    {
        _time = timeProvider ?? TimeProvider.System;
        _timer = _time.CreateTimer(static state => ((ClientEndpointRegistry)state!).Sweep(),
            this, SweepInterval, SweepInterval);
    }

    public IDisposable Register(IPEndPoint forwarded, IPEndPoint client)
    {
        var key = new IPEndPoint(IpRange.Normalize(forwarded.Address), forwarded.Port);
        var value = new IPEndPoint(IpRange.Normalize(client.Address), client.Port);
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (!_entries.TryGetValue(key, out var bucket))
            {
                bucket = new();
                _entries.Add(key, bucket);
            }

            // With no live session, this port belongs to the new connection.
            var lease = new Lease(this, bucket, value, bucket.Active == 0 ? null : bucket.Head);
            bucket.Head = lease;
            bucket.Active++;
            return lease;
        }
    }

    public bool TryGet(IPAddress address, int port, [NotNullWhen(true)] out IPEndPoint? client)
    {
        client = null;
        if (address is null || port is < 1 or > 65535)
            return false;

        var key = new IPEndPoint(IpRange.Normalize(address), port);
        lock (_gate)
        {
            if (!_entries.TryGetValue(key, out var bucket))
                return false;

            Prune(bucket, _time.GetTimestamp());
            var first = bucket.Head;
            if (first is null)
            {
                _entries.Remove(key);
                return false;
            }

            // A backend supplies only the local IP and port. Overlapping socket tuples
            // can leave more than one eligible original client for that key.
            for (var next = first.Next; next is not null; next = next.Next)
            {
                if (!next.Client.Equals(first.Client))
                    return false;
            }

            client = new(first.Client.Address, first.Client.Port);
            return true;
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed)
                return;
            _disposed = true;
            _entries.Clear();
        }
        _timer.Dispose();
    }

    private void Disconnect(Lease lease, Bucket bucket)
    {
        lock (_gate)
        {
            if (_disposed || lease.DisconnectedAt.HasValue)
                return;
            lease.DisconnectedAt = _time.GetTimestamp();
            bucket.Active--;
        }
    }

    private void Sweep()
    {
        Exception? firstFailure = null;
        lock (_gate)
        {
            if (_disposed)
                return;
            try
            {
                var now = _time.GetTimestamp();
                foreach (var (key, bucket) in _entries)
                {
                    Prune(bucket, now);
                    if (bucket.Head is null)
                        _entries.Remove(key);
                }
                _sweepFailed = false;
            }
            catch (Exception error)
            {
                if (!_sweepFailed)
                    firstFailure = error;
                _sweepFailed = true;
            }
        }
        if (firstFailure is not null)
            RelayDiagnostics.TraceFailure("Client endpoint registry cleanup failed", firstFailure);
    }

    private void Prune(Bucket bucket, long now)
    {
        Lease? previous = null;
        var current = bucket.Head;
        while (current is not null)
        {
            var next = current.Next;
            if (current.DisconnectedAt is long disconnected && _time.GetElapsedTime(disconnected, now) >= Retention)
            {
                if (previous is null)
                    bucket.Head = next;
                else
                    previous.Next = next;
                current.Next = null;
            }
            else
            {
                previous = current;
            }
            current = next;
        }
    }

    private sealed class Bucket
    {
        public Lease? Head;
        public int Active;
    }

    private sealed class Lease(ClientEndpointRegistry owner, Bucket bucket, IPEndPoint client, Lease? next) : IDisposable
    {
        public readonly IPEndPoint Client = client;
        public Lease? Next = next;
        public long? DisconnectedAt;

        public void Dispose() => owner.Disconnect(this, bucket);
    }
}
