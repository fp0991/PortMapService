using System.Buffers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PortMapService;

internal sealed class ApiKeyStore(SettingsStore store)
{
    public const int MaxKeys = 128;
    public const int MaxFileBytes = 128 * 1024;
    private const int MaxNameLength = 80;
    private const int SecretLength = 32;
    private const string Prefix = "pms_";
    private ApiKeyRecord[]? _keys = [];

    public bool IsAvailable => Volatile.Read(ref _keys) is not null;

    public void Load(ILogger logger)
    {
        try
        {
            var records = store.LoadApiKeys();
            if (records.Length > MaxKeys)
                throw new InvalidDataException("The API key limit was exceeded.");

            var ids = new HashSet<Guid>();
            var hashes = new HashSet<string>(StringComparer.Ordinal);
            foreach (var record in records)
            {
                if (record is null || record.Id == Guid.Empty || !ids.Add(record.Id)
                    || record.Name is not { } name || !IsValidName(name) || name != name.Trim()
                    || record.CreatedAt == default || record.Hash is not { Length: SHA256.HashSizeInBytes } hash
                    || !hashes.Add(Convert.ToHexString(hash)))
                    throw new InvalidDataException("An API key record is invalid or duplicated.");
            }

            Volatile.Write(ref _keys, records);
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or System.Security.SecurityException
            or JsonException or InvalidOperationException or FormatException)
        {
            Volatile.Write(ref _keys, null);
            logger.LogWarning("API keys are unavailable. Check {ApiKeyFile} and restart the service ({ErrorType}).",
                store.ApiKeysPath, error.GetType().Name);
        }
    }

    public bool IsAuthorized(HttpRequest request)
    {
        var records = Volatile.Read(ref _keys);
        if (records is null || records.Length == 0 || !request.Headers.TryGetValue("X-API-Key", out var values)
            || values.Count != 1 || values[0] is not { } token
            || token.Length != Prefix.Length + SecretLength * 2 || !token.StartsWith(Prefix, StringComparison.Ordinal))
            return false;

        Span<byte> secret = stackalloc byte[SecretLength];
        var hex = token.AsSpan(Prefix.Length);
        if (hex.ContainsAnyInRange('A', 'F')
            || Convert.FromHexString(hex, secret, out _, out var written) != OperationStatus.Done
            || written != SecretLength)
            return false;

        Span<byte> hash = stackalloc byte[SHA256.HashSizeInBytes];
        SHA256.HashData(secret, hash);
        CryptographicOperations.ZeroMemory(secret);
        var authorized = false;
        foreach (var record in records)
            authorized |= CryptographicOperations.FixedTimeEquals(hash, record.Hash);
        return authorized;
    }

    public ApiKeyList? Read()
    {
        var records = Volatile.Read(ref _keys);
        return records is null ? null : new(records.Select(record => new ApiKeyInfo(
            record.Id.ToString("N"), record.Name, record.CreatedAt)).ToArray());
    }

    public static bool IsValidName(string? name) => name is { Length: > 0 and <= MaxNameLength }
        && !name.Any(char.IsControl);

    // Both mutations are called under the admin settings write gate, which also guards automation writes.
    public ApiKeyCreated? Create(string name)
    {
        var current = Volatile.Read(ref _keys)!;
        if (current.Length >= MaxKeys)
            return null;

        Span<byte> secret = stackalloc byte[SecretLength];
        RandomNumberGenerator.Fill(secret);
        var token = Prefix + Convert.ToHexStringLower(secret);
        var record = new ApiKeyRecord(Guid.NewGuid(), name, DateTimeOffset.UtcNow, SHA256.HashData(secret));
        CryptographicOperations.ZeroMemory(secret);
        Save([.. current, record]);
        return new(record.Id.ToString("N"), record.Name, record.CreatedAt, token);
    }

    public bool Revoke(Guid id)
    {
        var current = Volatile.Read(ref _keys)!;
        var next = current.Where(record => record.Id != id).ToArray();
        if (next.Length == current.Length)
            return false;

        Save(next);
        return true;
    }

    private void Save(ApiKeyRecord[] records)
    {
        store.SaveApiKeys(new(records));
        Volatile.Write(ref _keys, records);
    }
}

internal sealed record ApiKeyFile([property: JsonRequired] ApiKeyRecord[] Keys);
internal sealed record ApiKeyRecord([property: JsonRequired] Guid Id, [property: JsonRequired] string Name,
    [property: JsonRequired] DateTimeOffset CreatedAt, [property: JsonRequired] byte[] Hash);
internal sealed record ApiKeyInfo(string Id, string Name, DateTimeOffset CreatedAt);
internal sealed record ApiKeyList(ApiKeyInfo[] Keys);
internal sealed record ApiKeyCreated(string Id, string Name, DateTimeOffset CreatedAt, string Key);
internal sealed record ApiKeyCreateRequest(string? Name, string? SecondaryPassword);
internal sealed record ApiKeyRevokeRequest(string? SecondaryPassword);
