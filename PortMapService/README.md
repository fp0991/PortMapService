# PortMapService 详细使用说明 / Detailed Guide

[简体中文](#简体中文) · [English](#english)

## 简体中文

PortMapService 是基于 .NET 10 的高性能 TCP 端口转发服务，使用异步套接字处理并发连接。每条规则将本机的监听 IP 地址和端口映射到指定的上游主机和 TCP 端口。内置多语种 Web 管理后台可管理规则和 IP 访问名单，并查看活动连接与实时流量。管理 API 支持操作规则和访问名单，上游服务也可使用 `GET /api/clientendpoint` 查询来访客户端的实际 IP 地址和源端口。

项目简介、开发初衷和中英文后台截图见[仓库首页](../README.md#简体中文)。

### 在 Windows 上从源码运行

安装 .NET 10 SDK。仓库已经包含 `Shineway.Net` 依赖项目。在含有 `PortMapService.csproj` 的 `PortMapService` 子目录打开 PowerShell。首次运行时，复制密码配置模板，在记事本中填写两个不同的非空密码，保存并关闭记事本。

```powershell
New-Item -ItemType Directory -Path .\data -Force
if (-not (Test-Path -LiteralPath .\data\admin-auth.json)) {
  Copy-Item .\admin-auth.example.json .\data\admin-auth.json
  Start-Process notepad.exe -ArgumentList '.\data\admin-auth.json' -Wait
}
dotnet run --project .\PortMapService.csproj --no-launch-profile -- --data-dir .\data
```

`admin-auth.json` 的 `loginPassword` 用于登录，`secondaryPassword` 用于确认后台写入。密码支持 Unicode，两项必填并且必须不同。修改密码后重启服务，已有会话随即失效。

打开 `http://127.0.0.1:9080/` 登录。默认规则为空，重启后从数据目录中的 `settings.json` 加载已保存的规则。省略 `--data-dir` 时，程序读取可执行文件所在目录下的 `data`，与 PowerShell 当前目录无关。

登录页和管理后台共用顶部语言选择器，支持英语、法语、日语、韩语、简体中文、繁体中文、意大利语和西班牙语。语言选择按浏览器和站点地址保存在本地，首次访问默认显示简体中文。

管理 API 根据每个请求的 `Accept-Language` 返回已翻译的错误文本，并通过 `Content-Language` 标明应答语言。缺少受支持的语言时使用简体中文。错误的 `issue.code` 和 `issue.args` 可供客户端识别原因。服务日志记录原始系统诊断，便于排查问题。

转发规则和全局访问设置保存后立即生效。需要直接维护 `settings.json` 时，可在服务停止期间编辑文件，随后启动服务加载。

#### 管理后台监听

在 `admin-auth.json` 中用 `listenAddress` 指定 IPv4 或 IPv6 地址，用 `listenPort` 指定 `1` 到 `65535` 的端口，重启服务后生效。默认使用 `127.0.0.1:9080`。命令行参数 `--admin-port` 可指定备用端口，配置文件中的 `listenPort` 优先。

远程访问时可以绑定服务器网卡的 IP，并用 `http://服务器IP:配置端口/` 打开管理后台。使用 `0.0.0.0` 或 `::` 通配监听时，客户端仍使用服务器的实际 IP。IPv6 地址在 URL 中需要方括号，例如 `http://[::1]:9080/`。后台使用 HTTP，在可信管理网络内访问或通过加密通道接入。启用的转发规则不能占用管理端口。

##### 在后台修改服务设置

打开「服务设置」可以分别配置管理后台和「API 访问接口」的监听 IP 和端口。后者同时承载管理 API 和真实客户端 IP、端口查询。接口的 IP 和端口须成对填写，两栏都留空时，下次启动时关闭此监听。调用说明会随管理后台语言切换。两套密码可分别更新，留空保留对应密码。每次保存都需验证当前生效的二级密码。

管理后台、API 访问接口和映射规则的监听地址下拉框都列出 `0.0.0.0` 和服务所在机器的网卡 IP。`0.0.0.0` 表示所有 IPv4 网卡。已保存的地址暂时离线或从网卡移除时，编辑页面仍会保留该值。

页面同时显示当前监听地址和下次启动使用的地址。服务设置写入数据目录中的 `admin-auth.json`，新的监听与密码在重启后一起生效。若管理地址已变更，重启后使用新地址和端口重新登录。与这些监听端口冲突的转发规则会被拒绝。

`admin-auth.json` 可选的 `maxTotalConnections` 限制所有转发规则合计的连接数，默认 `2048`。`maxHttpConnections` 限制管理后台与 API 访问接口合计的 HTTP 连接数，默认 `512`。两项取值为 `1` 至 `65535`，修改后重启生效。达到上限时，新连接会被拒绝，正在使用的连接继续工作。单条转发规则的并发上限仍会独立检查。

Windows 发布版的 `-install` 命令会为专用服务身份配置数据目录和身份验证文件的权限。从旧版升级时，如果后台提示文件不可写，请在管理员 PowerShell 中对实际数据目录下的配置文件授予该权限。

```powershell
icacls 'D:\PortMapService\data\admin-auth.json' /grant 'NT SERVICE\PortMapService:(M)'
```

##### 在 YARP 后运行管理后台

把实际连接 PortMapService 的 YARP 内网 IP 填入 `admin-auth.json` 的 `trustedAdminProxies`，例如 `"trustedAdminProxies": ["127.0.0.1"]`，然后重启。启用 YARP 标准的 `X-Forwarded-For`、`X-Forwarded-Host` 和 `X-Forwarded-Proto`，使用默认 `Set` 行为，并在 YARP 路由匹配中指定管理域名。管理后台由可信代理报告的协议和主机校验浏览器来源。 [YARP 请求头说明](https://learn.microsoft.com/aspnet/core/fundamentals/servers/yarp/header-guidelines)

后台只采信名单内的直接代理写入的最后一个 `X-Forwarded-For` 值。代理未提供有效地址时，一键加白名单按钮会禁用；直连请求仍显示实际对端 IP。多层代理应由 YARP 根据其上游信任配置先解析来源，再转发给管理后台。

#### 转发规则、目标检测与运行指标

映射默认绑定 `127.0.0.1`，需要对外转发时可为规则选择网卡 IP 或通配地址，并按需开放对应的 Windows 防火墙入站端口。修改同一监听端点的目标或策略会影响新连接，正在转发的连接继续使用建立时的目标。停用或删除监听规则会结束其活动连接。若在同一端口上从通配地址切换到与它重叠的具体地址，请先停用旧监听，再保存新地址并启用。

XOR 仅用于兼容已有链路。需要保护转发内容时，由原协议在两端使用 TLS 等加密机制。

服务启动时逐条处理转发规则。无效字段、冲突的监听地址或无法绑定的端口会在对应规则显示失败原因，其他可用规则继续监听。同一个监听端点优先由配置文件中先成功绑定的规则使用，`0.0.0.0` 与同端口具体 IPv4 地址也会互相冲突。

在后台可以单独修改或删除已有的故障规则，也可以继续编辑其他规则。新提交的无效改动会被拒绝，当前监听和已建立连接继续工作。顶层 JSON 和全局访问策略仍需有效才能启动。

在管理后台的「映射规则」点击「验证所有目标端口」，可从 PortMapService 所在机器分批检测所有已保存的目标，包含已停用规则。检测和实际转发共用 10 秒的建连时限，覆盖目标域名解析和 TCP 建连。超时表示尚未确认可达性。将鼠标悬停在检测结果上，可查看实际连到的端点或失败原因，以及耗时。检测只建立并关闭 TCP 连接，不发送应用数据、不计入转发连接数，也不会修改规则。协议、登录和业务健康需由对应的上游服务单独确认。

「映射规则」页显示所有端口合计的上下行速率，也按规则显示各自的实时速率。上行是从来访客户端转发给后端的字节，下行是从后端转发给来访客户端的字节，按实际发送的字节计算。点击某条规则的连接数，可以查看当前 TCP 会话的来访 IP 和源端口；详情打开时会自动刷新。

管理面板同时显示服务进程的 CPU 占用、物理内存工作集、操作系统线程总数和在途 Socket 异步操作数。CPU 按进程可用的逻辑处理器归一化至 `0–100%`，取得两次可用样本前显示 `—`。Socket 指标统计转发器和目标端口探测当前正在等待的异步操作。运行时及 Kestrel 内部池化的 `SocketAsyncEventArgs` 实例由框架管理。

#### 访问名单

- 每行填写一个单 IP、CIDR 或含首尾地址的闭区间，例如 `192.0.2.10`、`192.0.2.0/24`、`192.0.2.20-192.0.2.29`、`2001:db8::/32`。
- 全局或规则黑名单命中即拒绝。其余连接命中任一白名单时放行并跳过自动封禁。
- 规则白名单有条目时，未命中任一白名单的连接会被拒绝。只有全局白名单时，它提供放行例外，常规来源继续按规则的其他条件判断。
- 自动封禁可逐条启停。每个源 IP 在两分钟窗口内超过设置的连接次数时，触发该规则的临时封禁。设置 `0` 关闭自动封禁。
- 在「全局访问名单」选择「加入白名单」，输入二级密码即可将当前管理连接的来源 IP 加入全局白名单。使用默认绑定时，本机访问显示 `127.0.0.1`；通过网卡地址直连时，显示该连接的实际来源 IP。

#### 后端查询客户端真实端点

`GET /api/clientendpoint?ip=<IP>&port=<端口>` 兼容旧版 Shineway.Socket PortMapHttpService。新实例默认关闭 API 监听。要启用，可以在 `admin-auth.json` 中设置 `"ApiPort": "192.168.137.1:10001"` 并重启，将地址替换成后端能访问的宿主机内网地址。仅填写端口号时会监听全部 IPv4 地址，也支持 `[IPv6]:端口`。

省略 `ApiPort` 或将其设为 `null` 时，服务会尝试使用 `settings.json` 中的迁移地址 `migratedApiPort`。在 `admin-auth.json` 中设置 `"apiDisabled": true` 可关闭 API 监听，同时跳过迁移地址。重新启用时，配置有效的 API 地址，将 `apiDisabled` 改为 `false` 并重启。调用方可直接请求 API 访问接口，无需管理后台登录。请将该监听绑定到业务后端所在的可信网络。管理后台、API 访问接口和启用的转发规则使用不同的监听端口。

`ip` 和 `port` 是业务后端从转发连接的 `RemoteEndPoint` 读取的对端 IP 和端口。命中时 HTTP 200 返回 `{"found":true,"ip":"203.0.113.8","port":5555}`，其中地址属于原始客户端。未命中同样返回 HTTP 200，正文为 `{"found":false,"ip":null,"port":0}`。无效参数返回 HTTP 400。IPv4 映射 IPv6 地址会自动归一化。记录在转发连接存续期间有效，双向连接结束后保留 5 分钟，服务重启会清空。

MailServer 的 `Mail:ClientEndpoint:Endpoint` 可沿用旧地址。只要 `ApiPort` 绑定与旧服务一致，调用方式和返回格式都无需调整。

启用 API 访问接口时，显式设置的 `ApiPort` 格式无效或与管理后台共用端口会导致服务报告配置错误并退出。迁移地址无效、与管理端口冲突，或者 API 监听无法绑定时，管理后台和正常转发规则会继续工作，后台会显示原因。修正配置或网卡问题后，重启服务即可重新尝试绑定。

管理后台和 API 访问接口可分别绑定到不同网卡。例如后台只接受同机 YARP 的请求，API 访问接口供业务后端和管理脚本访问，可在 `data/admin-auth.json` 中设置以下三个字段，同时保留已有密码及其他配置。`192.168.137.1` 必须是服务部署机器上相应网卡的 IP。

```json
{
  "listenAddress": "127.0.0.1",
  "listenPort": 9080,
  "ApiPort": "192.168.137.1:10001"
}
```

#### API Key 与管理接口

登录后台后，在「API Key」页创建有名称的密钥。创建和撤销都要验证二级密码。新密钥只在创建时显示，服务把密钥摘要和名称等信息保存在数据目录的 `api-keys.json`。撤销立即生效，密钥状态会跨重启保留。

管理接口与 `GET /api/clientendpoint` 共用「API 访问接口」，调用时使用该接口当前生效的 IP 和端口。管理请求用 `X-API-Key` 请求头传递密钥，真实客户端查询沿用原调用方式，无需密钥。管理后台页面和密钥的创建、撤销使用后台监听。

```powershell
$base = 'http://192.168.137.1:10001'
$headers = @{ 'X-API-Key' = $env:PORTMAP_API_KEY }
Invoke-RestMethod -Uri "$base/api/management/rules" -Headers $headers

$path = '/api/management/global/whitelist'
$current = Invoke-RestMethod -Uri "$base$path" -Headers $headers
$body = @{ revision = $current.revision; entries = @('192.168.10.15', '192.168.20.0/24') } | ConvertTo-Json
Invoke-RestMethod -Method Put -Uri "$base$path" -Headers $headers -ContentType 'application/json' -Body $body
```

| 方法 | 路径 | 请求或响应 |
| --- | --- | --- |
| GET | `/api/management/rules` | 返回 `{revision,rules}` |
| POST | `/api/management/rules` | 提交 `{revision,rule}`，成功返回 HTTP 201 和 `{revision,id}`，规则 ID 由服务生成 |
| DELETE | `/api/management/rules?ruleId=<ID>&revision=<修订号>` | 删除该规则，返回 `{revision}` |
| GET、PUT | `/api/management/global/whitelist` | 读写全局白名单 |
| GET、PUT | `/api/management/global/blacklist` | 读写全局黑名单 |
| GET、PUT | `/api/management/rules/whitelist?ruleId=<ID>` | 读写指定规则的白名单 |
| GET、PUT | `/api/management/rules/blacklist?ruleId=<ID>` | 读写指定规则的黑名单 |

新增规则的 `rule` 对象与 `settings.json` 中的一条规则同形。最少填写监听端口、目标主机和目标端口。下列请求新增一条 SMTP 转发规则。

```json
{
  "revision": 7,
  "rule": {
    "name": "SMTP",
    "listenAddress": "127.0.0.1",
    "listenPort": 2525,
    "targetHost": "192.168.10.15",
    "targetPort": 25
  }
}
```

名单读取和替换使用 `{revision,entries}`。每次 PUT 替换指定名单，传空数组可清空。IP、CIDR 和闭区间的格式与后台一致。查询参数中的 `ruleId` 需要 URL 编码。写入使用最近一次读取的映射配置修订号。遇到 HTTP 409 修订冲突时，先重新读取并合并变更，再提交。密钥缺失、无效或已撤销返回 HTTP 401，规则不存在返回 HTTP 404。

### Windows x64 Native AOT

下载 Windows x64 Release Native AOT 压缩包并解压，管理页资源已嵌入 EXE。 [下载最新版 Windows x64 ZIP](https://github.com/fp0991/PortMapService/releases/latest/download/PortMapService-win-x64.zip)

如需自行构建，在装有 C++ 桌面开发工作负载和 Windows SDK 的 Windows 构建机上，进入含有 `PortMapService.csproj` 的子目录并运行以下命令。 [Microsoft Native AOT 发布说明](https://learn.microsoft.com/dotnet/core/deploying/native-aot/)

```powershell
dotnet publish .\PortMapService.csproj -c Release -r win-x64 -o .\artifacts\win-x64
```

#### 安装为 Windows 服务

将解压后的文件复制到目标机的受保护程序目录，在该目录打开管理员 PowerShell 并运行自动配置命令。服务以 `LocalService` 运行，使用专用服务身份访问受限的数据目录，并配置为开机自动启动。

```powershell
.\PortMapService.exe -install
```

默认使用可执行文件旁的 `data`。安装时会创建缺失的数据目录，并补齐缺失的配置文件。首次生成 `admin-auth.json` 时，控制台会显示两个不同的 8 字符随机密码，分别用于登录和二级验证。新建的 `settings.json` 默认没有转发规则。安装完成后，服务使用数据目录中的配置启动。

需要指定数据目录或管理后台的后备端口时，可在注册时使用 `--data-dir` 和 `--admin-port`。`admin-auth.json` 中显式设置的 `listenPort` 优先。`--no-start` 会照常补齐配置并注册服务，随后可运行 `Start-Service PortMapService` 启动。

```powershell
.\PortMapService.exe -install --data-dir "$env:ProgramData\PortMapServiceData" --admin-port 9081 --no-start
```

密码文件包含实际凭据，应保留在数据目录，避免提交到版本库。升级时先停止服务，再替换程序并启动。已注册服务继续使用它的启动参数。

#### 卸载 Windows 服务

在管理员 PowerShell 中执行以下命令。它会先停止服务，再删除服务注册，并保留程序和数据目录中的规则、密码配置和 API Key。

```powershell
.\PortMapService.exe -uninstall
```

#### 服务启动与故障恢复

单条监听出现可恢复故障时会退避重试，管理页在重试期间显示该规则的故障状态。启动配置错误或必需端口被占用时，进程以非零状态退出；成功取得数据目录锁后发生的最后一次致命错误会写入 `last-fatal-error.log`。

启动期间，若 Windows 报告配置文件被短暂独占，服务最多重试约 1.5 秒。安装阶段已完成服务注册但首次启动失败时，可根据启动错误修复配置，然后直接重新启动已注册的服务。

在线提交规则后，已退役监听的连接在后台清理。服务关闭时会取消并关闭转发套接字，转发清理的等待时限为 5 秒，超时会记入日志。

安装命令会配置 Windows 服务控制管理器，进程异常终止后分别在 5 秒和 30 秒重启，继续失败时停止自动重启。连续 24 小时无故障后清零计数。下列命令可给已有服务启用相同恢复设置。

```powershell
sc.exe failure PortMapService reset= 86400 actions= 'restart/5000/restart/30000/none/0'
sc.exe failureflag PortMapService 0
```

[Windows 服务恢复动作说明](https://learn.microsoft.com/windows/win32/api/winsvc/ns-winsvc-service_failure_actionsw)

#### 验证服务启动

安装完成后，可按默认管理地址检查 Windows 服务状态和后台响应。自定义管理地址或端口时，替换示例中的 URL。

```powershell
Get-Service PortMapService
(Invoke-WebRequest -UseBasicParsing -Uri 'http://127.0.0.1:9080/').StatusCode
```

服务应显示 `Running`，管理首页应返回 HTTP `200`。登录后，可在「映射规则」页面查看各条规则的监听状态和目标端口检测结果。

### 从源码发布 Linux Native AOT

在装有 .NET 10 SDK 和原生构建工具链的 Linux 构建机上，进入含有 `PortMapService.csproj` 的子目录。以下命令以 Linux x64 为例。 [Microsoft Native AOT 构建要求](https://learn.microsoft.com/dotnet/core/deploying/native-aot/#prerequisites)

```bash
dotnet publish ./PortMapService.csproj -c Release -r linux-x64 -o ./artifacts/linux-x64
```

## English

PortMapService is a high-performance TCP port forwarding service built on .NET 10. It uses asynchronous sockets to handle concurrent connections. Each rule forwards connections from a local listening IP address and port to an upstream host and TCP port. The built-in multilingual web console manages rules and IP access lists and shows active connections and live traffic. The management API operates on rules and access lists. Upstream services can use `GET /api/clientendpoint` to look up the original client's IP address and source port.

See the [main README](../README.md#english) for the project overview, motivation, and screenshots in both languages.

### Run from source on Windows

Install the .NET 10 SDK. The repository includes the `Shineway.Net` dependency. Open PowerShell in the `PortMapService` subdirectory that contains `PortMapService.csproj`. On the first run, the command copies the authentication template and opens it in Notepad. Enter two distinct, nonblank passwords, save the file, and close Notepad.

```powershell
New-Item -ItemType Directory -Path .\data -Force
if (-not (Test-Path -LiteralPath .\data\admin-auth.json)) {
  Copy-Item .\admin-auth.example.json .\data\admin-auth.json
  Start-Process notepad.exe -ArgumentList '.\data\admin-auth.json' -Wait
}
dotnet run --project .\PortMapService.csproj --no-launch-profile -- --data-dir .\data
```

In `admin-auth.json`, `loginPassword` signs in to the console and `secondaryPassword` confirms changes. Both fields are required, must differ, and accept Unicode. Restart the service after changing a password. The restart invalidates existing sessions.

Open `http://127.0.0.1:9080/` to sign in. A fresh instance starts with an empty rule list. At startup, the service loads saved rules from `settings.json` in the data directory. If you omit `--data-dir`, it uses the `data` directory beside the executable.

The sign-in page and admin console share a language selector at the top. It offers English, French, Japanese, Korean, Simplified Chinese, Traditional Chinese, Italian, and Spanish. The browser remembers the selected language for each site address. Simplified Chinese is the default on the first visit.

The management API uses each request's `Accept-Language` header to localize error messages and reports the selected language in `Content-Language`. Simplified Chinese is the fallback when the request specifies no supported language. Clients can inspect `issue.code` and `issue.args` for structured error details. Service logs retain the underlying system diagnostics for troubleshooting.

Forwarding rules and global access settings take effect immediately when saved in the console. To edit `settings.json` by hand, stop the service, save your changes, and start the service again.

#### Admin console listener

Set `listenAddress` in `admin-auth.json` to an IPv4 or IPv6 address and `listenPort` to a port from `1` to `65535`. Changes take effect after a restart. The default address is `127.0.0.1:9080`. The `--admin-port` option specifies a fallback port. An explicit `listenPort` in the file takes precedence.

For remote administration, bind to a server interface address and open `http://SERVER-IP:PORT/`. For a wildcard bind such as `0.0.0.0` or `::`, use the server's actual IP address in the browser. Enclose IPv6 addresses in brackets, as in `http://[::1]:9080/`. The console uses HTTP. Access it through a trusted management network or an encrypted channel. Reserve the console port for administration and use other ports for forwarding rules.

##### Edit service settings in the console

Under **Service settings**, you can set separate listen addresses and ports for the admin console and the **API access endpoint**. The API endpoint serves both management requests and original client IP and source port lookups. Set the API address and port together, or leave both blank to disable this listener on the next start. The API instructions follow the selected console language. Each password can be changed separately. Leave a password field blank to keep its current value. Confirm each save with the current secondary password.

The address selectors for the admin console, API endpoint, and forwarding rules list `0.0.0.0` and the host's interface addresses. `0.0.0.0` binds all IPv4 interfaces. Saved addresses remain selectable if they are temporarily offline or have been removed from an interface.

The page displays the active listeners and the settings for the next start. The service writes changes to `admin-auth.json` in the data directory. Listener and password changes take effect together after a restart. If the admin address changes, sign in at the new address and port. The service rejects forwarding rules that conflict with either listener's port.

The optional `maxTotalConnections` in `admin-auth.json` caps concurrent connections across all forwarding rules and defaults to `2048`. The `maxHttpConnections` setting caps HTTP connections across the admin console and API listener and defaults to `512`. Both accept values from `1` to `65535` and take effect after a restart. At the limit, the service rejects new connections while allowing active ones to continue. Each rule's connection limit is enforced separately.

The Windows release's `-install` command assigns the service identity access to its data directory and authentication file. After upgrading from an earlier version, if the console reports that it cannot write this file, grant the service identity access to the actual file in an elevated PowerShell prompt.

```powershell
icacls 'D:\PortMapService\data\admin-auth.json' /grant 'NT SERVICE\PortMapService:(M)'
```

##### Run the admin console behind YARP

Add the internal IP address from which YARP connects to PortMapService to `trustedAdminProxies` in `admin-auth.json`. For a local proxy, use `"trustedAdminProxies": ["127.0.0.1"]`. Restart PortMapService. Enable YARP's `X-Forwarded-For`, `X-Forwarded-Host`, and `X-Forwarded-Proto` headers with the default `Set` behavior and configure the admin hostname in the YARP route match. The console uses the scheme and host reported by the trusted proxy to validate the browser origin. [YARP header guidelines](https://learn.microsoft.com/aspnet/core/fundamentals/servers/yarp/header-guidelines)

The console accepts the last `X-Forwarded-For` value supplied by a trusted direct proxy. It disables the quick allow-list action if that proxy supplies no valid address. For direct requests, the console shows the actual peer IP. In a multi-proxy deployment, configure YARP to resolve the source using its own upstream trust settings before forwarding the request to the console.

#### Forwarding rules, target checks, and telemetry

Forwarding rules bind to `127.0.0.1` by default. To accept connections from other machines, use an interface address or a wildcard and open the corresponding inbound Windows Firewall port as needed. Changes to the target or policy of a listener apply to new connections. Existing connections keep the target selected when they opened. Disabling or deleting a listener closes its active connections. To switch from a wildcard bind to an overlapping specific address on the same port, disable the old listener, save the new address, and enable the rule again.

Use the legacy XOR option for compatibility with existing connections that use it. To protect forwarded traffic, use TLS or another encryption mechanism in the application protocol at both ends.

At startup, the service loads forwarding rules individually. The console displays errors for invalid fields, conflicting addresses, or ports it could not bind. Other valid rules continue listening. The first rule in the configuration that successfully binds a listening endpoint takes precedence. `0.0.0.0` also conflicts with any specific IPv4 address on the same port.

You can edit or delete an existing rule with an error and continue editing other rules. The console rejects invalid changes and keeps current listeners and established connections active. The top-level JSON and the global access policy must be valid for the service to start.

In **Forwarding rules**, select **Check all target ports** to check every saved target in batches from the PortMapService host, including targets of disabled rules. Probes share the forwarding service's 10-second connection deadline, which covers name resolution and TCP connection setup. A timeout leaves reachability unconfirmed. Hover over a result to see the endpoint reached or the error, along with the elapsed time. Each probe opens and closes a TCP connection, sends zero application bytes, works with saved rules in read-only mode, and is excluded from forwarding connection counts. Check protocol behavior, sign-in, and application health separately on the upstream service.

The **Forwarding rules** page shows upload and download rates both across all listeners and per rule. Upload measures bytes sent from clients to the upstream service. Download measures bytes sent from the upstream service to clients. Rates reflect bytes actually sent. Select a rule's connection count to see the originating IP and source port for active TCP sessions. The details refresh while open.

The admin panel reports CPU usage, resident working set, operating system thread count, and in-flight asynchronous socket operations. CPU usage is normalized to `0–100%` of the logical processors available to the process and displays `—` until two samples are available. The socket metric counts operations currently pending in forwarding and target checks. The runtime and Kestrel manage their pooled `SocketAsyncEventArgs` internally.

#### IP access lists

- Enter one IP address, CIDR block, or inclusive IP range per line. Examples include `192.0.2.10`, `192.0.2.0/24`, `192.0.2.20-192.0.2.29`, and `2001:db8::/32`.
- A match on the global or rule deny list rejects the connection. For all other connections, a match on either allow list permits the connection and bypasses automatic bans.
- When a rule's allow list contains entries, a connection must match at least one allow list. If only the global allow list has entries, it provides exceptions and other sources are evaluated against the rule's other conditions.
- Configure automatic bans per rule. A source IP that exceeds the configured connection count in a two-minute window is temporarily banned for that rule. Set the threshold to `0` to disable automatic bans.
- Under **Global access lists**, select **Add to allowlist** and enter the secondary password to add the current admin connection's source IP. A local connection using the default binding shows `127.0.0.1`. A direct connection to a network interface shows the connection's actual source IP.

#### Original client endpoint lookup

`GET /api/clientendpoint?ip=<IP>&port=<PORT>` is compatible with the legacy Shineway.Socket PortMapHttpService. The API listener is disabled on a fresh instance. To enable it, set `"ApiPort": "192.168.137.1:10001"` in `admin-auth.json` and restart the service. Replace the address with a host IP reachable by the upstream application. A port number by itself binds all IPv4 interfaces. The `[IPv6]:port` format is also supported.

If `ApiPort` is omitted or set to `null`, the service tries the migrated address `migratedApiPort` in `settings.json`. Set `"apiDisabled": true` in `admin-auth.json` to disable the API listener and skip the migrated address. To re-enable the listener, configure a valid API address, set `apiDisabled` to `false`, and restart. Upstream applications can call the lookup endpoint directly without signing in to the console. Bind the listener to a trusted network reachable by those applications. Use separate listening ports for the admin console, API endpoint, and enabled forwarding rules.

Use the peer IP address and port from the forwarded connection's `RemoteEndPoint` on the upstream application as `ip` and `port`. A match returns HTTP 200 with `{"found":true,"ip":"203.0.113.8","port":5555}`, where the IP and port belong to the original client. A missing record returns HTTP 200 with `{"found":false,"ip":null,"port":0}`. Invalid parameters return HTTP 400. The service normalizes IPv4-mapped IPv6 addresses. Records remain available during the forwarded connection and for five minutes after both sides close. Restarting the service clears the records.

MailServer can keep using its existing `Mail:ClientEndpoint:Endpoint` URL. Bind `ApiPort` to the same address and port as the old service to keep the request and response format compatible.

With the API listener enabled, an invalid explicit `ApiPort` or a port shared with the admin console causes the service to report a configuration error and exit. An invalid migrated address, a migrated port conflict, or a bind failure leaves the admin console and valid forwarding rules running. The console shows the reason. Restart after correcting the configuration or interface issue to retry the bind.

The console and API listener can bind to different interfaces. For example, the console can accept YARP requests on loopback while upstream applications and management scripts use the API on an internal interface. Add the following fields to `data/admin-auth.json` alongside the existing passwords and other settings. `192.168.137.1` must be an IP address assigned to the corresponding interface on the PortMapService host.

```json
{
  "listenAddress": "127.0.0.1",
  "listenPort": 9080,
  "ApiPort": "192.168.137.1:10001"
}
```

#### API keys and management API

Sign in to the console and use **API Keys** to create a named key. Creating or revoking a key requires the secondary password. The console displays the new key only at creation. The service stores its hash, name, and other metadata in `api-keys.json` in the data directory. Revocation takes effect immediately, and key status persists across restarts.

Management requests and `GET /api/clientendpoint` share the API listener. Use its active IP address and port. Send `X-API-Key` with management requests. Original client endpoint lookup retains its existing unauthenticated request format. The web console and the API key creation and revocation actions use the admin console listener.

```powershell
$base = 'http://192.168.137.1:10001'
$headers = @{ 'X-API-Key' = $env:PORTMAP_API_KEY }
Invoke-RestMethod -Uri "$base/api/management/rules" -Headers $headers

$path = '/api/management/global/whitelist'
$current = Invoke-RestMethod -Uri "$base$path" -Headers $headers
$body = @{ revision = $current.revision; entries = @('192.168.10.15', '192.168.20.0/24') } | ConvertTo-Json
Invoke-RestMethod -Method Put -Uri "$base$path" -Headers $headers -ContentType 'application/json' -Body $body
```

| Method | Path | Request or response |
| --- | --- | --- |
| GET | `/api/management/rules` | Returns `{revision,rules}` |
| POST | `/api/management/rules` | Submit `{revision,rule}`. Success returns HTTP 201 and `{revision,id}` with a server-generated rule ID. |
| DELETE | `/api/management/rules?ruleId=<ID>&revision=<REVISION>` | Deletes the selected rule and returns `{revision}` |
| GET, PUT | `/api/management/global/whitelist` | Reads or replaces the global allow list |
| GET, PUT | `/api/management/global/blacklist` | Reads or replaces the global deny list |
| GET, PUT | `/api/management/rules/whitelist?ruleId=<ID>` | Reads or replaces a rule's allow list |
| GET, PUT | `/api/management/rules/blacklist?ruleId=<ID>` | Reads or replaces a rule's deny list |

The `rule` object for a new rule has the same shape as an entry in `settings.json`. The minimum fields are the listen port, target host, and target port. The following request adds an SMTP forwarding rule.

```json
{
  "revision": 7,
  "rule": {
    "name": "SMTP",
    "listenAddress": "127.0.0.1",
    "listenPort": 2525,
    "targetHost": "192.168.10.15",
    "targetPort": 25
  }
}
```

List reads and replacements use `{revision,entries}`. A PUT replaces the selected list. Send an empty array to clear it. IP addresses, CIDR blocks, and inclusive ranges use the same formats as the console. URL-encode the `ruleId` query parameter. For writes, use the revision from the latest read of the forwarding configuration. On an HTTP 409 revision conflict, read the current configuration, merge your changes, and submit again. A missing, invalid, or revoked key returns HTTP 401. An unknown rule returns HTTP 404.

### Windows x64 Native AOT

Download and extract the Windows x64 Release Native AOT ZIP. The EXE contains the admin console assets. [Download the latest Windows x64 ZIP](https://github.com/fp0991/PortMapService/releases/latest/download/PortMapService-win-x64.zip)

To build it yourself, use a Windows build machine with the **Desktop development with C++** workload and the Windows SDK. Run the following command from the subdirectory containing `PortMapService.csproj`. [Microsoft Native AOT deployment documentation](https://learn.microsoft.com/dotnet/core/deploying/native-aot/)

```powershell
dotnet publish .\PortMapService.csproj -c Release -r win-x64 -o .\artifacts\win-x64
```

#### Install as a Windows service

Copy the extracted files to a protected application directory on the target machine. Open an elevated PowerShell prompt in that directory and run the automatic configuration command. The service runs as `LocalService`, uses a dedicated service identity to access its restricted data directory, and is configured to start at boot.

```powershell
.\PortMapService.exe -install
```

By default, the installer uses the `data` directory beside the executable. It creates the directory and configuration files as needed. When it creates `admin-auth.json`, it prints two distinct random eight-character passwords for sign-in and secondary verification. A newly created `settings.json` has an empty forwarding rule list. The service starts with the configuration in the data directory.

Use `--data-dir` to choose the data directory and `--admin-port` to set a fallback admin port. An explicit `listenPort` in `admin-auth.json` takes precedence. With `--no-start`, the installer creates any missing configuration and registers the service. Run `Start-Service PortMapService` when ready to start it.

```powershell
.\PortMapService.exe -install --data-dir "$env:ProgramData\PortMapServiceData" --admin-port 9081 --no-start
```

Store the password file in the data directory and keep it out of version control. To upgrade, stop the service, replace the executable, and start the service again. The registered Windows service keeps its existing startup arguments.

#### Uninstall the Windows service

Run the following command from an elevated PowerShell prompt. It stops the service and removes its registration. The executable, forwarding rules, password configuration, and API keys remain on disk.

```powershell
.\PortMapService.exe -uninstall
```

#### Startup and recovery

When an individual listener encounters a recoverable failure, it retries with backoff. The console displays the rule's error while it retries. A startup configuration error or an occupied required port causes the process to exit with a nonzero status. The most recent fatal error after the data directory lock is acquired is written to `last-fatal-error.log`.

During startup, the service retries for up to about 1.5 seconds if Windows reports that a configuration file is temporarily locked. If installation registers the service and its first startup fails, correct the configuration based on the startup error, then start the registered service again.

When rules are saved online, the service cleans up connections from retired listeners in the background. During shutdown it cancels pending operations and closes forwarding sockets. The cleanup wait is capped at five seconds, and timeouts are logged.

The installer configures the Windows Service Control Manager to restart the process after five seconds on the first unexpected termination and after 30 seconds on the second. Further failures stop automatic restarts. The failure count resets after 24 hours without a failure. The following commands apply the same recovery settings to an existing service.

```powershell
sc.exe failure PortMapService reset= 86400 actions= 'restart/5000/restart/30000/none/0'
sc.exe failureflag PortMapService 0
```

[Windows service recovery actions](https://learn.microsoft.com/windows/win32/api/winsvc/ns-winsvc-service_failure_actionsw)

#### Verify startup

After installation, check the Windows service and its response at the default console address. If you configured a custom listen address or port, use its URL instead.

```powershell
Get-Service PortMapService
(Invoke-WebRequest -UseBasicParsing -Uri 'http://127.0.0.1:9080/').StatusCode
```

The service should show `Running` and the admin home page should return HTTP `200`. Sign in and open **Forwarding rules** to see each rule's listener status and target check result.

### Build Linux Native AOT from source

On a Linux build machine with the .NET 10 SDK and native build tools, open the subdirectory containing `PortMapService.csproj`. The following example targets Linux x64. [Microsoft Native AOT prerequisites](https://learn.microsoft.com/dotnet/core/deploying/native-aot/#prerequisites)

```bash
dotnet publish ./PortMapService.csproj -c Release -r linux-x64 -o ./artifacts/linux-x64
```
