using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.ServiceProcess;
using TimeoutException = System.TimeoutException;

namespace PortMapService;

[SupportedOSPlatform("windows")]
internal static class WindowsServiceCommands
{
    private const string ServiceName = "PortMapService";
    private const string DisplayName = "PortMap TCP Mapping Service";
    private const int ServiceDoesNotExist = 1060;
    private const int ServiceNotActive = 1062;
    private const int ServiceMarkedForDelete = 1072;
    private const int ServiceAlreadyExists = 1073;
    private static readonly TimeSpan OperationTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(250);

    public static async Task<int> RunAsync(string[] args)
    {
        using var identity = WindowsIdentity.GetCurrent();
        if (!new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))
            throw new InvalidOperationException("Open an elevated Administrator terminal to install or uninstall PortMapService.");

        if (args[0] == "-uninstall")
        {
            if (args.Length != 1)
                throw new ArgumentException("-uninstall takes no options.");

            await UninstallAsync();
        }
        else
        {
            var (options, noStart) = ReadInstallOptions(args);
            await InstallAsync(options, noStart);
        }

        return 0;
    }

    private static (PortMapOptions Options, bool NoStart) ReadInstallOptions(string[] args)
    {
        var options = new List<string>();
        var noStart = false;
        for (var index = 1; index < args.Length; index++)
        {
            if (args[index] == "--no-start")
            {
                if (noStart)
                    throw new ArgumentException("Specify --no-start once.");
                noStart = true;
                continue;
            }

            options.Add(args[index]);
            if (index + 1 < args.Length && args[index + 1] is not ("--no-start" or "--data-dir" or "--admin-port"))
                options.Add(args[++index]);
            else
                throw new ArgumentException($"{args[index]} requires a value.");
        }

        return (PortMapOptions.Parse(options.ToArray()), noStart);
    }

    private static async Task InstallAsync(PortMapOptions options, bool noStart)
    {
        using var service = new ServiceController(ServiceName);
        try
        {
            if (ReadStatus(service) is not null)
                throw AlreadyRegistered();
        }
        catch (InvalidOperationException error) when (error.InnerException is Win32Exception { NativeErrorCode: ServiceMarkedForDelete })
        {
            throw AlreadyRegistered();
        }

        var executable = GetExecutable();
        var dataPath = CheckDataPath(options.DataDirectory, executable);
        var authPath = Path.Combine(dataPath, "admin-auth.json");
        CheckRegularAuthFile(authPath);
        var imagePath = $"\"{executable}\" --data-dir \"{dataPath}\" --admin-port {options.AdminPort.ToString(CultureInfo.InvariantCulture)}";

        var createResult = await RunScAsync("create", "binPath=", imagePath, "start=", "demand", "obj=", @"NT AUTHORITY\LocalService",
            "DisplayName=", DisplayName);
        if (createResult is ServiceAlreadyExists or ServiceMarkedForDelete)
            throw AlreadyRegistered();
        CheckScResult("create", createResult);

        DirectoryInfo? data = null;
        FileInfo? auth = null;
        byte[]? previousDataAcl = null;
        byte[]? previousAuthAcl = null;
        var appliedDataAcl = false;
        var appliedAuthAcl = false;
        SafeHandle? registration = null;
        try
        {
            registration = service.ServiceHandle;
            await ConfigureScAsync("sidtype", "unrestricted");
            await ConfigureScAsync("failure", "reset=", "86400", "actions=", "restart/5000/restart/30000/none/0");
            await ConfigureScAsync("failureflag", "0");

            CheckDataPath(dataPath, executable);
            data = Directory.CreateDirectory(dataPath);
            CheckDataPath(dataPath, executable);
            auth = CheckRegularAuthFile(authPath) ? new FileInfo(authPath) : null;
            previousDataAcl = data.GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
            previousAuthAcl = auth?.GetAccessControl(AccessControlSections.Access | AccessControlSections.Owner)
                .GetSecurityDescriptorBinaryForm();

            var administrators = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
            var system = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
            var serviceSid = (SecurityIdentifier)new NTAccount(@"NT SERVICE", ServiceName).Translate(typeof(SecurityIdentifier));
            var directoryAcl = new DirectorySecurity();
            SetDedicatedAccess(directoryAcl, administrators, system, serviceSid,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit);
            appliedDataAcl = true;
            data.SetAccessControl(directoryAcl);

            if (auth is not null)
            {
                var authAcl = new FileSecurity();
                SetDedicatedAccess(authAcl, administrators, system, serviceSid, InheritanceFlags.None);
                authAcl.SetOwner(administrators);
                appliedAuthAcl = true;
                auth.SetAccessControl(authAcl);
            }

            await ConfigureScAsync("config", "start=", "auto");
        }
        catch (Exception setupError)
        {
            if (appliedDataAcl)
                TryRestoreAcl(data!, previousDataAcl!, executable);
            if (appliedAuthAcl)
                TryRestoreAcl(auth!, previousAuthAcl!, executable);
            if (registration is { IsInvalid: false, IsClosed: false })
            {
                try { await DeleteRegistrationAsync(); }
                catch (Exception error) { ReportRollbackFailure("remove the incomplete service registration", error); }
            }
            else
            {
                ReportRollbackFailure("confirm ownership of the incomplete service registration", setupError);
            }
            throw;
        }
        finally
        {
            registration?.Dispose();
        }

        (string Login, string Secondary)? credentials;
        try
        {
            credentials = InitializeDataFiles(dataPath, authPath, executable);
        }
        catch (Exception error)
        {
            throw new InvalidOperationException($"{ServiceName} is registered, but its data could not be initialized in '{dataPath}'. Check the data directory before starting the service. {error.Message}", error);
        }

        if (credentials is { } generated)
            Console.WriteLine($"Login password: {generated.Login}{Environment.NewLine}Secondary password: {generated.Secondary}");

        if (noStart)
        {
            Console.WriteLine($"Registered {ServiceName} without starting it. Data directory: '{dataPath}'.");
            return;
        }

        try
        {
            CheckRegularAuthFile(authPath);
            _ = AdminAuthentication.Load(authPath, options.AdminPort);
            service.Start();
            await WaitUntilRunningAsync(service);
        }
        catch (Exception error)
        {
            throw new InvalidOperationException($"{ServiceName} is registered, but could not start. Check '{authPath}' and the service diagnostics, then run 'Start-Service {ServiceName}'. {error.Message}", error);
        }

        Console.WriteLine($"Registered and started {ServiceName}. Data directory: '{dataPath}'.");
    }

    private static (string Login, string Secondary)? InitializeDataFiles(string dataPath, string authPath, string executable)
    {
        CheckDataPath(dataPath, executable);
        var store = new SettingsStore(dataPath);
        store.InitializeSettingsIfMissing();
        if (CheckRegularAuthFile(authPath))
            return null;

        var login = GeneratePassword();
        var secondary = GeneratePassword();
        while (secondary == login)
            secondary = GeneratePassword();

        var config = new AdminCredentialConfig { LoginPassword = login, SecondaryPassword = secondary };
        return store.TryInitializeAdminConfig(config) ? (login, secondary) : null;
    }

    private static string GeneratePassword()
    {
        Span<byte> random = stackalloc byte[6];
        RandomNumberGenerator.Fill(random);
        var password = Convert.ToBase64String(random).Replace('+', '-').Replace('/', '_');
        CryptographicOperations.ZeroMemory(random);
        return password;
    }

    private static async Task UninstallAsync()
    {
        using var service = new ServiceController(ServiceName);
        try
        {
            var status = ReadStatus(service);
            if (status is null)
            {
                Console.WriteLine($"{ServiceName} is already unregistered.");
                return;
            }

            var started = Stopwatch.GetTimestamp();
            while (status is ServiceControllerStatus.StartPending or ServiceControllerStatus.ContinuePending or ServiceControllerStatus.PausePending)
            {
                await WaitNextStatusAsync(started, "stop");
                status = ReadStatus(service);
            }

            if (status is not (null or ServiceControllerStatus.Stopped or ServiceControllerStatus.StopPending))
            {
                try { service.Stop(stopDependentServices: false); }
                catch (InvalidOperationException error) when (error.InnerException is Win32Exception { NativeErrorCode: ServiceNotActive or ServiceDoesNotExist }) { }
            }
            while (ReadStatus(service) is not (null or ServiceControllerStatus.Stopped))
                await WaitNextStatusAsync(started, "stop");
        }
        catch (InvalidOperationException error) when (error.InnerException is Win32Exception { NativeErrorCode: ServiceMarkedForDelete })
        {
            Console.WriteLine($"{ServiceName} is pending removal. Windows will finish removing it when all open service handles close. Data files were preserved.");
            return;
        }

        service.Close();
        if (await DeleteRegistrationAsync() == ServiceDoesNotExist)
            Console.WriteLine($"{ServiceName} is already unregistered. Data files were preserved.");
        else
            Console.WriteLine($"Windows accepted removal of {ServiceName}. Open service handles can delay removal. Data files were preserved.");
    }

    private static async Task WaitUntilRunningAsync(ServiceController service)
    {
        var started = Stopwatch.GetTimestamp();
        while (true)
        {
            var status = ReadStatus(service);
            if (status == ServiceControllerStatus.Running)
                return;
            if (status is null or ServiceControllerStatus.Stopped)
                throw new InvalidOperationException($"{ServiceName} stopped during startup.");

            await WaitNextStatusAsync(started, "start");
        }
    }

    private static async Task WaitNextStatusAsync(long started, string operation)
    {
        var remaining = OperationTimeout - Stopwatch.GetElapsedTime(started);
        if (remaining <= TimeSpan.Zero)
            throw new TimeoutException($"Timed out waiting for {ServiceName} to {operation}.");

        await Task.Delay(remaining < PollInterval ? remaining : PollInterval);
    }

    private static ServiceControllerStatus? ReadStatus(ServiceController service)
    {
        service.Refresh();
        try { return service.Status; }
        catch (InvalidOperationException error) when (error.InnerException is Win32Exception { NativeErrorCode: ServiceDoesNotExist })
        {
            return null;
        }
    }

    private static InvalidOperationException AlreadyRegistered() =>
        new($"Service '{ServiceName}' is already registered or pending removal. Its registration and data were left intact.");

    private static string GetExecutable()
    {
        if (Environment.ProcessPath is not { } path || !Path.GetExtension(path).Equals(".exe", StringComparison.OrdinalIgnoreCase)
            || !string.Equals(Path.TrimEndingDirectorySeparator(Path.GetDirectoryName(path)!),
                Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Run -install directly from the published PortMapService executable.");

        return Path.GetFullPath(path);
    }

    private static string CheckDataPath(string path, string executable)
    {
        var normalized = Path.GetFullPath(path);
        var dataPath = Path.TrimEndingDirectorySeparator(normalized);
        if (Path.GetPathRoot(normalized) == normalized || dataPath.StartsWith(@"\\?\", StringComparison.Ordinal)
            || dataPath.StartsWith(@"\\.\", StringComparison.Ordinal) || dataPath.Contains('"')
            || executable.StartsWith(dataPath + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Choose a dedicated data directory that does not contain the service executable.");

        for (var directory = new DirectoryInfo(dataPath); directory is not null; directory = directory.Parent)
        {
            if (ReadAttributes(directory.FullName) is { } attributes
                && ((attributes & FileAttributes.Directory) == 0 || (attributes & FileAttributes.ReparsePoint) != 0))
                throw new InvalidOperationException($"The service data path must use regular directories: '{directory.FullName}'.");
        }

        return dataPath;
    }

    private static bool CheckRegularAuthFile(string path)
    {
        if (ReadAttributes(path) is not { } attributes)
            return false;
        if ((attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
            throw new InvalidOperationException($"The service authentication file must be a regular file: '{path}'.");
        return true;
    }

    private static FileAttributes? ReadAttributes(string path)
    {
        try { return File.GetAttributes(path); }
        catch (IOException error) when (error is FileNotFoundException or DirectoryNotFoundException) { return null; }
    }

    private static void SetDedicatedAccess(FileSystemSecurity acl, SecurityIdentifier administrators,
        SecurityIdentifier system, SecurityIdentifier service, InheritanceFlags inheritance)
    {
        acl.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        acl.AddAccessRule(new FileSystemAccessRule(administrators, FileSystemRights.FullControl, inheritance, PropagationFlags.None, AccessControlType.Allow));
        acl.AddAccessRule(new FileSystemAccessRule(system, FileSystemRights.FullControl, inheritance, PropagationFlags.None, AccessControlType.Allow));
        acl.AddAccessRule(new FileSystemAccessRule(service, FileSystemRights.Modify, inheritance, PropagationFlags.None, AccessControlType.Allow));
    }

    private static void TryRestoreAcl(FileSystemInfo target, byte[] descriptor, string executable)
    {
        try
        {
            if (target is DirectoryInfo directory)
            {
                CheckDataPath(directory.FullName, executable);
                var acl = new DirectorySecurity();
                acl.SetSecurityDescriptorBinaryForm(descriptor, AccessControlSections.Access);
                directory.SetAccessControl(acl);
            }
            else if (target is FileInfo file)
            {
                CheckDataPath(file.DirectoryName!, executable);
                if (!CheckRegularAuthFile(file.FullName))
                    return;
                var acl = new FileSecurity();
                acl.SetSecurityDescriptorBinaryForm(descriptor, AccessControlSections.Access | AccessControlSections.Owner);
                file.SetAccessControl(acl);
            }
        }
        catch (Exception error) { ReportRollbackFailure($"restore permissions on '{target.FullName}'", error); }
    }

    private static void ReportRollbackFailure(string operation, Exception error)
    {
        try { Console.Error.WriteLine($"Could not {operation}: {error.Message}"); }
        catch (IOException) { }
    }

    private static async Task ConfigureScAsync(string operation, params string[] arguments) =>
        CheckScResult(operation, await RunScAsync(operation, arguments));

    private static async Task<int> DeleteRegistrationAsync()
    {
        var result = await RunScAsync("delete");
        if (result is not (ServiceDoesNotExist or ServiceMarkedForDelete))
            CheckScResult("delete", result);
        return result;
    }

    private static void CheckScResult(string operation, int result)
    {
        if (result != 0)
            throw new InvalidOperationException($"Could not {operation} the {ServiceName} service (Windows error {result}).");
    }

    private static async Task<int> RunScAsync(string operation, params string[] arguments)
    {
        var startInfo = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "sc.exe"))
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        startInfo.ArgumentList.Add(operation);
        startInfo.ArgumentList.Add(ServiceName);
        foreach (var argument in arguments)
            startInfo.ArgumentList.Add(argument);

        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("Could not start Windows Service Control (sc.exe).");
        using var timeout = new CancellationTokenSource(OperationTimeout);
        try
        {
            await Task.WhenAll(process.WaitForExitAsync(timeout.Token),
                process.StandardOutput.BaseStream.CopyToAsync(Stream.Null, timeout.Token),
                process.StandardError.BaseStream.CopyToAsync(Stream.Null, timeout.Token));
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested)
        {
            try { process.Kill(); }
            catch (InvalidOperationException) { }
            throw new TimeoutException($"Windows Service Control timed out while running '{operation}' for {ServiceName}.");
        }
        return process.ExitCode;
    }
}
