using System.Globalization;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace PortMapService;

internal sealed partial class AdminApi
{
    private const string ManagementPath = "/api/management";

    internal static bool IsManagementPath(PathString path) => path.StartsWithSegments(ManagementPath);

    private void MapManagement(WebApplication app)
    {
        app.MapGet("/api/api-keys", (RequestDelegate)ReadApiKeys);
        app.MapPost("/api/api-keys", (RequestDelegate)CreateApiKey);
        app.MapDelete("/api/api-keys/{id}", (RequestDelegate)RevokeApiKey);

        var management = app.MapGroup(ManagementPath);
        management.MapGet("/rules", (RequestDelegate)ReadManagementRules);
        management.MapPost("/rules", (RequestDelegate)CreateManagementRule);
        management.MapDelete("/rules", (RequestDelegate)DeleteManagementRule);

        MapIpList("/global/whitelist", global: true, allow: true);
        MapIpList("/global/blacklist", global: true, allow: false);
        MapIpList("/rules/whitelist", global: false, allow: true);
        MapIpList("/rules/blacklist", global: false, allow: false);

        void MapIpList(string path, bool global, bool allow)
        {
            management.MapGet(path, (RequestDelegate)(context => ReadManagementIpList(context, global, allow)));
            management.MapPut(path, (RequestDelegate)(context => SaveManagementIpList(context, global, allow)));
        }
    }

    private static Task WriteInvalidApiKey(HttpContext context)
    {
        context.Response.Headers.WWWAuthenticate = "ApiKey";
        return AdminMessages.WriteError(context, StatusCodes.Status401Unauthorized, new("errorApiKeyInvalid"));
    }

    private static Task WriteUnavailableKeys(HttpContext context) =>
        AdminMessages.WriteError(context, StatusCodes.Status503ServiceUnavailable, new("errorApiKeyUnavailable"));

    private Task ReadApiKeys(HttpContext context) => _apiKeys.Read() is { } keys
        ? WriteManagementJson(context, keys, PortMapJsonContext.Default.ApiKeyList)
        : WriteUnavailableKeys(context);

    private async Task CreateApiKey(HttpContext context)
    {
        var input = await ReadBody(context, PortMapJsonContext.Default.ApiKeyCreateRequest, "errorApiKeyBody");
        if (input is null || !await RequireSecondary(context, input.SecondaryPassword))
            return;
        if (!_apiKeys.IsAvailable)
        {
            await WriteUnavailableKeys(context);
            return;
        }

        var name = input.Name?.Trim();
        if (!ApiKeyStore.IsValidName(name))
        {
            await AdminMessages.WriteError(context, StatusCodes.Status400BadRequest, new("errorApiKeyName"));
            return;
        }

        ApiKeyCreated? created;
        try
        {
            lock (_writeGate)
                created = _apiKeys.Create(name!);
        }
        catch (SettingsPersistenceException error)
        {
            await WriteKeyPersistenceFailure(context, error);
            return;
        }

        if (created is null)
        {
            await AdminMessages.WriteError(context, StatusCodes.Status409Conflict, new("errorApiKeyLimit"));
            return;
        }

        context.Response.StatusCode = StatusCodes.Status201Created;
        await WriteManagementJson(context, created, PortMapJsonContext.Default.ApiKeyCreated);
    }

    private async Task RevokeApiKey(HttpContext context)
    {
        var input = await ReadBody(context, PortMapJsonContext.Default.ApiKeyRevokeRequest, "errorApiKeyBody");
        if (input is null || !await RequireSecondary(context, input.SecondaryPassword))
            return;
        if (!_apiKeys.IsAvailable)
        {
            await WriteUnavailableKeys(context);
            return;
        }

        if (!Guid.TryParseExact(context.Request.RouteValues["id"] as string, "N", out var id))
        {
            await AdminMessages.WriteError(context, StatusCodes.Status400BadRequest, new("errorApiKeyId"));
            return;
        }

        bool revoked;
        try
        {
            lock (_writeGate)
                revoked = _apiKeys.Revoke(id);
        }
        catch (SettingsPersistenceException error)
        {
            await WriteKeyPersistenceFailure(context, error);
            return;
        }

        if (!revoked)
        {
            await AdminMessages.WriteError(context, StatusCodes.Status404NotFound, new("errorApiKeyNotFound"));
            return;
        }

        context.Response.StatusCode = StatusCodes.Status204NoContent;
    }

    private static Task WriteKeyPersistenceFailure(HttpContext context, SettingsPersistenceException error)
    {
        HostDiagnostics.LogPersistenceFailure(context.RequestServices.GetRequiredService<ILogger<AdminApi>>(), error);
        return AdminMessages.WriteError(context, StatusCodes.Status409Conflict, new("errorPersist"));
    }

    private Task ReadManagementRules(HttpContext context)
    {
        var settings = relay.GetState().Settings;
        return WriteManagementJson(context, new ManagementRules(settings.Revision, settings.Mappings),
            PortMapJsonContext.Default.ManagementRules);
    }

    private async Task CreateManagementRule(HttpContext context)
    {
        var input = await ReadBody(context, PortMapJsonContext.Default.ManagementRuleRequest, "errorInput");
        if (input is null)
            return;
        if (input.Rule is not { } rule)
        {
            await AdminMessages.WriteError(context, StatusCodes.Status400BadRequest, new("errorInput"));
            return;
        }

        var id = Guid.NewGuid().ToString("N");
        await ApplySettings(context, input.Revision,
            current => current with { Mappings = [.. current.Mappings, rule with { Id = id }] },
            (responseContext, state) =>
            {
                responseContext.Response.StatusCode = StatusCodes.Status201Created;
                return WriteManagementJson(responseContext, new ManagementRuleCreated(state.Settings.Revision, id),
                    PortMapJsonContext.Default.ManagementRuleCreated);
            }, requireApiKey: true);
    }

    private Task DeleteManagementRule(HttpContext context)
    {
        var ruleId = ReadRuleId(context.Request);
        if (ruleId is null)
            return AdminMessages.WriteError(context, StatusCodes.Status400BadRequest, new("errorRuleId"));

        var revisions = context.Request.Query["revision"];
        if (revisions.Count != 1 || !long.TryParse(revisions[0], NumberStyles.None, CultureInfo.InvariantCulture, out var revision))
            return AdminMessages.WriteError(context, StatusCodes.Status400BadRequest, new("errorInput"));

        return ApplySettings(context, revision, current =>
        {
            var index = FindRule(current, ruleId);
            return current with { Mappings = [.. current.Mappings.AsSpan(0, index), .. current.Mappings.AsSpan(index + 1)] };
        }, (responseContext, state) => WriteManagementJson(responseContext, new ManagementRevision(state.Settings.Revision),
            PortMapJsonContext.Default.ManagementRevision), requireApiKey: true);
    }

    private Task ReadManagementIpList(HttpContext context, bool global, bool allow)
    {
        var settings = relay.GetState().Settings;
        if (global)
            return WriteIpList(context, settings.Revision, allow ? settings.GlobalAllow : settings.GlobalDeny);

        var ruleId = ReadRuleId(context.Request);
        if (ruleId is null)
            return AdminMessages.WriteError(context, StatusCodes.Status400BadRequest, new("errorRuleId"));

        var index = FindRuleIndex(settings, ruleId);
        if (index < 0)
            return AdminMessages.WriteError(context, StatusCodes.Status404NotFound, new("errorRuleNotFound"));

        var rule = settings.Mappings[index];
        return WriteIpList(context, settings.Revision, allow ? rule.Allow : rule.Deny);
    }

    private async Task SaveManagementIpList(HttpContext context, bool global, bool allow)
    {
        var ruleId = global ? null : ReadRuleId(context.Request);
        if (!global && ruleId is null)
        {
            await AdminMessages.WriteError(context, StatusCodes.Status400BadRequest, new("errorRuleId"));
            return;
        }

        var input = await ReadBody(context, PortMapJsonContext.Default.ManagementIpList, "errorInput");
        if (input is null)
            return;
        if (input.Entries is not { } entries)
        {
            await AdminMessages.WriteError(context, StatusCodes.Status400BadRequest, new("errorInput"));
            return;
        }

        await ApplySettings(context, input.Revision, current =>
        {
            if (ruleId is null)
                return allow ? current with { GlobalAllow = entries } : current with { GlobalDeny = entries };

            var index = FindRule(current, ruleId);
            var rules = (MappingRule[])current.Mappings.Clone();
            var rule = rules[index];
            rules[index] = allow ? rule with { Allow = entries } : rule with { Deny = entries };
            return current with { Mappings = rules };
        }, (responseContext, state) => WriteIpList(responseContext, state.Settings.Revision, entries), requireApiKey: true);
    }

    private static string? ReadRuleId(HttpRequest request)
    {
        var ids = request.Query["ruleId"];
        return ids.Count == 1 && !string.IsNullOrWhiteSpace(ids[0]) ? ids[0] : null;
    }

    private static int FindRuleIndex(MappingSettings settings, string id) => Array.FindIndex(settings.Mappings,
        rule => string.Equals(rule.Id, id, StringComparison.OrdinalIgnoreCase));

    private static int FindRule(MappingSettings settings, string id)
    {
        var index = FindRuleIndex(settings, id);
        return index >= 0 ? index : throw new ManagementRequestException(StatusCodes.Status404NotFound, new("errorRuleNotFound"));
    }

    private static Task WriteIpList(HttpContext context, long revision, string[] entries) => WriteManagementJson(context,
        new ManagementIpList(revision, entries), PortMapJsonContext.Default.ManagementIpList);

    private static Task WriteManagementJson<T>(HttpContext context, T value, JsonTypeInfo<T> type) =>
        context.Response.WriteAsJsonAsync(value, type, contentType: null, cancellationToken: context.RequestAborted);

    private sealed class ManagementRequestException(int statusCode, AdminIssue issue) : Exception
    {
        public int StatusCode { get; } = statusCode;
        public AdminIssue Issue { get; } = issue;
    }
}

internal sealed record ManagementRules(long Revision, MappingRule[] Rules);
internal sealed record ManagementRuleRequest([property: JsonRequired] long Revision, [property: JsonRequired] MappingRule? Rule);
internal sealed record ManagementRuleCreated(long Revision, string Id);
internal sealed record ManagementRevision(long Revision);
internal sealed record ManagementIpList([property: JsonRequired] long Revision, [property: JsonRequired] string[]? Entries);
