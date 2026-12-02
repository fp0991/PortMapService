namespace PortMapService;

internal sealed record RuleTraffic(string Id, long Epoch, int ActiveConnections, long UploadBytes, long DownloadBytes);

internal sealed record TrafficSnapshot(long Revision, long SampledAtMs, RuleTraffic[] Rules, ProcessResources Resources);

internal sealed record ProcessResources(double? CpuPercent, long? WorkingSetBytes, int PendingSocketOperations, int? ThreadCount);

internal sealed record ActiveClient(string Ip, int Port);

internal sealed record RuleConnections(string Id, ActiveClient[] Connections);

internal sealed class PendingSocketOperations
{
    private int _count;

    public int Count => Volatile.Read(ref _count);

    public Scope Track(bool isPending)
    {
        if (!isPending)
            return default;
        Interlocked.Increment(ref _count);
        return new Scope(this);
    }

    public readonly struct Scope(PendingSocketOperations? owner) : IDisposable
    {
        public void Dispose()
        {
            if (owner is not null)
                Interlocked.Decrement(ref owner._count);
        }
    }
}
