# PortMapService

[简体中文](#简体中文) · [English](#english)

## 简体中文

PortMapService 是一个基于 .NET 10 的高性能 TCP 端口转发服务，使用异步套接字处理并发连接。每条规则将本机监听的 IP 地址和端口映射到指定的上游主机和 TCP 端口。例如，本机运行在 `127.0.0.1:8080` 的 Web 服务，可以通过 `127.0.0.1:18080` 转发访问。

内置多语种 Web 管理后台，可管理转发规则和 IP 白名单、黑名单，并查看活动连接和实时流量。服务提供用于管理规则和访问名单的 API，上游服务也可通过 `/api/clientendpoint` 查询来访客户端的实际 IP 地址和源端口。

### 开发初衷

一台物理宿主机常会运行多个虚拟机。虚拟机没有独立的公网 IP 时，可以由宿主机接收外部连接，再把流量转发到对应的虚拟机。实际部署中，操作系统自带的端口转发工具在规则管理、故障排查和长期运行稳定性方面难以满足需求。PortMapService 由此诞生，让管理员能在宿主机上集中管理多个虚拟机的服务入口，并查看每条转发规则的运行状态。

### 从源码启动

在 Windows 上安装 .NET 10 SDK。仓库已包含依赖项目 `Shineway.Net`。在 PowerShell 中运行以下命令。首次运行时，记事本会打开密码配置文件。填入两个不同的非空密码，保存并关闭记事本，命令就会继续启动服务。

```powershell
git clone https://github.com/fp0991/PortMapService.git
Set-Location PortMapService

$dataDir = Join-Path (Get-Location) 'PortMapService\data'
$authFile = Join-Path $dataDir 'admin-auth.json'
New-Item -ItemType Directory -Path $dataDir -Force | Out-Null
if (-not (Test-Path -LiteralPath $authFile)) {
    Copy-Item .\PortMapService\admin-auth.example.json $authFile
    Start-Process notepad.exe -ArgumentList ('"{0}"' -f $authFile) -Wait
}
dotnet run --project .\PortMapService\PortMapService.csproj --no-launch-profile -- --data-dir $dataDir
```

打开 `http://127.0.0.1:9080/`，用 `loginPassword` 登录。到「映射规则」选择「新建规则」，填入监听 IP、监听端口、目标主机和目标端口，启用规则，然后用 `secondaryPassword` 确认保存。以开头的 Web 服务为例，填入监听 `127.0.0.1:18080` 和目标 `127.0.0.1:8080`，再访问 `http://127.0.0.1:18080/` 验证转发。按 `Ctrl+C` 停止前台进程。

### 管理后台截图

![PortMapService 简体中文管理后台的映射规则页面](docs/images/admin-console-zh-cn.png)

截图中的远程桌面示例配置为监听 `0.0.0.0:3390`，转发到 `127.0.0.1:3389`。演示规则处于停用状态。

### 配置

`--data-dir` 指定数据目录。省略时使用程序所在目录下的 `data`。下面的文件路径相对于数据目录。

| 文件 | 用途 |
| --- | --- |
| `admin-auth.json`（[模板](PortMapService/admin-auth.example.json)） | `loginPassword` 用于登录，`secondaryPassword` 用于确认后台写入。`listenAddress` 和 `listenPort` 默认是 `127.0.0.1` 和 `9080`，只有省略 `listenPort` 时才使用 `--admin-port` 指定的端口。密码和监听设置在重启后生效。 |
| `settings.json`（[模板](PortMapService/settings.example.json)） | 保存 `mappings` 转发规则以及全局访问名单。新实例默认没有规则。在后台保存规则和名单会立即生效。手动编辑此文件时，先停止服务，编辑完成后再启动。 |
| `api-keys.json` | 服务在创建 API Key 后保存密钥摘要与状态，用于管理 API。 |

可选的 `ApiPort` 放在 `admin-auth.json` 中，例如 `"ApiPort": "127.0.0.1:10001"`。它为管理 API 和 `/api/clientendpoint` 客户端端点查询启用独立的 HTTP 监听，重启后生效。管理 API 使用 `X-API-Key`。初次部署可保留 `ApiPort: null`。管理后台、API 和转发规则应使用不同的监听端口。后台默认只绑定回环地址，远程管理请使用可信网络或加密通道。请将实际密码保存在数据目录，避免提交到版本库。

### 发布并安装为 Windows 服务

当前仅提供 **Windows x64 Release Native AOT** 预编译版本。

下载并解压 ZIP，然后按下方的 Release 版命令安装。 [下载 Windows x64 Native AOT ZIP](https://github.com/fp0991/PortMapService/releases/latest/download/PortMapService-win-x64.zip)

如需从源码构建，在装有 Visual Studio「使用 C++ 的桌面开发」工作负载和 Windows SDK 的 Windows 构建机上，从仓库根目录执行以下命令。

```powershell
dotnet publish .\PortMapService\PortMapService.csproj -c Release -r win-x64 -o .\PortMapService\artifacts\win-x64
```

#### Release 版命令行自动配置

把发布目录复制到目标机的受保护程序目录，在该目录打开管理员 PowerShell，运行发布版 EXE。

```powershell
.\PortMapService.exe -install
```

安装命令会准备数据目录和服务账户权限，补齐缺失的配置文件，注册并启动 `PortMapService`，并设为开机自动启动。首次生成 `admin-auth.json` 时，控制台会显示随机生成的登录密码和二级密码。首次生成 `settings.json` 时，转发规则为空。已存在的配置内容会保留。默认后台地址是 `http://127.0.0.1:9080/`。

以下命令使用独立的数据目录，把后台备用端口设为 `9081`，并延后本次启动。

```powershell
.\PortMapService.exe -install --data-dir "$env:ProgramData\PortMapServiceData" --admin-port 9081 --no-start
```

`admin-auth.json` 中显式填写的 `listenPort` 优先于 `--admin-port`。准备好后运行 `Start-Service PortMapService`，再用实际配置的地址和端口登录。

### 从源码发布 Linux Native AOT

项目基于跨平台的 .NET 10（.NET Core 的后续版本），可在装有 .NET 10 SDK 和原生构建工具链的 Linux 构建机上自行发布 Linux Native AOT 版本。以下以 Linux x64 为例，从仓库根目录执行。 [Microsoft Native AOT 构建要求](https://learn.microsoft.com/dotnet/core/deploying/native-aot/#prerequisites)

```bash
dotnet publish ./PortMapService/PortMapService.csproj -c Release -r linux-x64 -o ./PortMapService/artifacts/linux-x64
```

[详细运行和 API 文档](PortMapService/README.md#简体中文) · [MIT 许可证](LICENSE)

## English

PortMapService is a high-performance TCP forwarding service built on .NET 10. It uses asynchronous sockets to handle concurrent connections. Each rule maps a local listening IP address and port to an upstream host and TCP port. For example, you can reach a local web service running at `127.0.0.1:8080` through a forwarding rule listening at `127.0.0.1:18080`.

The built-in multilingual web console lets you manage forwarding rules and IP allowlists and denylists, and view active connections and live traffic. The service provides an API for managing rules and access lists. Upstream services can use `/api/clientendpoint` to look up the original client's IP address and source port.

### Why it was built

A single physical host often runs several virtual machines. When those VMs have no public IP addresses of their own, the host can accept incoming connections and forward them to the appropriate VM. In practice, the operating system's built-in port forwarding tools fell short in rule management, troubleshooting, and long-term reliability. PortMapService was built to give administrators a central place on the host to manage how clients reach those VMs and see the status of each forwarding rule.

### Run from source

Install the .NET 10 SDK on Windows. The repository includes the `Shineway.Net` project dependency. Run the following commands in PowerShell. On the first run, Notepad opens the password configuration file. Enter two distinct, nonblank passwords, save the file, and close Notepad to let the service start.

```powershell
git clone https://github.com/fp0991/PortMapService.git
Set-Location PortMapService

$dataDir = Join-Path (Get-Location) 'PortMapService\data'
$authFile = Join-Path $dataDir 'admin-auth.json'
New-Item -ItemType Directory -Path $dataDir -Force | Out-Null
if (-not (Test-Path -LiteralPath $authFile)) {
    Copy-Item .\PortMapService\admin-auth.example.json $authFile
    Start-Process notepad.exe -ArgumentList ('"{0}"' -f $authFile) -Wait
}
dotnet run --project .\PortMapService\PortMapService.csproj --no-launch-profile -- --data-dir $dataDir
```

Open `http://127.0.0.1:9080/`, select English in the language menu if needed, and sign in with `loginPassword`. Under **Forwarding rules**, select **New rule**. Enter the listening IP and port and the target host and port, enable the rule, and confirm the save with `secondaryPassword`. For the web service example above, listen on `127.0.0.1:18080`, target `127.0.0.1:8080`, and visit `http://127.0.0.1:18080/` to check forwarding. Press `Ctrl+C` to stop the foreground process.

### Administration console screenshot

![Forwarding rules in the PortMapService administration console in English](docs/images/admin-console-en.png)

The Remote Desktop example is configured to listen on `0.0.0.0:3390` and forward to `127.0.0.1:3389`. The example rule is disabled.

### Configuration

`--data-dir` selects the data directory. By default, the service uses the `data` folder next to the executable. The files below are relative to that directory.

| File | Purpose |
| --- | --- |
| `admin-auth.json` ([template](PortMapService/admin-auth.example.json)) | `loginPassword` signs in to the console and `secondaryPassword` confirms changes. `listenAddress` and `listenPort` default to `127.0.0.1` and `9080`. The `--admin-port` option applies when `listenPort` is omitted. Password and listener changes take effect after a restart. |
| `settings.json` ([template](PortMapService/settings.example.json)) | Stores forwarding rules in `mappings` and the global IP lists. A fresh instance starts with an empty rule list. Rules and lists saved in the console take effect immediately. To edit this file by hand, stop the service first and start it again after saving. |
| `api-keys.json` | The service stores API key hashes and status here after you create a key for the management API. |

The optional `ApiPort` field in `admin-auth.json`, for example `"ApiPort": "127.0.0.1:10001"`, enables a separate HTTP listener for the management API and `/api/clientendpoint` after a restart. The management API uses `X-API-Key`. For a fresh setup, you can leave `ApiPort` set to `null`. Use distinct listening ports for the console, API, and forwarding rules. The console binds to loopback by default. Use a trusted network or an encrypted channel for remote administration. Keep password files in the data directory and out of version control.

### Publish and install as a Windows service

The only prebuilt version currently provided is the **Windows x64 Release Native AOT** build.

Download and extract the ZIP, then follow the Release installation instructions below. [Download the Windows x64 Native AOT ZIP](https://github.com/fp0991/PortMapService/releases/latest/download/PortMapService-win-x64.zip)

To build from source, run the following command from the repository root on a Windows build machine with the Visual Studio **Desktop development with C++** workload and a Windows SDK.

```powershell
dotnet publish .\PortMapService\PortMapService.csproj -c Release -r win-x64 -o .\PortMapService\artifacts\win-x64
```

#### Automatic configuration from the Release command line

Copy the publish directory to a protected application directory on the target machine. Open an elevated PowerShell prompt there and run the published executable.

```powershell
.\PortMapService.exe -install
```

The installer prepares the data directory and service account permissions, creates any missing configuration files, registers and starts `PortMapService`, and sets it to start at boot. When it creates `admin-auth.json`, it displays the generated login and secondary passwords in the console. It creates `settings.json` with an empty rule list. Existing configuration values are preserved. The default console address is `http://127.0.0.1:9080/`.

The following example selects a dedicated data directory, sets the fallback console port to `9081`, and defers the initial start.

```powershell
.\PortMapService.exe -install --data-dir "$env:ProgramData\PortMapServiceData" --admin-port 9081 --no-start
```

An explicit `listenPort` in `admin-auth.json` takes precedence over `--admin-port`. When ready, run `Start-Service PortMapService` and sign in at the configured address and port.

### Publish Linux Native AOT from source

The project uses cross-platform .NET 10, the successor to .NET Core. You can publish a Linux Native AOT build from source on a Linux machine with the .NET 10 SDK and native build tools installed. Run this Linux x64 example from the repository root. [Microsoft Native AOT prerequisites](https://learn.microsoft.com/dotnet/core/deploying/native-aot/#prerequisites)

```bash
dotnet publish ./PortMapService/PortMapService.csproj -c Release -r linux-x64 -o ./PortMapService/artifacts/linux-x64
```

[Detailed operations and API documentation](PortMapService/README.md#english) · [MIT license](LICENSE)
