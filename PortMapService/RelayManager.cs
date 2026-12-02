using System.Globalization;
using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Logging;
using Shineway.Net;

namespace PortMapService;

internal sealed class RelayManager(ILogger<RelayManager> logger, ClientEndpointRegistry? endpointRegistry = null,
    int maxTotalConnections = 2048) : IDisposable, IAsyncDisposable
{
    private static readonly TimeSpan ShutdownTimeout = TimeSpan.FromSeconds(5);
    private readonly object _gate = new();
    private readonly object _writes = new();
    private readonly object _shutdownGate = new();
    private readonly BufferManager _buffers = new(32 * 1024);
    private readonly RelayConnectionBudget _connectionBudget = new(maxTotalConnections);
    private readonly PendingSocketOperations _socketOperations = new();
    private readonly ProcessResourceSampler _processResources = new();
    private readonly HashSet<RelayListener> _staging = [];
    private readonly HashSet<Task> _retiring = [];
    private readonly TaskCompletionSource _shutdownCompletion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private MappingSettings _settings = new();
    private Dictionary<IPEndPoint, RelayListener> _listeners = [];
    private Dictionary<string, RelayListener> _listenersById = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, MappingStatus> _startupFailures = new(StringComparer.OrdinalIgnoreCase);
    private volatile bool _stopping;
    private Task? _shutdown;

    public Task ShutdownCompletion => _shutdownCompletion.Task;
    internal PendingSocketOperations SocketOperations => _socketOperations;

    public AdminState GetState()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_stopping, this);
            var statuses = _settings.Mappings.Select(rule =>
            {
                if (_listenersById.TryGetValue(rule.Id, out var listener))
                    return listener.GetStatus();
                if (_startupFailures.TryGetValue(rule.Id, out var failure))
                    return failure;
                return new MappingStatus(rule.Id, "disabled", 0, 0, 0, null);
            }).ToArray();
            return new(CopySettings(_settings), statuses);
        }
    }

    public TrafficSnapshot GetTraffic()
    {
        long revision;
        long sampledAt;
        RuleTraffic[] traffic;
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_stopping, this);
            revision = _settings.Revision;
            sampledAt = Environment.TickCount64;
            var mappings = _settings.Mappings;
            traffic = new RuleTraffic[mappings.Length];
            for (var i = 0; i < mappings.Length; i++)
            {
                var rule = mappings[i];
                traffic[i] = _listenersById.TryGetValue(rule.Id, out var listener)
                    ? listener.GetTraffic()
                    : new(rule.Id, 0, 0, 0, 0);
            }
        }
        var (cpuPercent, workingSetBytes, threadCount) = _processResources.Sample();
        return new(revision, sampledAt, traffic, new(cpuPercent, workingSetBytes, _socketOperations.Count, threadCount));
    }

    public RuleConnections? GetConnections(string ruleId)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_stopping, this);
            if (_listenersById.TryGetValue(ruleId, out var listener))
                return listener.GetConnections();

            var rule = _settings.Mappings.FirstOrDefault(rule => string.Equals(rule.Id, ruleId, StringComparison.OrdinalIgnoreCase));
            return rule is null ? null : new(rule.Id, []);
        }
    }

    public MappingSettings GetListeningSettings()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_stopping, this);
            var listening = _settings.Mappings.Where(rule => _listenersById.ContainsKey(rule.Id)).ToArray();
            return CopySettings(_settings with { Mappings = listening });
        }
    }

    public (long Revision, int Total, MappingRule[] Rules) GetProbeTargets(long expectedRevision, int offset, int limit)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_stopping, this);
            var mappings = _settings.Mappings;
            var rules = expectedRevision == _settings.Revision && offset >= 0 && offset < mappings.Length
                ? mappings.AsSpan(offset, Math.Min(limit, mappings.Length - offset)).ToArray()
                : [];
            return (_settings.Revision, mappings.Length, rules);
        }
    }

    public bool IsCurrentRevision(long expectedRevision)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_stopping, this);
            return expectedRevision == _settings.Revision;
        }
    }

    public void Load(MappingSettings settings, IReadOnlyDictionary<string, AdminIssue> readIssues,
        IReadOnlySet<int> reservedPorts)
    {
        lock (_writes)
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_stopping, this);
            if (_listeners.Count != 0 || _settings.Mappings.Length != 0)
                throw new InvalidOperationException("Relay settings are already loaded.");

            var policy = CompileGlobalPolicy(settings);
            var snapshot = CopySettings(settings);
            var next = new Dictionary<IPEndPoint, RelayListener>();
            var nextById = new Dictionary<string, RelayListener>(StringComparer.OrdinalIgnoreCase);
            var failures = new Dictionary<string, MappingStatus>(StringComparer.OrdinalIgnoreCase);
            var claims = new EndpointClaims();
            try
            {
                for (var index = 0; index < snapshot.Mappings.Length; index++)
                {
                    ObjectDisposedException.ThrowIf(_stopping, this);
                    var rule = snapshot.Mappings[index];
                    if (readIssues.TryGetValue(rule.Id, out var readIssue))
                    {
                        RecordStartupFailure(failures, rule.Id, "The mapping rule could not be read.", readIssue, null);
                        continue;
                    }

                    RelayConfiguration? configuration = null;
                    RelayListener listener;
                    try
                    {
                        configuration = CompileRule(rule, RulePath(index), policy);
                        if (configuration is null)
                            continue;
                        CheckReservedPort(configuration, reservedPorts);
                        claims.Check(configuration);
                        listener = new RelayListener(configuration, _buffers, _connectionBudget, _socketOperations, logger, endpointRegistry);
                    }
                    catch (Exception error) when (error is ArgumentException or NotSupportedException or SocketException
                        or AdminListenException)
                    {
                        var issue = (error as IAdminIssueException)?.Issue ?? (configuration is not null
                            ? new AdminIssue("errorListenAt", configuration.Endpoint.ToString())
                            : new AdminIssue("errorSettingsInvalid"));
                        RecordStartupFailure(failures, rule.Id, error.Message, issue, error);
                        continue;
                    }
                    next.Add(configuration.Endpoint, listener);
                    nextById.Add(rule.Id, listener);
                    claims.Add(configuration.Endpoint);
                }
                ObjectDisposedException.ThrowIf(_stopping, this);
            }
            catch
            {
                foreach (var listener in next.Values)
                    TrackRetirement(StopListener(listener));
                throw;
            }

            foreach (var listener in next.Values)
                listener.Start();
            _listeners = next;
            _listenersById = nextById;
            _startupFailures = failures;
            _settings = snapshot;
        }
    }

    public void Apply(MappingSettings settings, IReadOnlySet<int> reservedPorts, Action persist)
    {
        ArgumentNullException.ThrowIfNull(persist);
        lock (_writes)
        {
            ObjectDisposedException.ThrowIf(_stopping, this);
            var policy = CompileGlobalPolicy(settings);
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var claims = new EndpointClaims();
            var previousRules = _settings.Mappings.ToDictionary(rule => rule.Id, StringComparer.OrdinalIgnoreCase);
            var configurations = new List<RelayConfiguration>();
            var failures = new Dictionary<string, MappingStatus>(StringComparer.OrdinalIgnoreCase);
            for (var index = 0; index < settings.Mappings.Length; index++)
            {
                var path = RulePath(index);
                var rule = ValidateIdentity(settings.Mappings[index], path, ids);
                if (_startupFailures.TryGetValue(rule.Id, out var failure) && SameAsPrevious(rule, previousRules))
                {
                    failures.Add(rule.Id, failure);
                    continue;
                }
                if (CompileRule(rule, path, policy) is { } configuration)
                {
                    CheckReservedPort(configuration, reservedPorts);
                    claims.Check(configuration);
                    claims.Add(configuration.Endpoint);
                    configurations.Add(configuration);
                }
            }
            var snapshot = CopySettings(settings);
            var next = new Dictionary<IPEndPoint, RelayListener>();
            var nextById = new Dictionary<string, RelayListener>(StringComparer.OrdinalIgnoreCase);
            var staged = new List<RelayListener>();
            try
            {
                foreach (var configuration in configurations)
                {
                    var endpoint = configuration.Endpoint;
                    if (!_listeners.TryGetValue(endpoint, out var listener)
                        || (listener.HasFailed && !SameAsPrevious(configuration.Rule, previousRules)))
                    {
                        lock (_gate)
                        {
                            ObjectDisposedException.ThrowIf(_stopping, this);
                            listener = new(configuration, _buffers, _connectionBudget, _socketOperations, logger, endpointRegistry);
                            staged.Add(listener);
                            _staging.Add(listener);
                        }
                    }
                    next.Add(endpoint, listener);
                    nextById.Add(configuration.Rule.Id, listener);
                }
                ObjectDisposedException.ThrowIf(_stopping, this);
                persist();
            }
            catch
            {
                lock (_gate)
                {
                    foreach (var listener in staged)
                    {
                        if (_staging.Remove(listener))
                            TrackRetirement(StopListener(listener));
                    }
                }
                throw;
            }

            lock (_gate)
            {
                // A durable write may finish after stop began. Shutdown owns the staged sockets.
                if (_stopping)
                    return;

                foreach (var (endpoint, listener) in _listeners)
                {
                    if (!next.TryGetValue(endpoint, out var retained) || listener != retained)
                        TrackRetirement(StopListener(listener));
                }
                foreach (var configuration in configurations)
                    TrackRetirement(next[configuration.Endpoint].Update(configuration));
                foreach (var listener in staged)
                {
                    listener.Start();
                    _staging.Remove(listener);
                }

                _listeners = next;
                _listenersById = nextById;
                _startupFailures = failures;
                _settings = snapshot;
            }
        }
    }

    public Task StopAsync()
    {
        lock (_shutdownGate)
        {
            if (_shutdown is not null)
                return _shutdown;

            _stopping = true;
            _ = Task.Run(ShutdownAsync);
            _shutdown = WaitForShutdownAsync();
            return _shutdown;
        }
    }

    public void Dispose() => StopAsync().GetAwaiter().GetResult();

    public ValueTask DisposeAsync() => new(StopAsync());

    private async Task ShutdownAsync()
    {
        try
        {
            RelayListener[] listeners;
            Task[] retiring;
            lock (_gate)
            {
                listeners = [.. _listeners.Values, .. _staging];
                _staging.Clear();
                retiring = [.. _retiring];
            }
            var stops = listeners.Select(listener => Task.Run(() => StopListener(listener)));
            await Task.WhenAll(retiring.Concat(stops)).ConfigureAwait(false);
        }
        catch (Exception error)
        {
            RelayDiagnostics.Log(logger, LogLevel.Error, error, "A relay failed during shutdown");
        }
        finally
        {
            _buffers.Dispose();
            _shutdownCompletion.TrySetResult();
        }
    }

    private async Task WaitForShutdownAsync()
    {
        try
        {
            await ShutdownCompletion.WaitAsync(ShutdownTimeout).ConfigureAwait(false);
        }
        catch (TimeoutException error)
        {
            _ = Task.Run(() => RelayDiagnostics.Log(logger, LogLevel.Warning, error,
                "Relay shutdown exceeded {Seconds} seconds; remaining sessions are still being retired",
                ShutdownTimeout.TotalSeconds));
        }
    }

    private Task StopListener(RelayListener listener)
    {
        try
        {
            return listener.StopAsync();
        }
        catch (Exception error)
        {
            RelayDiagnostics.Log(logger, LogLevel.Error, error, "Could not stop a retired relay listener");
            return Task.CompletedTask;
        }
    }

    private void TrackRetirement(Task retirement)
    {
        if (!retirement.IsCompletedSuccessfully && _retiring.Add(retirement))
            _ = ObserveRetirementAsync(retirement);
    }

    private async Task ObserveRetirementAsync(Task retirement)
    {
        try
        {
            await retirement.ConfigureAwait(false);
        }
        catch (Exception error)
        {
            RelayDiagnostics.Log(logger, LogLevel.Error, error, "A retired relay failed during cleanup");
        }
        finally
        {
            lock (_gate)
                _retiring.Remove(retirement);
        }
    }

    private void RecordStartupFailure(Dictionary<string, MappingStatus> failures, string id, string description,
        AdminIssue issue, Exception? error)
    {
        failures.Add(id, new(id, "error", 0, 0, 0, description, issue));
        RelayDiagnostics.Log(logger, LogLevel.Warning, error,
            "Mapping {MappingId} was not started ({IssueCode})", id, issue.Code);
    }

    private static bool SameAsPrevious(MappingRule rule, Dictionary<string, MappingRule> previousRules) =>
        previousRules.TryGetValue(rule.Id, out var previous) && rule.HasSameValues(previous);

    private static GlobalPolicy CompileGlobalPolicy(MappingSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (settings.Revision < 0)
            throw new AdminValidationException("revision must be nonnegative.", new("errorNonnegative", "revision"));
        if (settings.IdleTimeoutSeconds is < 1 or > 86_400)
            throw new AdminValidationException("idleTimeoutSeconds must be between 1 and 86400.",
                new("errorRange", "idleTimeoutSeconds", "1", "86400"));
        if (settings.Mappings is null)
            throw new AdminValidationException("mappings must be an array.", new("errorArray", "mappings"));

        var idleTimeout = TimeSpan.FromSeconds(settings.IdleTimeoutSeconds);
        var globalAllow = IpRange.ParseAll(settings.GlobalAllow, "globalAllow");
        var globalDeny = IpRange.ParseAll(settings.GlobalDeny, "globalDeny");
        return new(globalAllow, globalDeny, idleTimeout);
    }

    private static string RulePath(int index) => FormattableString.Invariant($"mappings[{index}]");

    private static MappingRule ValidateIdentity(MappingRule? rule, string path, HashSet<string> ids)
    {
        if (rule is null || string.IsNullOrWhiteSpace(rule.Id))
            throw new AdminValidationException($"{path}.id is required.", new("errorRequired", $"{path}.id"));
        if (!ids.Add(rule.Id))
            throw new AdminValidationException($"Mapping '{rule.Id}' has a duplicate id.", new("errorDuplicateId", $"{path}.id"));
        return rule;
    }

    private static RelayConfiguration? CompileRule(MappingRule rule, string path, GlobalPolicy policy)
    {
        var field = $"Mapping '{rule.Id}'";
        if (rule.Name is null)
            throw new AdminValidationException($"{field} name must be a string.", new("errorString", $"{path}.name"));
        if (!IPAddress.TryParse(rule.ListenAddress?.Trim(), out var listenAddress))
            throw new AdminValidationException($"{field} listenAddress must be an IPv4 or IPv6 address.",
                new("errorIpAddress", $"{path}.listenAddress"));
        if (rule.ListenPort is < 1 or > 65535)
            throw new AdminValidationException($"{field} listenPort must be between 1 and 65535.",
                new("errorRange", $"{path}.listenPort", "1", "65535"));
        if (rule.TargetPort is < 1 or > 65535)
            throw new AdminValidationException($"{field} targetPort must be between 1 and 65535.",
                new("errorRange", $"{path}.targetPort", "1", "65535"));
        var host = rule.TargetHost?.Trim();
        if (IPAddress.TryParse(host, out var targetAddress))
            host = IpRange.Normalize(targetAddress).ToString();
        else if (Uri.CheckHostName(host) != UriHostNameType.Dns || string.IsNullOrEmpty(host))
            throw new AdminValidationException($"{field} targetHost must be an IP address or DNS name.",
                new("errorTargetHost", $"{path}.targetHost"));
        if (rule.MaxConnections is < 1 or > 4096)
            throw new AdminValidationException($"{field} maxConnections must be between 1 and 4096.",
                new("errorRange", $"{path}.maxConnections", "1", "4096"));
        if (rule.AutoBanLimit < 0)
            throw new AdminValidationException($"{field} autoBanLimit must be nonnegative.",
                new("errorNonnegative", $"{path}.autoBanLimit"));
        if (!double.IsFinite(rule.AutoBanMinutes) || rule.AutoBanMinutes is <= 0 or > 10_080)
            throw new AdminValidationException($"{field} autoBanMinutes must be greater than 0 and at most 10080.",
                new("errorPositiveRange", $"{path}.autoBanMinutes", "10080"));

        var allow = IpRange.ParseAll(rule.Allow, $"{path}.allow", $"{field} allow");
        var deny = IpRange.ParseAll(rule.Deny, $"{path}.deny", $"{field} deny");
        if (!rule.Enabled)
            return null;

        var endpoint = new IPEndPoint(IpRange.Normalize(listenAddress), rule.ListenPort);
        return new(rule, endpoint, host, new(policy.Allow, policy.Deny, allow, deny), policy.IdleTimeout);
    }

    private static void CheckReservedPort(RelayConfiguration configuration, IReadOnlySet<int> reservedPorts)
    {
        var port = configuration.Endpoint.Port;
        if (reservedPorts.Contains(port))
            throw new AdminValidationException($"TCP port {port} is reserved for a service listener.",
                new("errorReservedPort", port.ToString(CultureInfo.InvariantCulture)));
    }

    private static MappingSettings CopySettings(MappingSettings settings) => settings with
    {
        GlobalAllow = [.. settings.GlobalAllow],
        GlobalDeny = [.. settings.GlobalDeny],
        Mappings = settings.Mappings.Select(rule => rule with
        {
            Allow = rule.Allow is null ? null! : [.. rule.Allow],
            Deny = rule.Deny is null ? null! : [.. rule.Deny]
        }).ToArray()
    };

    private readonly record struct GlobalPolicy(IpRange[] Allow, IpRange[] Deny, TimeSpan IdleTimeout);

    private sealed class EndpointClaims
    {
        private readonly HashSet<IPEndPoint> _endpoints = [];
        private readonly Dictionary<(AddressFamily Family, int Port), bool> _includesWildcard = [];

        public void Check(RelayConfiguration configuration)
        {
            var endpoint = configuration.Endpoint;
            if (_includesWildcard.TryGetValue((endpoint.AddressFamily, endpoint.Port), out var hasWildcard)
                && (hasWildcard || IpRange.GetValue(endpoint.Address) == 0 || _endpoints.Contains(endpoint)))
            {
                throw new AdminValidationException($"Mapping '{configuration.Rule.Id}' has a duplicate listen endpoint {endpoint}.",
                    new("errorDuplicateEndpoint", endpoint.ToString()));
            }
        }

        public void Add(IPEndPoint endpoint)
        {
            _endpoints.Add(endpoint);
            _includesWildcard[(endpoint.AddressFamily, endpoint.Port)] = IpRange.GetValue(endpoint.Address) == 0;
        }
    }
}

internal sealed record RelayConfiguration(
    MappingRule Rule, IPEndPoint Endpoint, string TargetHost, IpAccess Access, TimeSpan IdleTimeout);

internal sealed class RelayConnectionBudget
{
    private readonly int _limit;
    private int _inUse;

    public RelayConnectionBudget(int limit)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);
        _limit = limit;
    }

    public bool TryAcquire()
    {
        var current = Volatile.Read(ref _inUse);
        while (current < _limit)
        {
            var prior = Interlocked.CompareExchange(ref _inUse, current + 1, current);
            if (prior == current)
                return true;
            current = prior;
        }
        return false;
    }

    public void Release() => Interlocked.Decrement(ref _inUse);
}
