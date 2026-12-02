using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Server.Kestrel.Transport.Sockets;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using PortMapService;

try
{
    if (args.Length != 0 && args[0] is "-install" or "-uninstall")
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("Windows service installation and removal are only available on Windows.");

        return await WindowsServiceCommands.RunAsync(args);
    }

    var options = PortMapOptions.Parse(args);
    var store = new SettingsStore(options.DataDirectory);
    using var dataLock = store.AcquireLock();
    try
    {
        return await RunAsync(options, store);
    }
    catch (Exception error)
    {
        HostDiagnostics.ReportFatal(error, store);
        return 1;
    }
}
catch (Exception error)
{
    HostDiagnostics.ReportFatal(error, lockedStore: null);
    return 1;
}

static async Task<int> RunAsync(PortMapOptions options, SettingsStore store)
{
    var (configuration, authentication, forwarding) = await ReadStartupFileAsync(
        () => AdminAuthentication.Load(store.AdminAuthPath, options.AdminPort));
    var adminEndpoint = configuration.AdminEndpoint;

    var settings = await ReadStartupFileAsync(store.Load);
    var desiredLookupEndpoint = configuration.GetEffectiveApi(settings);
    AdminIssue? lookupStartupIssue = null;
    Exception? invalidSavedLookup = null;
    if (!configuration.ApiDisabled && configuration.ApiEndpoint is null && settings.MigratedApiPort is not null)
    {
        if (desiredLookupEndpoint is null)
        {
            lookupStartupIssue = new AdminIssue("errorLookupMigrationInvalid");
            invalidSavedLookup = new InvalidDataException("The saved API endpoint address in settings.json is invalid.");
        }
        else if (desiredLookupEndpoint.Port == adminEndpoint.Port)
        {
            lookupStartupIssue = new AdminIssue("errorLookupPortConflict", adminEndpoint.Port.ToString(CultureInfo.InvariantCulture));
            invalidSavedLookup = new InvalidDataException("The saved API endpoint in settings.json shares the administration port.");
        }
    }

    using var boundLookupSocket = PortMapOptions.TryBindLookupListener(
        lookupStartupIssue is null ? desiredLookupEndpoint : null, out var lookupStartupError);
    if (lookupStartupError is not null)
        lookupStartupIssue = new AdminIssue("errorLookupStartup", desiredLookupEndpoint!.ToString());

    var lookup = new LookupListenerStatus(lookupStartupIssue);
    var lookupEndpoint = boundLookupSocket is null ? null : desiredLookupEndpoint;
    using var endpointRegistry = lookupEndpoint is null ? null : new ClientEndpointRegistry();
    var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions
    {
        Args = [],
        ContentRootPath = AppContext.BaseDirectory
    });
    builder.Services.AddWindowsService(service => service.ServiceName = "PortMapService");
    builder.Services.AddSingleton(services => new RelayManager(services.GetRequiredService<ILogger<RelayManager>>(),
        endpointRegistry, configuration.MaxTotalConnections));
    builder.Services.Configure<HostOptions>(host => host.ShutdownTimeout = TimeSpan.FromSeconds(5));
    builder.Services.PostConfigure<ForwardedHeadersOptions>(headers => headers.ForwardedHeaders = ForwardedHeaders.None);
    builder.WebHost.PreferHostingUrls(false);
    if (boundLookupSocket is not null)
    {
        builder.WebHost.UseSockets(sockets => sockets.CreateBoundListenSocket = endpoint =>
            endpoint.Equals(lookupEndpoint) ? boundLookupSocket : SocketTransportOptions.CreateDefaultBoundListenSocket(endpoint));
        builder.Services.RemoveAll<IConnectionListenerFactory>();
        builder.Services.AddSingleton<SocketTransportFactory>();
        builder.Services.AddSingleton<IConnectionListenerFactory>(services => new LookupListenerTransport(
            services.GetRequiredService<SocketTransportFactory>(), lookupEndpoint!, boundLookupSocket, lookup,
            services.GetRequiredService<ILogger<LookupListenerTransport>>()));
    }
    builder.WebHost.ConfigureKestrel(kestrel =>
    {
        kestrel.Configure(new ConfigurationBuilder().Build(), reloadOnChange: false);
        kestrel.Listen(adminEndpoint);
        if (lookupEndpoint is not null)
            kestrel.Listen(lookupEndpoint);
        kestrel.AddServerHeader = false;
        kestrel.Limits.MaxRequestBodySize = 1024 * 1024;
        kestrel.Limits.MaxConcurrentConnections = configuration.MaxHttpConnections;
    });

    await using var app = builder.Build();
    if ((lookupStartupError ?? invalidSavedLookup) is { } startupError)
        HostDiagnostics.LogLookupStartupFailure(app.Logger,
            desiredLookupEndpoint?.ToString() ?? "settings.json:migratedApiPort", startupError);
    HostDiagnostics.UseRequestBoundary(app, adminEndpoint.Port, lookup);
    app.UseRouting();
    var relay = app.Services.GetRequiredService<RelayManager>();
    if (lookupEndpoint is not null)
    {
        var handler = new ClientEndpointLookup(endpointRegistry!);
        app.MapWhen(context => lookup.Current.ActiveEndpoint is { } endpoint && context.Connection.LocalPort == endpoint.Port
            && context.Request.Path == ClientEndpointLookup.Path,
            branch => branch.Run(handler.Handle));
    }

    var serviceSettings = new ServiceAdminSettings(store, authentication, adminEndpoint, lookup, configuration);
    var api = new AdminApi(relay, store, authentication, forwarding, adminEndpoint.Port, serviceSettings);
    api.Map(app);

    try
    {
        relay.Load(settings, store.RuleReadIssues, serviceSettings.GetReservedPorts(settings));
        using var stopping = app.Lifetime.ApplicationStopping.Register(() => _ = relay.StopAsync());
        await app.StartAsync();
        await app.WaitForShutdownAsync();
    }
    catch (OperationCanceledException) when (app.Lifetime.ApplicationStopping.IsCancellationRequested)
    {
    }
    finally
    {
        await relay.StopAsync();
    }
    return 0;
}

static async Task<T> ReadStartupFileAsync<T>(Func<T> read)
{
    const int sharingViolation = 32;
    const int lockViolation = 33;
    for (var retry = 0; ; retry++)
    {
        try { return read(); }
        catch (IOException error) when (OperatingSystem.IsWindows() && retry < 6
            && (error.HResult & 0xffff) is sharingViolation or lockViolation)
        {
            await Task.Delay(250).ConfigureAwait(false);
        }
    }
}

internal sealed record PortMapOptions(string DataDirectory, int AdminPort)
{
    public static PortMapOptions Parse(string[] args)
    {
        var dataDirectory = Path.Combine(AppContext.BaseDirectory, "data");
        var adminPort = 9080;
        for (var index = 0; index < args.Length; index += 2)
        {
            var option = args[index];
            if (index + 1 == args.Length || string.IsNullOrWhiteSpace(args[index + 1]))
                throw new ArgumentException($"{option} requires a value.");

            var value = args[index + 1];
            switch (option)
            {
                case "--data-dir":
                    dataDirectory = value;
                    break;
                case "--admin-port":
                    if (!int.TryParse(value, out adminPort) || adminPort is < 1 or > 65535)
                        throw new ArgumentException("The admin port must be between 1 and 65535.");
                    break;
                default:
                    throw new ArgumentException($"Unknown option '{option}'.");
            }
        }

        return new PortMapOptions(Path.GetFullPath(dataDirectory), adminPort);
    }

    public static void CheckReservedPorts(MappingSettings settings, int adminPort, int? lookupPort)
    {
        CheckServicePorts(adminPort, lookupPort);

        foreach (var rule in settings.Mappings ?? [])
        {
            if (rule is not { Enabled: true })
                continue;
            if (rule.ListenPort == adminPort)
                throw new AdminValidationException($"TCP port {adminPort} is reserved for the admin interface.",
                    new("errorReservedPort", adminPort.ToString(CultureInfo.InvariantCulture)));
            if (rule.ListenPort == lookupPort)
                throw new AdminValidationException($"TCP port {lookupPort} is reserved for the client endpoint lookup.",
                    new("errorReservedPort", rule.ListenPort.ToString(CultureInfo.InvariantCulture)));
        }
    }

    public static void CheckServicePorts(int adminPort, int? lookupPort)
    {
        if (lookupPort == adminPort)
            throw new AdminValidationException("The client endpoint lookup must use a different port from the admin interface.",
                new("errorServicePort"));
    }

    public static IPEndPoint? ReadMigratedApiPort(string? value)
    {
        return LookupEndpointValue.TryParse(value, out var endpoint) ? endpoint : null;
    }

    public static void ProbeListener(IPEndPoint endpoint)
    {
        using var socket = BindListener(endpoint, exclusive: false);
    }

    public static Socket? TryBindLookupListener(IPEndPoint? endpoint, out Exception? error)
    {
        error = null;
        if (endpoint is null)
            return null;

        try { return BindListener(endpoint, exclusive: true); }
        catch (Exception bindError) when (bindError is SocketException or NotSupportedException)
        {
            error = bindError;
            return null;
        }
    }

    private static Socket BindListener(IPEndPoint endpoint, bool exclusive)
    {
        var socket = new Socket(endpoint.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
        try
        {
            if (exclusive && OperatingSystem.IsWindows())
                socket.ExclusiveAddressUse = true;
            if (endpoint.Address.Equals(IPAddress.IPv6Any))
                socket.DualMode = true;
            socket.Bind(endpoint);
            return socket;
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}
