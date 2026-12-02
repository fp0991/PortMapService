using System.Diagnostics;

namespace PortMapService;

internal sealed class ProcessResourceSampler
{
    private static readonly TimeSpan SampleInterval = TimeSpan.FromSeconds(1);
    private readonly object _gate = new();
    private bool _hasSample;
    private long _sampledAt;
    private TimeSpan? _cpuTime;
    private double? _cpuPercent;
    private long? _workingSetBytes;
    private int? _threadCount;

    public (double? CpuPercent, long? WorkingSetBytes, int? ThreadCount) Sample()
    {
        lock (_gate)
        {
            if (_hasSample && Stopwatch.GetElapsedTime(_sampledAt) < SampleInterval)
                return (_cpuPercent, _workingSetBytes, _threadCount);

            var (cpuTime, workingSetBytes, threadCount) = ReadProcess();
            var now = Stopwatch.GetTimestamp();
            var elapsed = _hasSample ? Stopwatch.GetElapsedTime(_sampledAt, now) : TimeSpan.Zero;
            _cpuPercent = elapsed > TimeSpan.Zero && cpuTime is { } current && _cpuTime is { } previous && current >= previous
                ? Math.Clamp((current - previous).TotalSeconds / elapsed.TotalSeconds / Environment.ProcessorCount * 100, 0, 100)
                : null;
            _cpuTime = cpuTime;
            _workingSetBytes = workingSetBytes;
            _threadCount = threadCount;
            _sampledAt = now;
            _hasSample = true;
            return (_cpuPercent, _workingSetBytes, _threadCount);
        }
    }

    private static (TimeSpan? CpuTime, long? WorkingSetBytes, int? ThreadCount) ReadProcess()
    {
        TimeSpan? cpuTime = null;
        long? workingSetBytes = null;
        int? threadCount = null;
        try
        {
            using var process = Process.GetCurrentProcess();
            try { cpuTime = process.TotalProcessorTime; }
            catch (Exception) { /* This reading may be unavailable. */ }
            try { workingSetBytes = process.WorkingSet64; }
            catch (Exception) { /* This reading may be unavailable. */ }
            try { threadCount = process.Threads.Count; }
            catch (Exception) { /* This reading may be unavailable. */ }
        }
        catch (Exception)
        {
            // Resource telemetry may fail without affecting relay and traffic data.
        }
        return (cpuTime, workingSetBytes, threadCount);
    }
}
