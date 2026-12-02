using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PortMapService;

internal sealed class ServiceAdminSettings(SettingsStore store, AdminAuthentication authentication,
    IPEndPoint activeAdmin, LookupListenerStatus lookup, ServiceAdminConfiguration initial)
{
    private PendingSettings _pending = new(initial, PasswordRestartPending: false);

    public ServiceSettingsResponse Read(MappingSettings mappings) => CreateResponse(Volatile.Read(ref _pending), mappings);

    public IPEndPoint? ActiveLookupEndpoint => lookup.Current.ActiveEndpoint;
    public AdminIssue? LookupStartupIssue => lookup.Current.Issue;

    public IPEndPoint? GetPendingApiEndpoint(MappingSettings mappings) =>
        Volatile.Read(ref _pending).Configuration.GetUsableApi(mappings);

    public IReadOnlySet<int> GetReservedPorts(MappingSettings mappings)
    {
        var desired = Volatile.Read(ref _pending).Configuration;
        var desiredApi = desired.GetUsableApi(mappings);
        var reserved = new HashSet<int> { activeAdmin.Port, desired.AdminEndpoint.Port };
        if (ActiveLookupEndpoint is { } activeApi)
            reserved.Add(activeApi.Port);
        if (desiredApi is not null)
            reserved.Add(desiredApi.Port);
        return reserved;
    }

    public ServiceSettingsResponse Save(ServiceSettingsUpdate request, MappingSettings mappings)
    {
        var current = Volatile.Read(ref _pending).Configuration;
        if (request.Revision != current.Revision || current.Revision == long.MaxValue)
            throw new SettingsConflictException("The service settings revision has changed. Reload the current settings.", new AdminIssue("errorRevision"));

        var admin = ReadEndpoint(request.AdminAddress, request.AdminPort);
        var api = request.ApiAddress is null && request.ApiPort is null
            ? null : ReadEndpoint(request.ApiAddress, request.ApiPort);
        var unchangedApi = api is not null && api.Equals(current.GetUsableApi(mappings));
        var desired = current with
        {
            Revision = current.Revision + 1,
            AdminEndpoint = admin,
            ApiEndpoint = unchangedApi && current.ApiEndpoint is null ? null : api,
            // A historical address hidden by an admin-port conflict must not become active after moving the admin port.
            ApiDisabled = api is null && (current.ApiDisabled || current.GetEffectiveApi(mappings) is not null)
        };
        try
        {
            if (unchangedApi)
                PortMapOptions.CheckServicePorts(admin.Port, api?.Port);
            PortMapOptions.CheckReservedPorts(mappings, admin.Port, unchangedApi ? null : api?.Port);
        }
        catch (ArgumentException error)
        {
            throw new ServiceSettingsValidationException(error.Message,
                (error as IAdminIssueException)?.Issue ?? new("errorServicePort"));
        }

        AdminCredentialConfig credentials;
        ServiceAdminConfiguration persisted;
        try
        {
            credentials = AdminAuthentication.ReadConfig(store.AdminAuthPath);
            persisted = AdminAuthentication.ReadServiceConfiguration(credentials, activeAdmin.Port, store.AdminAuthPath);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException
            or JsonException or InvalidOperationException)
        {
            throw new SettingsPersistenceException($"Could not read admin authentication file '{store.AdminAuthPath}'.", error);
        }

        if (persisted != current)
            throw new SettingsConflictException("The admin authentication file changed outside this service. Restart before editing its settings.", new AdminIssue("errorExternalConfig"));

        var login = string.IsNullOrEmpty(request.LoginPassword) ? credentials.LoginPassword : request.LoginPassword;
        var secondary = string.IsNullOrEmpty(request.NewSecondaryPassword)
            ? credentials.SecondaryPassword : request.NewSecondaryPassword;
        if (!AdminAuthentication.IsValidPassword(login) || !AdminAuthentication.IsValidPassword(secondary))
            throw Invalid("Passwords must be nonblank and at most 1024 UTF-8 bytes.", "errorServicePassword");
        if (string.Equals(login, secondary, StringComparison.Ordinal))
            throw Invalid("The login and secondary passwords must be different.", "errorDistinctPasswords");

        CheckBindable(admin);
        if (api is not null && !unchangedApi)
            CheckBindable(api);

        var next = new PendingSettings(desired, !authentication.MatchesActivePasswords(login, secondary));
        var response = CreateResponse(next, mappings);
        store.SaveAdminConfig(new AdminCredentialConfig
        {
            LoginPassword = login,
            SecondaryPassword = secondary,
            ListenAddress = JsonSerializer.SerializeToElement(admin.Address.ToString(), PortMapJsonContext.Default.String),
            ListenPort = JsonSerializer.SerializeToElement(admin.Port, PortMapJsonContext.Default.Int32),
            ApiPort = desired.ApiEndpoint is { } explicitApi
                ? explicitApi.Equals(current.ApiEndpoint) ? credentials.ApiPort
                    : JsonSerializer.SerializeToElement(explicitApi.ToString(), PortMapJsonContext.Default.String)
                : default,
            ApiDisabled = desired.ApiDisabled,
            TrustedAdminProxies = credentials.TrustedAdminProxies,
            MaxTotalConnections = credentials.MaxTotalConnections,
            MaxHttpConnections = credentials.MaxHttpConnections,
            Revision = desired.Revision
        });
        Volatile.Write(ref _pending, next);
        return response;
    }

    private ServiceSettingsResponse CreateResponse(PendingSettings pending, MappingSettings mappings)
    {
        var desired = pending.Configuration;
        var desiredApi = desired.GetUsableApi(mappings);
        var runtime = lookup.Current;
        var activeApi = runtime.ActiveEndpoint;
        return new ServiceSettingsResponse(desired.Revision,
            activeAdmin.Address.ToString(), activeAdmin.Port, activeApi?.Address.ToString(), activeApi?.Port,
            desired.AdminEndpoint.Address.ToString(), desired.AdminEndpoint.Port,
            desiredApi?.Address.ToString(), desiredApi?.Port,
            mappings.MigratedApiPort, pending.PasswordRestartPending, runtime.Issue);
    }

    private static IPEndPoint ReadEndpoint(string? address, int? port)
    {
        var literal = address.AsSpan().Trim();
        if (literal.Length > 1 && literal[0] == '[' && literal[^1] == ']')
            literal = literal[1..^1];

        if (literal.IndexOfAny('[', ']', '/') >= 0 || !IPAddress.TryParse(literal, out var ip)
            || (ip.AddressFamily == AddressFamily.InterNetwork && !literal.SequenceEqual(ip.ToString())))
            throw Invalid("Enter a valid IPv4 or IPv6 address.", "errorServiceAddress");
        if (port is null or < 1 or > 65535)
            throw Invalid("The port must be an integer from 1 to 65535.", "errorServicePort");

        return new IPEndPoint(IpRange.Normalize(ip), port.Value);
    }

    private void CheckBindable(IPEndPoint endpoint)
    {
        var activeApi = ActiveLookupEndpoint;
        if (endpoint.Equals(activeAdmin) || endpoint.Equals(activeApi))
            return;

        var overlapping = OverlapsActive(endpoint, activeAdmin) || OverlapsActive(endpoint, activeApi);
        var probe = overlapping ? new IPEndPoint(endpoint.Address, 0) : endpoint;
        try
        {
            PortMapOptions.ProbeListener(probe);
        }
        catch (SocketException)
        {
            throw new SettingsConflictException($"The service could not bind to {endpoint}.",
                new AdminIssue("errorListenAt", endpoint.ToString()));
        }
    }

    private static bool OverlapsActive(IPEndPoint desired, IPEndPoint? active) => active is not null
        && desired.Port == active.Port
        && (desired.Address.Equals(active.Address) || desired.Address.Equals(IPAddress.IPv6Any)
            || active.Address.Equals(IPAddress.IPv6Any)
            || (desired.AddressFamily == AddressFamily.InterNetwork && active.AddressFamily == AddressFamily.InterNetwork
                && (desired.Address.Equals(IPAddress.Any) || active.Address.Equals(IPAddress.Any))));

    private static ServiceSettingsValidationException Invalid(string error, string code) => new(error, new AdminIssue(code));

    private sealed record PendingSettings(ServiceAdminConfiguration Configuration, bool PasswordRestartPending);
}

internal sealed record ServiceAdminConfiguration(long Revision, IPEndPoint AdminEndpoint, IPEndPoint? ApiEndpoint, bool ApiDisabled,
    int MaxTotalConnections = ServiceAdminConfiguration.DefaultMaxTotalConnections,
    int MaxHttpConnections = ServiceAdminConfiguration.DefaultMaxHttpConnections)
{
    public const int DefaultMaxTotalConnections = 2048;
    public const int DefaultMaxHttpConnections = 512;

    public IPEndPoint? GetEffectiveApi(MappingSettings mappings) => ApiDisabled ? null
        : ApiEndpoint ?? PortMapOptions.ReadMigratedApiPort(mappings.MigratedApiPort);

    public IPEndPoint? GetUsableApi(MappingSettings mappings)
    {
        var endpoint = GetEffectiveApi(mappings);
        return endpoint?.Port == AdminEndpoint.Port ? null : endpoint;
    }
}

internal sealed record ServiceSettingsResponse(long Revision, string ActiveAdminAddress, int ActiveAdminPort,
    string? ActiveApiAddress, int? ActiveApiPort, string AdminAddress, int AdminPort,
    string? ApiAddress, int? ApiPort, string? MigratedApiPort, bool PasswordRestartPending,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] AdminIssue? ApiStartupIssue = null);

internal sealed class ServiceSettingsUpdate
{
    [JsonRequired]
    public long Revision { get; init; }
    [JsonRequired]
    public string? AdminAddress { get; init; }
    [JsonRequired]
    public int AdminPort { get; init; }
    [JsonRequired]
    public string? ApiAddress { get; init; }
    [JsonRequired]
    public int? ApiPort { get; init; }
    public string? LoginPassword { get; init; }
    public string? SecondaryPassword { get; init; }
    public string? NewSecondaryPassword { get; init; }
}

internal sealed class ServiceSettingsValidationException(string message, AdminIssue issue)
    : ArgumentException(message), IAdminIssueException
{
    public AdminIssue Issue { get; } = issue;
}
