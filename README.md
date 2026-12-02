# PortMapService

[简体中文](#简体中文) · [English](#english)

## 简体中文

PortMapService 是面向 Windows 的 TCP 端口转发服务。每条规则把服务所在机器的监听 IP 和端口映射到一个上游主机和 TCP 端口。例如，上游 Web 服务已在本机 `127.0.0.1:8080` 运行时，可以通过 `127.0.0.1:18080` 转发访问它。内置 Web 后台可管理转发规则和 IP 白名单、黑名单，也可查看活动连接和实时流量。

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

### 配置

`--data-dir` 指定数据目录。省略时使用程序所在目录下的 `data`。下面的文件路径相对于数据目录。

| 文件 | 用途 |
| --- | --- |
| `admin-auth.json`（[模板](PortMapService/admin-auth.example.json)） | `loginPassword` 用于登录，`secondaryPassword` 用于确认后台写入。`listenAddress` 和 `listenPort` 默认是 `127.0.0.1` 和 `9080`，只有省略 `listenPort` 时才使用 `--admin-port` 指定的端口。密码和监听设置在重启后生效。 |
| `settings.json`（[模板](PortMapService/settings.example.json)） | 保存 `mappings` 转发规则以及全局访问名单。新实例默认没有规则。在后台保存规则和名单会立即生效。手动编辑此文件时，先停止服务，编辑完成后再启动。 |
| `api-keys.json` | 服务在创建 API Key 后保存密钥摘要与状态，用于管理 API。 |

可选的 `ApiPort` 放在 `admin-auth.json` 中，例如 `"ApiPort": "127.0.0.1:10001"`。它为管理 API 和 `/api/clientendpoint` 客户端端点查询启用独立的 HTTP 监听，重启后生效。管理 API 使用 `X-API-Key`。初次部署可保留 `ApiPort: null`。管理后台、API 和转发规则应使用不同的监听端口。后台默认只绑定回环地址，远程管理请使用可信网络或加密通道。请将实际密码保存在数据目录，避免提交到版本库。

### 发布并安装为 Windows 服务

在装有 Visual Studio「使用 C++ 的桌面开发」工作负载和 Windows SDK 的 Windows 构建机上，从仓库根目录发布 Windows x64 Native AOT 可执行文件。

```powershell
dotnet publish .\PortMapService\PortMapService.csproj -c Release -r win-x64 -o .\PortMapService\artifacts\win-x64
```

把发布目录复制到目标机的受保护程序目录，在该目录打开管理员 PowerShell，然后运行 `.\PortMapService.exe -install`。安装命令注册并启动服务，并设置开机自动启动。若数据目录没有 `admin-auth.json`，安装命令会生成并在控制台显示两套密码。可以用 `--data-dir` 指定数据目录。若安装时加了 `--no-start`，可用 `Start-Service PortMapService` 手动启动。安装完成后使用配置的后台地址登录，默认是 `http://127.0.0.1:9080/`。

[详细运行和 API 文档](PortMapService/README.md) · [MIT 许可证](LICENSE)

## English

PortMapService forwards TCP connections on Windows. Each rule maps a local listening IP address and port to an upstream host and TCP port. For example, if a local web service is already running at `127.0.0.1:8080`, you can forward connections to it through `127.0.0.1:18080`. The built-in web console manages forwarding rules and IP allowlists and denylists, and displays active connections and live traffic.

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

### Configuration

`--data-dir` selects the data directory. By default, the service uses the `data` folder next to the executable. The files below are relative to that directory.

| File | Purpose |
| --- | --- |
| `admin-auth.json` ([template](PortMapService/admin-auth.example.json)) | `loginPassword` signs in to the console and `secondaryPassword` confirms changes. `listenAddress` and `listenPort` default to `127.0.0.1` and `9080`. The `--admin-port` option applies when `listenPort` is omitted. Password and listener changes take effect after a restart. |
| `settings.json` ([template](PortMapService/settings.example.json)) | Stores forwarding rules in `mappings` and the global IP lists. A fresh instance starts with an empty rule list. Rules and lists saved in the console take effect immediately. To edit this file by hand, stop the service first and start it again after saving. |
| `api-keys.json` | The service stores API key hashes and status here after you create a key for the management API. |

The optional `ApiPort` field in `admin-auth.json`, for example `"ApiPort": "127.0.0.1:10001"`, enables a separate HTTP listener for the management API and `/api/clientendpoint` after a restart. The management API uses `X-API-Key`. For a fresh setup, you can leave `ApiPort` set to `null`. Use distinct listening ports for the console, API, and forwarding rules. The console binds to loopback by default. Use a trusted network or an encrypted channel for remote administration. Keep password files in the data directory and out of version control.

### Publish and install as a Windows service

On a Windows build machine with the Visual Studio **Desktop development with C++** workload and a Windows SDK, publish the Windows x64 Native AOT executable from the repository root.

```powershell
dotnet publish .\PortMapService\PortMapService.csproj -c Release -r win-x64 -o .\PortMapService\artifacts\win-x64
```

Copy the publish directory to a protected application directory on the target machine. Open an elevated PowerShell prompt there and run `.\PortMapService.exe -install`. This registers and starts the service and configures it to start at boot. If the data directory has no `admin-auth.json`, the installer generates both passwords and displays them in the console. Use `--data-dir` to select a data directory. If you installed with `--no-start`, run `Start-Service PortMapService` to start it. Sign in at the configured console address, which defaults to `http://127.0.0.1:9080/`.

[Detailed operations and API documentation in Chinese](PortMapService/README.md) · [MIT license](LICENSE)
