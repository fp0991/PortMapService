using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace PortMapService;

internal static class RelayDiagnostics
{
    private static int _loggerFailureReported;

    public static void Log(ILogger logger, LogLevel level, Exception? error, string message, params object?[] args)
    {
        try
        {
            logger.Log(level, error, message, args);
        }
        catch (Exception loggingError)
        {
            if (Interlocked.Exchange(ref _loggerFailureReported, 1) == 0)
                TraceFailure("A relay logging provider failed", loggingError);
        }
    }

    public static void TraceFailure(string message, Exception error)
    {
        try
        {
            Trace.TraceError("{0}: {1}", message, error);
        }
        catch (Exception)
        {
            // Diagnostics must not fault a background operation or interrupt cleanup.
        }
    }
}
