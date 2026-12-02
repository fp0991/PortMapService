using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace PortMapService;

internal sealed partial class AdminApi(RelayManager relay, SettingsStore store, AdminAuthentication authentication,
    AdminProxyForwarding forwarding, int port, ServiceAdminSettings serviceSettings)
{
    private static readonly SemaphoreSlim TargetProbeGate = new(1, 1);
    private readonly object _writeGate = new();
    private readonly HostListenAddresses _listenAddresses = new();
    private readonly ApiKeyStore _apiKeys = new(store);

    public void Map(WebApplication app)
    {
        _apiKeys.Load(app.Logger);
        app.Use(async (context, next) =>
        {
            var response = context.Response;
            response.Headers.CacheControl = "no-store";
            response.Headers.ContentSecurityPolicy = "default-src 'self'; base-uri 'none'; frame-ancestors 'none'; form-action 'self'; object-src 'none'";
            response.Headers["Referrer-Policy"] = "no-referrer";
            response.Headers.XContentTypeOptions = "nosniff";

            var request = context.Request;
            var isManagement = IsManagementPath(request.Path);
            var expectedPort = isManagement ? serviceSettings.ActiveLookupEndpoint?.Port : port;
            if (expectedPort is not { } listenerPort || context.Connection.LocalPort != listenerPort
                || request.Path == ClientEndpointLookup.Path)
            {
                response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            if (isManagement)
            {
                if (_apiKeys.IsAuthorized(request))
                    await next(context);
                else
                    await WriteInvalidApiKey(context);
                return;
            }

            var publicOrigin = forwarding.GetPublicOrigin(context);
            var allowedOrigin = publicOrigin is null
                ? IsAllowedHost(context, listenerPort) && IsSameOrigin(request)
                : AdminProxyForwarding.MatchesOrigin(request, publicOrigin);
            if (context.Connection.RemoteIpAddress is null || !allowedOrigin)
            {
                await AdminMessages.WriteError(context, StatusCodes.Status403Forbidden, new("errorOrigin"));
                return;
            }

            var isLogin = HttpMethods.IsPost(request.Method) && request.Path == "/api/login";
            if (request.Path.StartsWithSegments("/api") && !isLogin && !authentication.IsAuthorized(GetBearerToken(request)))
            {
                response.Headers.WWWAuthenticate = "Bearer";
                await AdminMessages.WriteError(context, StatusCodes.Status401Unauthorized, new("errorToken"));
                return;
            }

            await next(context);
        });

        app.MapGet("/", (RequestDelegate)(context => WriteAsset(context, "index.html", "text/html; charset=utf-8")));
        app.MapGet("/app.css", (RequestDelegate)(context => WriteAsset(context, "app.css", "text/css; charset=utf-8")));
        app.MapGet("/app.js", (RequestDelegate)(context => WriteAsset(context, "app.js", "text/javascript; charset=utf-8")));
        foreach (var asset in new[] { "i18n-ui.js", "i18n-runtime.js", "i18n-errors.js", "service-settings.js", "api-keys.js", "api-docs.js" })
            app.MapGet("/" + asset, (RequestDelegate)(context => WriteAsset(context, asset, "text/javascript; charset=utf-8")));
        app.MapGet("/favicon.ico", () => TypedResults.NoContent());
        app.MapPost("/api/login", (RequestDelegate)Login);
        app.MapPost("/api/logout", (RequestDelegate)Logout);
        app.MapGet("/api/state", (RequestDelegate)(context => WriteState(context, relay.GetState())));
        app.MapGet("/api/traffic", (RequestDelegate)ReadTraffic);
        app.MapGet("/api/connections", (RequestDelegate)ReadConnections);
        app.MapPost("/api/targets/probe", (RequestDelegate)ProbeTargets);
        app.MapPut("/api/settings", (RequestDelegate)PutSettings);
        app.MapGet("/api/service-settings", (RequestDelegate)ReadServiceSettings);
        app.MapPut("/api/service-settings", (RequestDelegate)SaveServiceSettings);
        MapManagement(app);
    }

    private static bool IsAllowedHost(HttpContext context, int listenerPort)
    {
        var host = context.Request.Host;
        if (context.Connection.LocalIpAddress is not { } localAddress || (host.Port ?? 80) != listenerPort)
            return false;

        localAddress = IpRange.Normalize(localAddress);
        var literal = host.Host.AsSpan();
        if (literal.Equals("localhost", StringComparison.OrdinalIgnoreCase))
            return IPAddress.IsLoopback(localAddress);

        if (literal.Length > 1 && literal[0] == '[' && literal[^1] == ']')
            literal = literal[1..^1];

        return IPAddress.TryParse(literal, out var hostAddress) && IpRange.Normalize(hostAddress).Equals(localAddress);
    }

    private static bool IsSameOrigin(HttpRequest request)
    {
        if (!request.Headers.TryGetValue("Origin", out var origins))
            return true;

        return origins.Count == 1 && string.Equals(origins[0], $"{request.Scheme}://{request.Host}",
            StringComparison.OrdinalIgnoreCase);
    }

    private static string? GetBearerToken(HttpRequest request)
    {
        var authorization = request.Headers.Authorization;
        const string prefix = "Bearer ";
        if (authorization.Count != 1 || authorization[0] is not { } value
            || value.Length != prefix.Length + 64
            || !value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            return null;

        var token = value.AsSpan(prefix.Length);
        foreach (var character in token)
        {
            if (!Uri.IsHexDigit(character))
                return null;
        }

        return token.ToString();
    }

    private async Task Login(HttpContext context)
    {
        var input = await ReadBody(context, PortMapJsonContext.Default.AdminLoginRequest, "errorLoginBody");
        if (input is null)
            return;

        var status = authentication.Login(input.Password, out var token);
        if (token is not null)
        {
            await context.Response.WriteAsJsonAsync(new AdminLoginResponse(token), PortMapJsonContext.Default.AdminLoginResponse,
                contentType: null, cancellationToken: context.RequestAborted);
            return;
        }

        var code = status == StatusCodes.Status429TooManyRequests ? "errorLoginRate" : "errorLogin";
        await AdminMessages.WriteError(context, status, new(code));
    }

    private Task Logout(HttpContext context)
    {
        authentication.Logout(GetBearerToken(context.Request));
        context.Response.StatusCode = StatusCodes.Status204NoContent;
        return Task.CompletedTask;
    }

    private Task ReadTraffic(HttpContext context) => context.Response.WriteAsJsonAsync(relay.GetTraffic(),
        PortMapJsonContext.Default.TrafficSnapshot, contentType: null, cancellationToken: context.RequestAborted);

    private Task ReadConnections(HttpContext context)
    {
        if (!context.Request.Query.TryGetValue("ruleId", out var ids) || ids.Count != 1
            || string.IsNullOrWhiteSpace(ids[0]))
            return AdminMessages.WriteError(context, StatusCodes.Status400BadRequest, new("errorRuleId"));

        var connections = relay.GetConnections(ids[0]!);
        if (connections is null)
            return AdminMessages.WriteError(context, StatusCodes.Status404NotFound, new("errorRuleNotFound"));

        return context.Response.WriteAsJsonAsync(connections, PortMapJsonContext.Default.RuleConnections,
            contentType: null, cancellationToken: context.RequestAborted);
    }

    private async Task ProbeTargets(HttpContext context)
    {
        var input = await ReadBody(context, PortMapJsonContext.Default.TargetProbeRequest, "errorProbeBody");
        if (input is null)
            return;

        if (input.Offset < 0)
        {
            await AdminMessages.WriteError(context, StatusCodes.Status400BadRequest, new("errorProbeOffset"));
            return;
        }

        var batch = relay.GetProbeTargets(input.Revision, input.Offset, TargetProbe.BatchSize);
        if (input.Revision != batch.Revision)
        {
            await AdminMessages.WriteError(context, StatusCodes.Status409Conflict, new("errorRevision"));
            return;
        }
        if (input.Offset > batch.Total)
        {
            await AdminMessages.WriteError(context, StatusCodes.Status400BadRequest, new("errorProbeOffset"));
            return;
        }
        if (!TargetProbeGate.Wait(0))
        {
            await AdminMessages.WriteError(context, StatusCodes.Status429TooManyRequests, new("errorProbeBusy"));
            return;
        }

        TargetProbeResult[] results;
        try
        {
            results = await TargetProbe.RunAsync(batch.Rules, relay.SocketOperations, context.RequestAborted);
        }
        finally
        {
            TargetProbeGate.Release();
        }

        if (!relay.IsCurrentRevision(batch.Revision))
        {
            await AdminMessages.WriteError(context, StatusCodes.Status409Conflict, new("errorRevision"));
            return;
        }

        var nextOffset = input.Offset + results.Length;
        var response = new TargetProbeResponse(batch.Revision, nextOffset < batch.Total ? nextOffset : null, batch.Total, results);
        await context.Response.WriteAsJsonAsync(response, PortMapJsonContext.Default.TargetProbeResponse,
            contentType: null, cancellationToken: context.RequestAborted);
    }

    private async Task PutSettings(HttpContext context)
    {
        var input = await ReadBody(context, PortMapJsonContext.Default.AdminSettingsUpdate, "errorSettingsBody");
        if (input is null || !await RequireSecondary(context, input.SecondaryPassword))
            return;

        if (input.Settings is not { } settings)
        {
            await AdminMessages.WriteError(context, StatusCodes.Status400BadRequest, new("errorSettingsRequired"));
            return;
        }

        await ApplySettings(context, settings.Revision, current => settings with { MigratedApiPort = current.MigratedApiPort });
    }

    private async Task<bool> RequireSecondary(HttpContext context, string? password)
    {
        if (authentication.VerifySecondary(password, out var blocked))
            return true;

        await AdminMessages.WriteError(context, StatusCodes.Status403Forbidden,
            new(blocked ? "errorSecondaryBlocked" : "errorSecondary"));
        return false;
    }

    private Task ReadServiceSettings(HttpContext context) =>
        WriteServiceSettings(context, serviceSettings.Read(relay.GetState().Settings));

    private async Task SaveServiceSettings(HttpContext context)
    {
        var input = await ReadBody(context, PortMapJsonContext.Default.ServiceSettingsUpdate, "errorServiceBody");
        if (input is null || !await RequireSecondary(context, input.SecondaryPassword))
            return;

        ServiceSettingsResponse result;
        try
        {
            lock (_writeGate)
                result = serviceSettings.Save(input, relay.GetListeningSettings());
        }
        catch (SettingsConflictException error)
        {
            await AdminMessages.WriteError(context, StatusCodes.Status409Conflict, error.Issue);
            return;
        }
        catch (ArgumentException error)
        {
            await AdminMessages.WriteError(context, StatusCodes.Status400BadRequest,
                (error as IAdminIssueException)?.Issue ?? new("errorSettingsInvalid"));
            return;
        }
        catch (SettingsPersistenceException error)
        {
            HostDiagnostics.LogPersistenceFailure(context.RequestServices.GetRequiredService<ILogger<AdminApi>>(), error);
            await AdminMessages.WriteError(context, StatusCodes.Status409Conflict, new("errorPersist"));
            return;
        }

        await WriteServiceSettings(context, result);
    }

    private static Task WriteServiceSettings(HttpContext context, ServiceSettingsResponse result) =>
        context.Response.WriteAsJsonAsync(result, PortMapJsonContext.Default.ServiceSettingsResponse,
            contentType: null, cancellationToken: context.RequestAborted);

    private Task ApplySettings(HttpContext context, long expectedRevision, Func<MappingSettings, MappingSettings> update,
        Func<HttpContext, AdminState, Task>? respond = null, bool requireApiKey = false)
    {
        AdminState updated;
        var committed = false;
        try
        {
            lock (_writeGate)
            {
                if (requireApiKey && !_apiKeys.IsAuthorized(context.Request))
                    throw new ManagementRequestException(StatusCodes.Status401Unauthorized, new("errorApiKeyInvalid"));

                var current = relay.GetState().Settings;
                if (expectedRevision != current.Revision || current.Revision == long.MaxValue)
                    throw new SettingsConflictException("The settings revision has changed or is exhausted. Reload the current settings.",
                        new("errorRevision"));

                var next = update(current) with { Revision = current.Revision + 1 };
                var reservedPorts = serviceSettings.GetReservedPorts(next);
                relay.Apply(next, reservedPorts, () =>
                {
                    store.Save(next);
                    committed = true;
                });
                updated = relay.GetState();
            }
        }
        catch (ManagementRequestException error) when (!committed)
        {
            return error.StatusCode == StatusCodes.Status401Unauthorized
                ? WriteInvalidApiKey(context)
                : AdminMessages.WriteError(context, error.StatusCode, error.Issue);
        }
        catch (ArgumentException error) when (!committed)
        {
            return AdminMessages.WriteError(context, StatusCodes.Status400BadRequest,
                (error as IAdminIssueException)?.Issue ?? new("errorSettingsInvalid"));
        }
        catch (SettingsPersistenceException error) when (!committed)
        {
            var logger = context.RequestServices.GetRequiredService<ILogger<AdminApi>>();
            HostDiagnostics.LogPersistenceFailure(logger, error);
            return AdminMessages.WriteError(context, StatusCodes.Status409Conflict, new("errorPersist"));
        }
        catch (Exception error) when (!committed && error is (SettingsConflictException or SocketException
            or IOException { InnerException: SocketException }))
        {
            return AdminMessages.WriteError(context, StatusCodes.Status409Conflict,
                (error as IAdminIssueException)?.Issue ?? new("errorListen"));
        }

        return respond is null ? WriteState(context, updated) : respond(context, updated);
    }

    private static async Task<T?> ReadBody<T>(HttpContext context, JsonTypeInfo<T> type, string errorCode) where T : class
    {
        if (!context.Request.HasJsonContentType())
        {
            await AdminMessages.WriteError(context, StatusCodes.Status415UnsupportedMediaType, new("errorContentType"));
            return null;
        }

        try
        {
            var input = await JsonSerializer.DeserializeAsync(context.Request.Body, type, context.RequestAborted);
            if (input is not null)
                return input;
        }
        catch (JsonException)
        {
        }
        catch (BadHttpRequestException error)
        {
            await AdminMessages.WriteError(context, error.StatusCode, new("errorBodyUnreadable"));
            return null;
        }

        await AdminMessages.WriteError(context, StatusCodes.Status400BadRequest, new(errorCode));
        return null;
    }

    private static async Task WriteAsset(HttpContext context, string filename, string contentType)
    {
        using var stream = typeof(AdminApi).Assembly.GetManifestResourceStream("PortMapService.Web." + filename)
            ?? throw new InvalidOperationException($"Required admin asset '{filename}' is missing.");
        context.Response.ContentType = contentType;
        var catalog = filename == "i18n-errors.js" ? AdminMessages.BrowserCatalogScript : ReadOnlyMemory<byte>.Empty;
        context.Response.ContentLength = stream.Length + catalog.Length;
        if (!catalog.IsEmpty)
            await context.Response.Body.WriteAsync(catalog, context.RequestAborted);
        await stream.CopyToAsync(context.Response.Body, context.RequestAborted);
    }

    private Task WriteState(HttpContext context, AdminState state)
    {
        var visitorIp = forwarding.GetVisitorAddress(context)?.ToString();
        var nextLookup = serviceSettings.GetPendingApiEndpoint(state.Settings);
        var pendingApiPort = nextLookup is not null && !nextLookup.Equals(serviceSettings.ActiveLookupEndpoint)
            && nextLookup.Equals(PortMapOptions.ReadMigratedApiPort(state.Settings.MigratedApiPort))
            ? nextLookup.ToString() : null;
        var language = AdminMessages.GetLanguage(context);
        context.Response.Headers.ContentLanguage = language;
        MappingStatus[]? localized = null;
        for (var index = 0; index < state.Statuses.Length; index++)
        {
            var status = state.Statuses[index];
            if (status.Error is null && status.Issue is null)
                continue;

            var issue = status.Issue ?? new AdminIssue("errorListen");
            localized ??= (MappingStatus[])state.Statuses.Clone();
            localized[index] = status with { Error = AdminMessages.Translate(language, issue), Issue = issue };
        }

        return context.Response.WriteAsJsonAsync(new AdminStateResponse(state.Settings, localized ?? state.Statuses, visitorIp,
            _listenAddresses.Read(), pendingApiPort, serviceSettings.LookupStartupIssue),
            PortMapJsonContext.Default.AdminStateResponse,
            contentType: null, cancellationToken: context.RequestAborted);
    }
}

internal sealed record AdminStateResponse(MappingSettings Settings, MappingStatus[] Statuses, string? VisitorIp,
    string[] ListenAddresses, string? PendingApiPort,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] AdminIssue? ApiStartupIssue = null);

internal sealed class SettingsConflictException(string message, AdminIssue? issue = null)
    : InvalidOperationException(message), IAdminIssueException
{
    public AdminIssue Issue { get; } = issue ?? new("errorConflict");
}
