using System.Text.Json.Serialization;

namespace PortMapService;

internal sealed record MappingSettings
{
    [JsonRequired]
    public long Revision { get; init; }
    public int IdleTimeoutSeconds { get; init; } = 1200;
    public string[] GlobalAllow { get; init; } = [];
    public string[] GlobalDeny { get; init; } = [];
    public MappingRule[] Mappings { get; init; } = [];
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? MigratedApiPort { get; init; }
}

internal sealed record MappingRule
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public bool Enabled { get; init; } = true;
    public string ListenAddress { get; init; } = "127.0.0.1";
    public int ListenPort { get; init; }
    public string TargetHost { get; init; } = "";
    public int TargetPort { get; init; }
    public string[] Allow { get; init; } = [];
    public string[] Deny { get; init; } = [];
    public int AutoBanLimit { get; init; }
    public double AutoBanMinutes { get; init; } = 30;
    public int MaxConnections { get; init; } = 256;
    public bool LegacyXor { get; init; }

    public bool HasSameValues(MappingRule other) =>
        (this with { Allow = other.Allow, Deny = other.Deny }) == other
        && SameEntries(Allow, other.Allow) && SameEntries(Deny, other.Deny);

    private static bool SameEntries(string[]? first, string[]? second) =>
        ReferenceEquals(first, second) || (first is not null && second is not null && first.SequenceEqual(second));
}

internal sealed record MappingStatus(
    string Id, string State, int ActiveConnections, long AcceptedConnections, long RejectedConnections, string? Error,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] AdminIssue? Issue = null);

internal sealed record AdminState(MappingSettings Settings, MappingStatus[] Statuses);
