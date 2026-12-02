namespace PortMapService;

internal static class TargetConnection
{
    public const int TimeoutMs = 10000;

    public static CancellationTokenSource StartDeadline(CancellationToken cancellation)
    {
        var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        deadline.CancelAfter(TimeoutMs);
        return deadline;
    }
}
