using System.Buffers;
using System.Security.AccessControl;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PortMapService;

internal sealed class SettingsStore(string dataDirectory)
{
    private static readonly string[] RuleFields = ["id", "name", "enabled", "listenAddress", "listenPort", "targetHost",
        "targetPort", "allow", "deny", "autoBanLimit", "autoBanMinutes", "maxConnections", "legacyXor"];
    private Dictionary<string, PreservedRule> _preservedRules = new(StringComparer.OrdinalIgnoreCase);

    private string SettingsPath => Path.Combine(dataDirectory, "settings.json");
    public string AdminAuthPath => Path.Combine(dataDirectory, "admin-auth.json");
    public string ApiKeysPath => Path.Combine(dataDirectory, "api-keys.json");
    public IReadOnlyDictionary<string, AdminIssue> RuleReadIssues =>
        _preservedRules.ToDictionary(entry => entry.Key, entry => entry.Value.Issue, StringComparer.OrdinalIgnoreCase);

    public FileStream AcquireLock()
    {
        Directory.CreateDirectory(dataDirectory);
        return new FileStream(Path.Combine(dataDirectory, "service.lock"),
            FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
    }

    public MappingSettings Load()
    {
        try
        {
            using var stream = File.OpenRead(SettingsPath);
            using var document = JsonDocument.Parse(stream);
            var settings = ReadHeader(document.RootElement, out var rows);
            var rules = ReadRules(rows, out var preserved);
            _preservedRules = preserved;
            return settings with { Mappings = rules };
        }
        catch (FileNotFoundException)
        {
            _preservedRules = new(StringComparer.OrdinalIgnoreCase);
            return new MappingSettings();
        }
        catch (JsonException error)
        {
            throw new InvalidDataException($"Settings file '{SettingsPath}' must contain a valid settings object.", error);
        }
    }

    public void Save(MappingSettings settings)
    {
        try
        {
            var preserved = GetPreservedRules(settings);
            WriteAtomically(SettingsPath, stream => WriteSettings(stream, settings, preserved));
            _preservedRules = preserved;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new SettingsPersistenceException($"Could not save settings file '{SettingsPath}': {error.Message}", error);
        }
    }

    public void InitializeSettingsIfMissing() => TryWriteInitialFile(SettingsPath,
        stream => JsonSerializer.Serialize(stream, new MappingSettings(), PortMapJsonContext.Default.MappingSettings));

    public bool TryInitializeAdminConfig(AdminCredentialConfig config) => TryWriteInitialFile(AdminAuthPath,
        stream => WriteAdminConfig(stream, config), CreatePrivateTemporaryFile);

    private static MappingSettings ReadHeader(JsonElement root, out JsonElement rows)
    {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("mappings", out rows)
            || rows.ValueKind != JsonValueKind.Array)
            throw new JsonException("settings.json must contain a settings object and a mappings array.");

        var names = new HashSet<string>(StringComparer.Ordinal);
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            foreach (var property in root.EnumerateObject())
            {
                if (!names.Add(property.Name))
                    throw new JsonException("The settings object contains a duplicate property.");

                if (property.NameEquals("mappings"))
                {
                    writer.WriteStartArray("mappings");
                    writer.WriteEndArray();
                }
                else
                {
                    property.WriteTo(writer);
                }
            }
            writer.WriteEndObject();
        }

        return JsonSerializer.Deserialize(buffer.WrittenSpan, PortMapJsonContext.Default.MappingSettings)
            ?? throw new JsonException("settings.json must contain a settings object.");
    }

    private static MappingRule[] ReadRules(JsonElement rows, out Dictionary<string, PreservedRule> preserved)
    {
        var count = rows.GetArrayLength();
        var rules = new MappingRule[count];
        var issues = new AdminIssue?[count];
        var realIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var acceptedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var index = 0;
        foreach (var row in rows.EnumerateArray())
        {
            rules[index] = ReadRule(row, index, realIds, out var issue)!;
            if (issue is null && !acceptedIds.Add(rules[index].Id))
                issue = new AdminIssue("errorDuplicateId", $"mappings[{index}].id");
            issues[index++] = issue;
        }

        preserved = new(StringComparer.OrdinalIgnoreCase);
        index = 0;
        foreach (var row in rows.EnumerateArray())
        {
            if (issues[index] is { } issue)
            {
                var stem = $"invalid-rule-{index + 1}";
                var id = stem;
                for (var suffix = 2; !realIds.Add(id); suffix++)
                    id = $"{stem}-{suffix}";

                var projection = ProjectRule(row, id);
                rules[index] = projection;
                preserved.Add(id, new PreservedRule(projection, row.Clone(), issue));
            }
            index++;
        }

        return rules;
    }

    private static MappingRule? ReadRule(JsonElement row, int index, HashSet<string> realIds, out AdminIssue? issue)
    {
        var path = $"mappings[{index}]";
        issue = new AdminIssue("errorRuleJson", path);
        if (row.ValueKind != JsonValueKind.Object)
            return null;

        try
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            var unique = true;
            foreach (var property in row.EnumerateObject())
            {
                string name;
                try { name = property.Name; }
                catch (InvalidOperationException)
                {
                    unique = false;
                    continue;
                }
                unique &= names.Add(name);
                if (name == "id" && ReadString(property.Value) is { } id && !string.IsNullOrWhiteSpace(id))
                    realIds.Add(id);
            }
            if (!unique)
                return null;

            var rule = row.Deserialize(PortMapJsonContext.Default.MappingRule);
            if (rule is null)
                return null;
            if (string.IsNullOrWhiteSpace(rule.Id))
            {
                issue = new AdminIssue("errorRequired", path + ".id");
                return null;
            }

            var missing = rule.Name is null ? "name" : rule.ListenAddress is null ? "listenAddress"
                : !row.TryGetProperty("listenPort", out _) ? "listenPort" : rule.TargetHost is null ? "targetHost"
                : !row.TryGetProperty("targetPort", out _) ? "targetPort" : null;
            if (missing is not null)
            {
                issue = new AdminIssue("errorRequired", path + "." + missing);
                return null;
            }

            var invalid = rule.Allow is null || rule.Allow.Any(value => value is null) ? "allow"
                : rule.Deny is null || rule.Deny.Any(value => value is null) ? "deny"
                : !double.IsFinite(rule.AutoBanMinutes) ? "autoBanMinutes" : null;
            if (invalid is not null)
            {
                issue = new AdminIssue("errorRuleJson", path + "." + invalid);
                return null;
            }

            issue = null;
            return rule;
        }
        catch (JsonException error)
        {
            if (error.Path is { } jsonPath && jsonPath.StartsWith("$.", StringComparison.Ordinal))
            {
                var field = jsonPath[2..].Split('[', '.')[0];
                if (Array.IndexOf(RuleFields, field) >= 0)
                    issue = new AdminIssue("errorRuleJson", path + "." + field);
            }
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private static MappingRule ProjectRule(JsonElement row, string id)
    {
        try
        {
            return new MappingRule
            {
                Id = id,
                Name = ReadString(row, "name") ?? "",
                Enabled = false,
                ListenAddress = ReadString(row, "listenAddress") ?? "",
                ListenPort = ReadInt(row, "listenPort", 0),
                TargetHost = ReadString(row, "targetHost") ?? "",
                TargetPort = ReadInt(row, "targetPort", 0),
                Allow = ReadStringList(row, "allow"),
                Deny = ReadStringList(row, "deny"),
                AutoBanLimit = ReadInt(row, "autoBanLimit", 0),
                AutoBanMinutes = ReadProperty(row, "autoBanMinutes") is { ValueKind: JsonValueKind.Number } minutes
                    && minutes.TryGetDouble(out var duration) && double.IsFinite(duration) ? duration : 30,
                MaxConnections = ReadInt(row, "maxConnections", 256),
                LegacyXor = ReadProperty(row, "legacyXor").ValueKind == JsonValueKind.True
            };
        }
        catch (InvalidOperationException)
        {
            // Property lookup can decode a malformed name before reaching the requested field.
            return new MappingRule { Id = id, Enabled = false, ListenAddress = "", Allow = ["?"], Deny = ["?"] };
        }
    }

    private static JsonElement ReadProperty(JsonElement row, string name) =>
        row.ValueKind == JsonValueKind.Object && row.TryGetProperty(name, out var value) ? value : default;

    private static string? ReadString(JsonElement row, string name) => ReadString(ReadProperty(row, name));

    private static string? ReadString(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.String)
            return null;

        try { return value.GetString(); }
        catch (InvalidOperationException) { return null; }
    }

    private static int ReadInt(JsonElement row, string name, int fallback) =>
        ReadProperty(row, name) is { ValueKind: JsonValueKind.Number } value && value.TryGetInt32(out var number)
            ? number : fallback;

    private static string[] ReadStringList(JsonElement row, string name)
    {
        var list = ReadProperty(row, name);
        if (list.ValueKind != JsonValueKind.Array)
            return ["?"];

        var entries = new string[list.GetArrayLength()];
        var index = 0;
        foreach (var value in list.EnumerateArray())
        {
            if (ReadString(value) is not { } text)
                return ["?"];
            entries[index++] = text;
        }

        return entries;
    }

    private Dictionary<string, PreservedRule> GetPreservedRules(MappingSettings settings)
    {
        var matches = new Dictionary<string, PreservedRule>(StringComparer.OrdinalIgnoreCase);
        if (_preservedRules.Count == 0)
            return matches;

        foreach (var rule in settings.Mappings ?? [])
        {
            if (rule?.Id is { } id && _preservedRules.TryGetValue(id, out var saved) && saved.Projection.HasSameValues(rule))
                matches.TryAdd(id, saved);
        }
        return matches;
    }

    private static void WriteSettings(Stream stream, MappingSettings settings, Dictionary<string, PreservedRule> preserved)
    {
        if (preserved.Count == 0)
        {
            JsonSerializer.Serialize(stream, settings, PortMapJsonContext.Default.MappingSettings);
            return;
        }

        var header = JsonSerializer.SerializeToElement(settings with { Mappings = [] }, PortMapJsonContext.Default.MappingSettings);
        using var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true });
        writer.WriteStartObject();
        foreach (var property in header.EnumerateObject())
        {
            if (!property.NameEquals("mappings"))
            {
                property.WriteTo(writer);
                continue;
            }

            writer.WriteStartArray("mappings");
            foreach (var rule in settings.Mappings)
            {
                if (preserved.TryGetValue(rule.Id, out var original))
                    writer.WriteRawValue(original.Raw.GetRawText(), skipInputValidation: true);
                else
                    JsonSerializer.Serialize(writer, rule, PortMapJsonContext.Default.MappingRule);
            }
            writer.WriteEndArray();
        }
        writer.WriteEndObject();
    }

    public void WriteFatalDiagnostic(string message) => WriteAtomically(
        Path.Combine(dataDirectory, "last-fatal-error.log"),
        stream => stream.Write(Encoding.UTF8.GetBytes(message + Environment.NewLine)));

    public ApiKeyRecord[] LoadApiKeys()
    {
        try
        {
            using var stream = File.OpenRead(ApiKeysPath);
            if (stream.Length > ApiKeyStore.MaxFileBytes)
                throw new InvalidDataException("The API key file exceeds the size limit.");

            using var document = JsonDocument.Parse(stream, new JsonDocumentOptions { AllowDuplicateProperties = false });
            return document.RootElement.Deserialize(PortMapJsonContext.Default.ApiKeyFile)?.Keys
                ?? throw new InvalidDataException("The API key file must contain a keys array.");
        }
        catch (FileNotFoundException)
        {
            return [];
        }
    }

    public void SaveApiKeys(ApiKeyFile keys)
    {
        try
        {
            WriteAtomically(ApiKeysPath,
                stream => JsonSerializer.Serialize(stream, keys, PortMapJsonContext.Default.ApiKeyFile),
                CreatePrivateTemporaryFile,
                preserveWindowsAcl: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            throw new SettingsPersistenceException($"Could not save API key file '{ApiKeysPath}'.", error);
        }
    }

    public void SaveAdminConfig(AdminCredentialConfig config)
    {
        try
        {
            WriteAtomically(AdminAuthPath, stream => WriteAdminConfig(stream, config), CreateAuthTemporaryFile);
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            throw new SettingsPersistenceException($"Could not save admin authentication file '{AdminAuthPath}'.", error);
        }
    }

    private static void WriteAdminConfig(Stream stream, AdminCredentialConfig config)
    {
        JsonSerializer.Serialize(stream, config, PortMapJsonContext.Default.AdminCredentialConfig);
        if (stream.Length > AdminAuthentication.MaxConfigBytes)
            throw new InvalidDataException("The updated admin authentication file would exceed the size limit.");
    }

    private FileStream CreateAuthTemporaryFile(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            var permissions = new FileInfo(AdminAuthPath).GetAccessControl(AccessControlSections.Access);
            return new FileInfo(path).Create(FileMode.CreateNew, FileSystemRights.Write, FileShare.None,
                4096, FileOptions.None, permissions);
        }

        return new FileStream(path, new FileStreamOptions
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            UnixCreateMode = File.GetUnixFileMode(AdminAuthPath)
        });
    }

    private static FileStream CreatePrivateTemporaryFile(string path)
    {
        var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None };
        if (!OperatingSystem.IsWindows())
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        return new FileStream(path, options);
    }

    private static bool TryWriteInitialFile(string path, Action<FileStream> write, Func<string, FileStream>? openTemporary = null)
    {
        if (File.Exists(path))
            return false;

        try
        {
            WriteAtomically(path, write, openTemporary, overwrite: false);
            return true;
        }
        catch (IOException error) when ((error.HResult & 0xffff) is 80 or 183 && File.Exists(path))
        {
            return false;
        }
    }

    private static void WriteAtomically(string path, Action<FileStream> write,
        Func<string, FileStream>? openTemporary = null, bool preserveWindowsAcl = false, bool overwrite = true)
    {
        var temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        var created = false;
        try
        {
            using (var stream = openTemporary is null
                ? new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None)
                : openTemporary(temporaryPath))
            {
                created = true;
                write(stream);
                stream.Flush(flushToDisk: true);
            }

            if (preserveWindowsAcl && OperatingSystem.IsWindows())
            {
                // Replacement preserves a customized key-file ACL. First publication inherits the data directory ACL.
                if (File.Exists(path))
                    File.Replace(temporaryPath, path, destinationBackupFileName: null);
                else
                    File.Move(temporaryPath, path);
            }
            else
            {
                File.Move(temporaryPath, path, overwrite);
            }
        }
        catch
        {
            if (created)
            {
                try { File.Delete(temporaryPath); }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
            }

            throw;
        }
    }

    private sealed record PreservedRule(MappingRule Projection, JsonElement Raw, AdminIssue Issue);
}

internal sealed class SettingsPersistenceException(string message, Exception innerException) : IOException(message, innerException);

internal sealed record ApiError(string Error, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] AdminIssue? Issue = null);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    WriteIndented = true, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow)]
[JsonSerializable(typeof(MappingSettings))]
[JsonSerializable(typeof(MappingRule))]
[JsonSerializable(typeof(AdminStateResponse))]
[JsonSerializable(typeof(ApiError))]
[JsonSerializable(typeof(AdminCredentialConfig))]
[JsonSerializable(typeof(AdminLoginRequest))]
[JsonSerializable(typeof(AdminLoginResponse))]
[JsonSerializable(typeof(AdminSettingsUpdate))]
[JsonSerializable(typeof(ClientEndpointResponse))]
[JsonSerializable(typeof(TargetProbeRequest))]
[JsonSerializable(typeof(TargetProbeResponse))]
[JsonSerializable(typeof(TrafficSnapshot))]
[JsonSerializable(typeof(RuleConnections))]
[JsonSerializable(typeof(ServiceSettingsUpdate))]
[JsonSerializable(typeof(ServiceSettingsResponse))]
[JsonSerializable(typeof(ApiKeyFile))]
[JsonSerializable(typeof(ApiKeyList))]
[JsonSerializable(typeof(ApiKeyCreated))]
[JsonSerializable(typeof(ApiKeyCreateRequest))]
[JsonSerializable(typeof(ApiKeyRevokeRequest))]
[JsonSerializable(typeof(ManagementRules))]
[JsonSerializable(typeof(ManagementRuleRequest))]
[JsonSerializable(typeof(ManagementRuleCreated))]
[JsonSerializable(typeof(ManagementRevision))]
[JsonSerializable(typeof(ManagementIpList))]
internal sealed partial class PortMapJsonContext : JsonSerializerContext;
