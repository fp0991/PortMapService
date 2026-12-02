using Microsoft.AspNetCore.Connections;

namespace PortMapService;

internal static partial class HostDiagnostics
{
    public static void ReportFatal(Exception error, SettingsStore? lockedStore)
    {
        var message = $"{DateTimeOffset.UtcNow:O} {error.GetType().Name}: {error.Message}";
        message = message[..Math.Min(message.Length, 4096)];

        try { Console.Error.WriteLine(message); }
        catch (Exception reportingError) when (reportingError is IOException or InvalidOperationException) { }

        if (lockedStore is null)
            return;

        try { lockedStore.WriteFatalDiagnostic(message); }
        catch (Exception reportingError) when (reportingError is IOException or UnauthorizedAccessException
            or ArgumentException or NotSupportedException or System.Security.SecurityException) { }
    }

    public static void UseRequestBoundary(WebApplication app, int adminPort, LookupListenerStatus lookup)
    {
        app.Use(async (context, next) =>
        {
            try
            {
                await next(context);
            }
            catch (Exception error) when (IsClientAbort(context, error))
            {
                context.Abort();
            }
            catch (Exception error)
            {
                TryLog(() => LogRequestFailure(app.Logger, context.TraceIdentifier, error));
                if (context.Response.HasStarted || context.RequestAborted.IsCancellationRequested)
                {
                    context.Abort();
                    return;
                }

                context.Response.Clear();
                context.Response.Headers.CacheControl = "no-store";
                try
                {
                    var localPort = context.Connection.LocalPort;
                    if (localPort == adminPort || (lookup.Current.ActiveEndpoint?.Port == localPort
                        && AdminApi.IsManagementPath(context.Request.Path)))
                    {
                        await AdminMessages.WriteError(context, StatusCodes.Status500InternalServerError, new("errorInternal"));
                    }
                    else
                    {
                        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                        await context.Response.WriteAsJsonAsync(new ApiError("The service could not complete the request."),
                            PortMapJsonContext.Default.ApiError, contentType: null, cancellationToken: context.RequestAborted);
                    }
                }
                catch (Exception writeError) when (writeError is IOException or OperationCanceledException)
                {
                    context.Abort();
                }
            }
        });
    }

    private static bool IsClientAbort(HttpContext context, Exception error) =>
        error is ConnectionAbortedException or ConnectionResetException
        || (context.RequestAborted.IsCancellationRequested && error is (OperationCanceledException or IOException));

    public static void LogPersistenceFailure(ILogger logger, Exception error) =>
        TryLog(() => WritePersistenceFailure(logger, error));

    public static void LogLookupStartupFailure(ILogger logger, string endpoint, Exception error) =>
        TryLog(() => WriteLookupStartupFailure(logger, endpoint, error));

    private static void TryLog(Action log)
    {
        try { log(); }
        catch (Exception) { /* Diagnostic sinks must not change the request outcome. */ }
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Error, Message = "Unexpected failure in HTTP request {RequestId}.")]
    private static partial void LogRequestFailure(ILogger logger, string requestId, Exception error);

    [LoggerMessage(EventId = 2, Level = LogLevel.Warning, Message = "A settings update could not be persisted.")]
    private static partial void WritePersistenceFailure(ILogger logger, Exception error);

    [LoggerMessage(EventId = 3, Level = LogLevel.Warning,
        Message = "The optional client endpoint lookup could not bind to {Endpoint}. The admin interface and relays will continue. Restart to retry the lookup.")]
    private static partial void WriteLookupStartupFailure(ILogger logger, string endpoint, Exception error);
}
