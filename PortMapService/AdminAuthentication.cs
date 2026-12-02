using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PortMapService;

internal sealed class AdminAuthentication(byte[] loginHash, byte[] secondaryHash)
{
    private const int MaxPasswordBytes = 1024;
    public const int MaxConfigBytes = 32 * 1024;
    private const int MaxSessions = 64;
    private const int MaxFailures = 8;
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(8);
    private static readonly TimeSpan FailureWindowLength = TimeSpan.FromMinutes(1);
    private readonly object _gate = new();
    private readonly Dictionary<string, long> _sessions = new(StringComparer.Ordinal);
    private FailureWindow _loginFailures;
    private FailureWindow _secondaryFailures;

    public static (ServiceAdminConfiguration Configuration, AdminAuthentication Authentication, AdminProxyForwarding Forwarding) Load(
        string path, int fallbackPort)
    {
        try
        {
            var config = ReadConfig(path);
            var configuration = ReadServiceConfiguration(config, fallbackPort, path);
            var forwarding = AdminProxyForwarding.Parse(config.TrustedAdminProxies, path);

            var login = new byte[SHA256.HashSizeInBytes];
            var secondary = new byte[SHA256.HashSizeInBytes];
            if (!TryHashPassword(config.LoginPassword, login) || !TryHashPassword(config.SecondaryPassword, secondary)
                || CryptographicOperations.FixedTimeEquals(login, secondary))
                throw new InvalidDataException($"Admin authentication file '{path}' requires distinct, nonblank loginPassword and secondaryPassword values, each at most {MaxPasswordBytes} UTF-8 bytes.");

            return (configuration, new AdminAuthentication(login, secondary), forwarding);
        }
        catch (FileNotFoundException)
        {
            throw new InvalidDataException($"Admin authentication file '{path}' is missing. Create it with loginPassword and secondaryPassword before starting the service.");
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException)
        {
            throw new InvalidDataException($"Admin authentication file '{path}' must contain a valid JSON object with loginPassword and secondaryPassword strings and optional listenAddress, listenPort, ApiPort, apiDisabled, revision, trustedAdminProxies, maxTotalConnections and maxHttpConnections fields.", error);
        }
    }

    public static AdminCredentialConfig ReadConfig(string path)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length > MaxConfigBytes)
            throw new InvalidDataException($"Admin authentication file '{path}' exceeds {MaxConfigBytes} bytes.");

        return JsonSerializer.Deserialize(stream, PortMapJsonContext.Default.AdminCredentialConfig)
            ?? throw new JsonException();
    }

    public static ServiceAdminConfiguration ReadServiceConfiguration(AdminCredentialConfig config, int fallbackPort, string path)
    {
        if (config.Revision < 0)
            throw new InvalidDataException($"Admin authentication file '{path}': revision must be nonnegative.");

        var endpoint = ReadEndpoint(config, fallbackPort, path);
        var lookupEndpoint = config.ApiDisabled ? null : ReadLookupEndpoint(config.ApiPort, path);
        if (!config.ApiDisabled && lookupEndpoint?.Port == endpoint.Port)
            throw new InvalidDataException($"Admin authentication file '{path}': ApiPort must use a different port from the admin interface.");

        return new ServiceAdminConfiguration(config.Revision, endpoint, lookupEndpoint, config.ApiDisabled,
            ReadConnectionLimit(config.MaxTotalConnections, ServiceAdminConfiguration.DefaultMaxTotalConnections, "maxTotalConnections", path),
            ReadConnectionLimit(config.MaxHttpConnections, ServiceAdminConfiguration.DefaultMaxHttpConnections, "maxHttpConnections", path));
    }

    private static int ReadConnectionLimit(int? limit, int fallback, string field, string path)
    {
        if (limit is < 1 or > 65535)
            throw new InvalidDataException($"Admin authentication file '{path}': {field} must be from 1 to 65535.");
        return limit ?? fallback;
    }

    private static IPEndPoint ReadEndpoint(AdminCredentialConfig config, int fallbackPort, string path)
    {
        var address = IPAddress.Loopback;
        if (config.ListenAddress.ValueKind != JsonValueKind.Undefined)
        {
            var literal = config.ListenAddress.ValueKind == JsonValueKind.String
                ? config.ListenAddress.GetString().AsSpan()
                : default;
            if (literal.Length > 1 && literal[0] == '[' && literal[^1] == ']')
                literal = literal[1..^1];

            if (literal.IndexOfAny('[', ']', '/') >= 0 || !IPAddress.TryParse(literal, out var configuredAddress))
                throw new InvalidDataException($"Admin authentication file '{path}': listenAddress must be an IPv4 or IPv6 address.");
            address = configuredAddress;
        }

        var port = fallbackPort;
        if (config.ListenPort.ValueKind != JsonValueKind.Undefined
            && (config.ListenPort.ValueKind != JsonValueKind.Number || !config.ListenPort.TryGetInt32(out port)
                || port is < 1 or > 65535))
            throw new InvalidDataException($"Admin authentication file '{path}': listenPort must be an integer between 1 and 65535.");

        return new IPEndPoint(address, port);
    }

    private static IPEndPoint? ReadLookupEndpoint(JsonElement apiPort, string path)
    {
        if (apiPort.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
            return null;

        if (apiPort.ValueKind == JsonValueKind.Number && apiPort.TryGetInt32(out var port) && port is >= 1 and <= 65535)
            return new IPEndPoint(IPAddress.Any, port);

        if (apiPort.ValueKind == JsonValueKind.String && LookupEndpointValue.TryParse(apiPort.GetString(), out var endpoint)
            && endpoint is not null)
            return endpoint;

        throw new InvalidDataException($"Admin authentication file '{path}': ApiPort must be an IP address with port or an integer between 1 and 65535.");
    }

    public int Login(string? password, out string? token)
    {
        lock (_gate)
        {
            token = null;
            var now = TimeProvider.System.GetTimestamp();
            if (!CheckPassword(password, loginHash, ref _loginFailures, now, out var blocked))
                return blocked ? StatusCodes.Status429TooManyRequests : StatusCodes.Status401Unauthorized;

            foreach (var session in _sessions)
            {
                if (HasExpired(session.Value, now))
                    _sessions.Remove(session.Key);
            }

            if (_sessions.Count >= MaxSessions)
                return StatusCodes.Status429TooManyRequests;

            token = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
            _sessions.Add(GetSessionKey(token), now);
            return StatusCodes.Status200OK;
        }
    }

    public bool IsAuthorized(string? token)
    {
        if (token is null)
            return false;

        var key = GetSessionKey(token);
        lock (_gate)
        {
            if (!_sessions.TryGetValue(key, out var issued))
                return false;

            if (!HasExpired(issued, TimeProvider.System.GetTimestamp()))
                return true;

            _sessions.Remove(key);
            return false;
        }
    }

    public void Logout(string? token)
    {
        if (token is null)
            return;

        var key = GetSessionKey(token);
        lock (_gate)
            _sessions.Remove(key);
    }

    public bool VerifySecondary(string? password, out bool blocked)
    {
        lock (_gate)
            return CheckPassword(password, secondaryHash, ref _secondaryFailures, TimeProvider.System.GetTimestamp(), out blocked);
    }

    public bool MatchesActivePasswords(string? login, string? secondary) =>
        MatchesPassword(login, loginHash) && MatchesPassword(secondary, secondaryHash);

    private static bool CheckPassword(string? password, byte[] expected, ref FailureWindow failures, long now, out bool blocked)
    {
        if (failures.Count != 0 && TimeProvider.System.GetElapsedTime(failures.Start, now) >= FailureWindowLength)
            failures = default;

        blocked = failures.Count >= MaxFailures;
        if (blocked)
            return false;

        if (MatchesPassword(password, expected))
        {
            failures = default;
            return true;
        }

        if (failures.Count == 0)
            failures.Start = now;
        failures.Count++;
        return false;
    }

    private static bool MatchesPassword(string? password, byte[] expected)
    {
        Span<byte> supplied = stackalloc byte[SHA256.HashSizeInBytes];
        var matches = TryHashPassword(password, supplied) && CryptographicOperations.FixedTimeEquals(supplied, expected);
        CryptographicOperations.ZeroMemory(supplied);
        return matches;
    }

    public static bool IsValidPassword(string? password) => GetPasswordByteCount(password) > 0;

    private static int GetPasswordByteCount(string? password)
    {
        if (password is null || password.Length > MaxPasswordBytes || string.IsNullOrWhiteSpace(password))
            return 0;

        var byteCount = Encoding.UTF8.GetByteCount(password);
        return byteCount <= MaxPasswordBytes ? byteCount : 0;
    }

    private static bool TryHashPassword(string? password, Span<byte> hash)
    {
        var byteCount = GetPasswordByteCount(password);
        if (byteCount == 0)
            return false;

        Span<byte> bytes = stackalloc byte[byteCount];
        Encoding.UTF8.GetBytes(password, bytes);
        SHA256.HashData(bytes, hash);
        CryptographicOperations.ZeroMemory(bytes);
        return true;
    }

    private static string GetSessionKey(string token)
    {
        Span<byte> bytes = stackalloc byte[64];
        Span<byte> hash = stackalloc byte[SHA256.HashSizeInBytes];
        var written = Encoding.ASCII.GetBytes(token, bytes);
        SHA256.HashData(bytes[..written], hash);
        CryptographicOperations.ZeroMemory(bytes);
        return Convert.ToHexStringLower(hash);
    }

    private static bool HasExpired(long issued, long now) => TimeProvider.System.GetElapsedTime(issued, now) >= SessionLifetime;

    private struct FailureWindow
    {
        public long Start;
        public int Count;
    }
}

internal sealed class AdminCredentialConfig
{
    public string? LoginPassword { get; init; }
    public string? SecondaryPassword { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public JsonElement ListenAddress { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public JsonElement ListenPort { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public JsonElement TrustedAdminProxies { get; init; }
    [JsonPropertyName("ApiPort")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public JsonElement ApiPort { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ApiDisabled { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public long Revision { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? MaxTotalConnections { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? MaxHttpConnections { get; init; }
}

internal sealed class AdminLoginRequest
{
    public string? Password { get; init; }
}

internal sealed record AdminLoginResponse(string Token);

internal sealed class AdminSettingsUpdate
{
    public MappingSettings? Settings { get; init; }
    public string? SecondaryPassword { get; init; }
}
