# IocpSocketServer & IocpSocketClient 使用说明书

## 📚 目录

- [简介](#简介)
- [快速入门](#快速入门)
- [IocpSocketServer 完整指南](#iocp-socket-server-完整指南)
- [IocpSocketClient 完整指南](#iocp-socket-client-完整指南)
- [高级功能](#高级功能)
- [最佳实践](#最佳实践)
- [常见问题](#常见问题)

---

## 简介

`Shineway.Net` 是一个高性能的 IOCP (I/O Completion Port) 网络库，支持：

- ✅ TCP 服务器/客户端
- ✅ UDP 服务器
- ✅ TLS/SSL 加密
- ✅ 粘包处理（长度前缀/分隔符）
- ✅ 零拷贝发送
- ✅ 流控机制
- ✅ 性能指标监控

**目标框架**: .NET 9, .NET 10

---

## 快速入门

### 最简单的 TCP Echo 服务器

```csharp
using Shineway.Net;
using System.Net;
using System.Text;

// 创建服务器
using var server = new IocpSocketServer();

// 监听数据接收
server.OnReceived = (socket, data) =>
{
    Console.WriteLine($"收到: {Encoding.UTF8.GetString(data.Span)}");
    // Echo 回客户端
    server.SendAsync(socket, data.ToArray());
};

// 启动服务器
server.StartTcp(IPAddress.Any, 8080);
Console.WriteLine("服务器运行在 8080 端口");
Console.ReadLine();
```

### 最简单的 TCP 客户端

```csharp
using Shineway.Net;
using System.Text;

// 创建客户端
using var client = new IocpSocketClient();

// 监听数据接收
client.OnReceived = data =>
{
    Console.WriteLine($"收到: {Encoding.UTF8.GetString(data.Span)}");
};

// 连接服务器
await client.ConnectAsync("localhost", 8080);

// 发送消息
await client.SendAsync(Encoding.UTF8.GetBytes("Hello Server!"));

Console.ReadLine();
```

---

## IOCP Socket Server 完整指南

### 构造函数

#### 1. 使用选项对象（推荐）

```csharp
var options = new IocpServerOptions
{
    BufferSize = 65536,                    // 缓冲区大小 64KB
    MaxConnections = 10000,                 // 最大连接数
    EnableTls = false,                      // 是否启用 TLS
    PreallocatedSaeaCount = 100,           // 预分配 SAEA 数量
    EnableMetrics = true,                   // 启用性能监控
    FrameParserMode = FrameParserMode.None, // 粘包处理模式
    MaxPendingSends = 16                    // 每连接最大待发送数
};

using var server = new IocpSocketServer(options);
```

#### 2. 简单构造（兼容旧版）

```csharp
// 参数：最大连接数, 缓冲区大小
using var server = new IocpSocketServer(maxConnections: 1000, bufferSize: 8192);
```

---

### 属性

#### ConnectionCount - 当前连接数

```csharp
int count = server.ConnectionCount;
Console.WriteLine($"当前连接数: {count}");
```

#### Metrics - 性能指标

```csharp
var metrics = server.Metrics;
Console.WriteLine($"总接收字节: {metrics.TotalBytesReceived}");
Console.WriteLine($"总发送字节: {metrics.TotalBytesSent}");
Console.WriteLine($"活动连接: {metrics.ActiveConnections}");
Console.WriteLine($"总错误数: {metrics.TotalErrors}");
Console.WriteLine($"运行时间: {metrics.Uptime}");

// 获取快照
var snapshot = metrics.GetSnapshot();
```

---

### 事件

#### OnClientConnected - 客户端连接

启用 TLS 时，此回调在握手成功后触发，可以在回调中调用 `SendTls`/`SendTlsAsync`。握手默认超时为 15 秒，可通过 `TlsHandshakeTimeout` 配置；`Timeout.InfiniteTimeSpan` 表示不设握手超时。

```csharp
server.OnClientConnected = socket =>
{
    var endpoint = socket.RemoteEndPoint;
    Console.WriteLine($"客户端连接: {endpoint}");
    
    // 可以在这里保存客户端信息
    // 例如：clientDict[socket] = new ClientInfo();
};
```

#### OnClientDisconnected - 客户端断开

```csharp
server.OnClientDisconnected = socket =>
{
    try
    {
        var endpoint = socket.RemoteEndPoint;
        Console.WriteLine($"客户端断开: {endpoint}");
    }
    catch (ObjectDisposedException)
    {
        Console.WriteLine("客户端断开（Socket 已释放）");
    }
    
    // 清理客户端资源
    // clientDict.TryRemove(socket, out _);
};
```

#### OnReceived - 接收数据

`data` 是借用的接收内存，仅保证在本次同步回调返回前有效。跨 `await` 使用、交给其他线程或长期保存时，先调用 `data.ToArray()` 复制内容。

```csharp
server.OnReceived = (socket, data) =>
{
    // data 是 ReadOnlyMemory<byte>，零拷贝
    var text = Encoding.UTF8.GetString(data.Span);
    Console.WriteLine($"收到数据: {text}");
    
    // 处理数据
    ProcessData(socket, data);
};
```

#### OnError - 错误处理

```csharp
server.OnError = (socket, exception) =>
{
    // 过滤常见的无害异常
    if (exception is ObjectDisposedException)
        return;
    
    if (exception is SocketException se)
    {
        // 连接重置是正常的客户端断开
        if (se.SocketErrorCode == SocketError.ConnectionReset)
            return;
    }
    
    Console.WriteLine($"错误: {exception.Message}");
};
```

---

### 方法

#### 1. StartTcp - 启动 TCP 服务器

```csharp
// 基本用法
server.StartTcp(IPAddress.Any, 8080);

// 指定 backlog（等待连接队列长度）
server.StartTcp(IPAddress.Any, 8080, backlog: 200);

// 监听指定 IP
server.StartTcp(IPAddress.Parse("192.168.1.100"), 8080);

// 监听 IPv6
server.StartTcp(IPAddress.IPv6Any, 8080);
```

#### 2. StartUdp - 启动 UDP 服务器

```csharp
// 基本用法
server.StartUdp(IPAddress.Any, 9090);

// 指定预投递接收数量（提高吞吐量）
server.StartUdp(IPAddress.Any, 9090, prepostReceives: 8);

// UDP 接收处理
server.OnReceived = (socket, data) =>
{
    // socket 是 UDP Socket（不是客户端 Socket）
    Console.WriteLine($"UDP 收到 {data.Length} 字节");
};
```

#### 3. SendAsync - 异步发送（推荐）

```csharp
// 发送 byte[] 完整数组
byte[] message = Encoding.UTF8.GetBytes("Hello Client!");
bool success = await server.SendAsync(socket, message);

// 发送 byte[] 指定范围
bool success = await server.SendAsync(socket, message, offset: 0, count: 10);

// 发送 ReadOnlyMemory<byte>
ReadOnlyMemory<byte> memory = new byte[] { 1, 2, 3, 4 };
bool success = await server.SendAsync(socket, memory);

// 带流控的批量发送
foreach (var data in largeDataSet)
{
    // 自动限制最多 16 个待发送操作（可配置）
    await server.SendAsync(socket, data);
}
```

#### 4. Send - 同步发送（阻塞）

```csharp
// 用于需要流控的场景，如大文件传输
byte[] fileData = File.ReadAllBytes("large.dat");

// 同步发送，会阻塞直到全部发送完成
bool success = server.Send(socket, fileData, 0, fileData.Length);

if (!success)
{
    Console.WriteLine("发送失败");
}
```

#### 5. SendTlsAsync / SendTls - TLS 发送

```csharp
// 仅在启用 TLS 时使用

// 异步发送（推荐）
byte[] data = Encoding.UTF8.GetBytes("Secure Message");
bool success = await server.SendTlsAsync(socket, data);

// 带取消令牌
var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
bool success = await server.SendTlsAsync(socket, data, cts.Token);

// 同步发送
bool success = server.SendTls(socket, data);
```

#### 6. Close - 关闭连接

```csharp
// 关闭单个连接（线程安全）
bool closed = server.Close(socket);

if (closed)
{
    Console.WriteLine("连接已关闭");
}
else
{
    Console.WriteLine("连接不存在或已关闭");
}

// 在超时后关闭
_ = Task.Run(async () =>
{
    await Task.Delay(TimeSpan.FromMinutes(5));
    server.Close(idleSocket);
});
```

#### 7. CloseAll - 关闭所有连接

```csharp
// 服务器关闭时清理所有连接
server.CloseAll();

// 或在紧急情况下
if (emergencyShutdown)
{
    server.CloseAll();
    server.Dispose();
}
```

#### 8. Dispose - 释放资源

```csharp
// 使用 using 语句（推荐）
using (var server = new IocpSocketServer())
{
    server.StartTcp(IPAddress.Any, 8080);
    // ... 使用服务器
} // 自动调用 Dispose

// 或手动调用
server.Dispose();
```

---

### 完整示例：功能齐全的 TCP 服务器

```csharp
using Shineway.Net;
using System.Net;
using System.Text;
using System.Collections.Concurrent;

public class ChatServer
{
    private readonly IocpSocketServer _server;
    private readonly ConcurrentDictionary<Socket, ClientInfo> _clients = new();

    public ChatServer()
    {
        var options = new IocpServerOptions
        {
            BufferSize = 8192,
            MaxConnections = 1000,
            EnableMetrics = true,
            FrameParserMode = FrameParserMode.LengthPrefixed, // 粘包处理
            MaxPendingSends = 16
        };

        _server = new IocpSocketServer(options);
        SetupEventHandlers();
    }

    private void SetupEventHandlers()
    {
        _server.OnClientConnected = socket =>
        {
            var info = new ClientInfo
            {
                Socket = socket,
                ConnectedTime = DateTime.Now,
                EndPoint = socket.RemoteEndPoint?.ToString() ?? "Unknown"
            };
            
            _clients[socket] = info;
            Console.WriteLine($"[{info.EndPoint}] 已连接，当前在线: {_clients.Count}");
            
            // 发送欢迎消息
            SendMessage(socket, "欢迎来到聊天室！");
        };

        _server.OnClientDisconnected = socket =>
        {
            if (_clients.TryRemove(socket, out var info))
            {
                Console.WriteLine($"[{info.EndPoint}] 已断开，在线: {_clients.Count}");
            }
        };

        _server.OnReceived = (socket, data) =>
        {
            if (_clients.TryGetValue(socket, out var info))
            {
                var message = Encoding.UTF8.GetString(data.Span);
                Console.WriteLine($"[{info.EndPoint}] 说: {message}");
                
                // 广播给所有客户端
                BroadcastMessage($"[{info.EndPoint}]: {message}", except: socket);
            }
        };

        _server.OnError = (socket, ex) =>
        {
            if (ex is not (ObjectDisposedException or SocketException))
            {
                Console.WriteLine($"错误: {ex.Message}");
            }
        };
    }

    public void Start(int port)
    {
        _server.StartTcp(IPAddress.Any, port);
        Console.WriteLine($"聊天服务器启动在端口 {port}");
        
        // 启动性能监控
        _ = MonitorPerformanceAsync();
    }

    private async Task MonitorPerformanceAsync()
    {
        while (true)
        {
            await Task.Delay(TimeSpan.FromSeconds(10));
            
            var metrics = _server.Metrics;
            Console.WriteLine($"\n[性能] 连接: {metrics.ActiveConnections}, " +
                            $"收发: {FormatBytes(metrics.TotalBytesReceived)}/{FormatBytes(metrics.TotalBytesSent)}, " +
                            $"错误: {metrics.TotalErrors}");
        }
    }

    private void SendMessage(Socket socket, string message)
    {
        // 使用长度前缀协议
        var payload = Encoding.UTF8.GetBytes(message);
        var packet = new byte[4 + payload.Length];
        
        // 小端序长度前缀
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(0, 4), payload.Length);
        
        Buffer.BlockCopy(payload, 0, packet, 4, payload.Length);
        
        _ = _server.SendAsync(socket, packet);
    }

    private void BroadcastMessage(string message, Socket? except = null)
    {
        var payload = Encoding.UTF8.GetBytes(message);
        var packet = new byte[4 + payload.Length];
        
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(0, 4), payload.Length);
        
        Buffer.BlockCopy(payload, 0, packet, 4, payload.Length);
        
        foreach (var client in _clients.Keys)
        {
            if (client != except)
            {
                _ = _server.SendAsync(client, packet);
            }
        }
    }

    private static string FormatBytes(long bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB" };
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len /= 1024;
        }
        return $"{len:0.##} {sizes[order]}";
    }

    public void Stop()
    {
        _server.CloseAll();
        _server.Dispose();
    }
}

// 客户端信息
public class ClientInfo
{
    public Socket Socket { get; set; }
    public DateTime ConnectedTime { get; set; }
    public string EndPoint { get; set; }
}

// 使用示例
class Program
{
    static async Task Main()
    {
        var server = new ChatServer();
        server.Start(8080);
        
        Console.WriteLine("按任意键停止服务器...");
        Console.ReadKey();
        
        server.Stop();
    }
}
```

---

## IOCP Socket Client 完整指南

### 构造函数

```csharp
// 使用选项对象（推荐）
var options = new IocpClientOptions
{
    BufferSize = 8192,                      // 缓冲区大小
    MaxPendingSends = 16,                   // 最大待发送数
    EnableTls = false,                      // 是否启用 TLS
    EnableMetrics = true,                   // 启用性能监控
    FrameParserMode = FrameParserMode.None, // 粘包处理
    PreallocatedSaeaCount = 2               // 预分配 SAEA 数量
};

using var client = new IocpSocketClient(options);

// 或使用默认选项
using var client = new IocpSocketClient();
```

---

### 属性

#### IsConnected - 连接状态

```csharp
if (client.IsConnected)
{
    Console.WriteLine("已连接到服务器");
}
else
{
    Console.WriteLine("未连接");
}
```

#### Metrics - 性能指标

```csharp
var metrics = client.Metrics;
Console.WriteLine($"接收: {metrics.TotalBytesReceived} 字节");
Console.WriteLine($"发送: {metrics.TotalBytesSent} 字节");
Console.WriteLine($"错误: {metrics.TotalErrors}");
```

#### RemoteEndPoint / LocalEndPoint

```csharp
var remoteEp = client.RemoteEndPoint;
var localEp = client.LocalEndPoint;

Console.WriteLine($"服务器: {remoteEp}");
Console.WriteLine($"本地: {localEp}");
```

---

### 事件

#### OnConnected - 连接成功

```csharp
client.OnConnected = () =>
{
    Console.WriteLine("已连接到服务器");
    
    // 可以在这里发送初始化数据
    _ = client.SendAsync(Encoding.UTF8.GetBytes("HELLO"));
};
```

#### OnDisconnected - 连接断开

```csharp
client.OnDisconnected = () =>
{
    Console.WriteLine("与服务器断开连接");
    
    // 可以在这里实现重连逻辑
    _ = ReconnectAsync();
};
```

#### OnReceived - 接收数据

```csharp
client.OnReceived = data =>
{
    var message = Encoding.UTF8.GetString(data.Span);
    Console.WriteLine($"收到: {message}");
    
    // 处理数据
    ProcessMessage(message);
};
```

#### OnError - 错误处理

```csharp
client.OnError = exception =>
{
    if (exception is SocketException se)
    {
        Console.WriteLine($"Socket 错误: {se.SocketErrorCode}");
    }
    else
    {
        Console.WriteLine($"错误: {exception.Message}");
    }
};
```

---

### 方法

#### 1. ConnectAsync - 异步连接（推荐）

```csharp
// 基本用法
bool success = await client.ConnectAsync("localhost", 8080);

if (success)
{
    Console.WriteLine("连接成功");
}

// 带取消令牌
var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
bool success = await client.ConnectAsync("example.com", 8080, cts.Token);

// 处理连接失败
if (!success)
{
    Console.WriteLine("连接失败");
    return;
}
```

#### 2. Connect - 同步连接

```csharp
// 阻塞直到连接成功或失败
bool success = client.Connect("localhost", 8080);

if (!success)
{
    Console.WriteLine("连接失败");
}
```

#### 按帧接收至调用方缓冲区

使用 `ConnectForLengthPrefixedReceiveAsync` 建立主动接收连接，再逐次等待 `ReceiveLengthPrefixedAsync`。此模式按四字节小端长度前缀读取，包体直接写入传入的 `Memory<byte>`。长度上限由 `FrameParserMaxMessageSize` 和传入内存的长度共同决定。

```csharp
const int maxPayload = 8192;
using var client = new IocpSocketClient(new IocpClientOptions
{
    FrameParserMaxMessageSize = maxPayload
});
if (!await client.ConnectForLengthPrefixedReceiveAsync(host, port, cancellationToken))
    return;

byte[] buffer = System.Buffers.ArrayPool<byte>.Shared.Rent(maxPayload);
try
{
    Memory<byte> payload = buffer.AsMemory(0, maxPayload);
    while (await client.ReceiveLengthPrefixedAsync(payload, cancellationToken) is int count)
        await ProcessFrameAsync(payload[..count], cancellationToken);
}
finally
{
    System.Buffers.ArrayPool<byte>.Shared.Return(buffer);
}
```

- 每条连接同一时刻只接受一次读取。返回 `null` 表示对端在帧边界关闭，返回 `0` 表示收到空帧。
- 截断的帧、非法长度和超过缓冲区容量的帧会关闭连接并抛出异常。读取开始后的取消也会关闭该连接。
- 缓冲区始终由调用方管理。下游若借用这段内存，等下游使用完成后再开始下一次读取或归还缓冲区。
- 主动接收模式通过上述新连接方法启用。现有 `ConnectAsync` 和 `Connect` 使用 `OnReceived` 回调，回调中的数据只在同步回调期间借用。

#### 3. SendAsync - 异步发送（推荐）

```csharp
// 发送 byte[] 完整数组
byte[] data = Encoding.UTF8.GetBytes("Hello!");
bool success = await client.SendAsync(data);

// 发送 byte[] 指定范围
bool success = await client.SendAsync(data, offset: 0, count: 5);

// 带取消令牌
var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
bool success = await client.SendAsync(data, 0, data.Length, cts.Token);

// 处理发送失败
if (!success)
{
    Console.WriteLine("发送失败，可能已断开连接");
}
```

#### 4. Send - 同步发送

```csharp
// 发送完整数组
byte[] data = Encoding.UTF8.GetBytes("Message");
bool success = client.Send(data);

// 发送指定范围
bool success = client.Send(data, offset: 0, count: data.Length);

// 阻塞发送，适用于简单场景
if (!client.Send(data))
{
    Console.WriteLine("发送失败");
}
```

#### 5. SendZeroCopy - 零拷贝发送（高性能）

```csharp
// ⚠️ 注意：
// 1. 仅支持非 TLS 模式
// 2. 必须保证 data 在发送完成前不被修改
// 3. 不受流控限制，需要调用者自行控制

byte[] buffer = GetSharedBuffer(); // 获取共享缓冲区
PrepareData(buffer, 0, 1024);

// 零拷贝发送（直接使用缓冲区，不创建副本）
bool success = client.SendZeroCopy(buffer, offset: 0, count: 1024);

// ⚠️ 警告：在发送完成前不要修改 buffer！
```

#### 6. SendLengthPrefixedAsync - 发送长度前缀消息

```csharp
// 自动添加 4 字节小端序长度前缀
byte[] payload = Encoding.UTF8.GetBytes("Message Content");
bool success = await client.SendLengthPrefixedAsync(payload);

// 服务器端会收到: [4字节长度] + [payload]
```

#### 7. SendDelimitedAsync - 发送分隔符消息

```csharp
// 默认使用 '\n' 分隔符
byte[] payload = Encoding.UTF8.GetBytes("Line 1");
bool success = await client.SendDelimitedAsync(payload);

// 使用自定义分隔符
bool success = await client.SendDelimitedAsync(payload, delimiter: (byte)'|');

// 服务器端会收到: [payload] + [分隔符]
```

#### 8. Disconnect - 断开连接

```csharp
// 主动断开
client.Disconnect();

// 在超时后断开
_ = Task.Run(async () =>
{
    await Task.Delay(TimeSpan.FromMinutes(5));
    if (client.IsConnected)
    {
        client.Disconnect();
    }
});
```

#### 9. Dispose - 释放资源

```csharp
// 使用 using 语句（推荐）
using (var client = new IocpSocketClient())
{
    await client.ConnectAsync("localhost", 8080);
    // ... 使用客户端
} // 自动调用 Dispose

// 或手动调用
client.Dispose();
```

---

### 完整示例：功能齐全的 TCP 客户端

```csharp
using Shineway.Net;
using System.Text;

public class ChatClient
{
    private readonly IocpSocketClient _client;
    private readonly string _nickname;
    private CancellationTokenSource? _cts;

    public ChatClient(string nickname)
    {
        _nickname = nickname;
        
        var options = new IocpClientOptions
        {
            BufferSize = 8192,
            EnableMetrics = true,
            FrameParserMode = FrameParserMode.LengthPrefixed,
            MaxPendingSends = 16
        };

        _client = new IocpSocketClient(options);
        SetupEventHandlers();
    }

    private void SetupEventHandlers()
    {
        _client.OnConnected = () =>
        {
            Console.WriteLine("✅ 已连接到服务器");
            
            // 发送昵称
            _ = SendMessageAsync($"我是 {_nickname}");
        };

        _client.OnDisconnected = () =>
        {
            Console.WriteLine("❌ 与服务器断开连接");
            
            // 尝试重连
            _ = ReconnectAsync();
        };

        _client.OnReceived = data =>
        {
            var message = Encoding.UTF8.GetString(data.Span);
            Console.WriteLine($"💬 {message}");
        };

        _client.OnError = ex =>
        {
            if (ex is not ObjectDisposedException)
            {
                Console.WriteLine($"⚠️  错误: {ex.Message}");
            }
        };
    }

    public async Task<bool> ConnectAsync(string host, int port)
    {
        _cts = new CancellationTokenSource();
        
        Console.WriteLine($"正在连接 {host}:{port}...");
        
        bool success = await _client.ConnectAsync(host, port, _cts.Token);
        
        if (!success)
        {
            Console.WriteLine("连接失败");
        }
        
        return success;
    }

    private async Task ReconnectAsync()
    {
        for (int i = 1; i <= 5; i++)
        {
            Console.WriteLine($"尝试重连 ({i}/5)...");
            await Task.Delay(TimeSpan.FromSeconds(i * 2));
            
            // 这里需要保存原始的 host 和 port
            // 简化示例，实际使用时应保存连接参数
            if (await ConnectAsync("localhost", 8080))
            {
                Console.WriteLine("重连成功");
                return;
            }
        }
        
        Console.WriteLine("重连失败，放弃");
    }

    public async Task SendMessageAsync(string message)
    {
        if (!_client.IsConnected)
        {
            Console.WriteLine("未连接到服务器");
            return;
        }

        var payload = Encoding.UTF8.GetBytes(message);
        bool success = await _client.SendLengthPrefixedAsync(payload);

        if (!success)
        {
            Console.WriteLine("发送失败");
        }
    }

    public async Task RunAsync()
    {
        Console.WriteLine("输入消息（输入 'quit' 退出）:");
        
        while (_client.IsConnected)
        {
            var input = Console.ReadLine();
            
            if (string.IsNullOrEmpty(input))
                continue;
            
            if (input.Equals("quit", StringComparison.OrdinalIgnoreCase))
            {
                break;
            }

            if (input.Equals("stats", StringComparison.OrdinalIgnoreCase))
            {
                ShowStats();
                continue;
            }

            await SendMessageAsync(input);
        }
    }

    private void ShowStats()
    {
        var metrics = _client.Metrics;
        Console.WriteLine("\n📊 统计信息:");
        Console.WriteLine($"  接收: {FormatBytes(metrics.TotalBytesReceived)}");
        Console.WriteLine($"  发送: {FormatBytes(metrics.TotalBytesSent)}");
        Console.WriteLine($"  消息: 收 {metrics.TotalMessagesReceived}, 发 {metrics.TotalMessagesSent}");
        Console.WriteLine($"  错误: {metrics.TotalErrors}");
        Console.WriteLine($"  运行时间: {metrics.Uptime}\n");
    }

    private static string FormatBytes(long bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB" };
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len /= 1024;
        }
        return $"{len:0.##} {sizes[order]}";
    }

    public void Disconnect()
    {
        _cts?.Cancel();
        _client.Disconnect();
        _client.Dispose();
    }
}

// 使用示例
class Program
{
    static async Task Main()
    {
        Console.Write("请输入昵称: ");
        var nickname = Console.ReadLine() ?? "匿名";

        var client = new ChatClient(nickname);
        
        if (await client.ConnectAsync("localhost", 8080))
        {
            await client.RunAsync();
        }
        
        client.Disconnect();
        Console.WriteLine("再见！");
    }
}
```

---

## 高级功能

### 1. TLS/SSL 加密

#### 服务器端

```csharp
using System.Security.Cryptography.X509Certificates;

// 加载证书
var cert = new X509Certificate2("server.pfx", "password");

var options = new IocpServerOptions
{
    EnableTls = true,
    ServerCertificate = cert
};

var server = new IocpSocketServer(options);

// 使用 TLS 发送
server.OnReceived = async (socket, data) =>
{
    var response = Encoding.UTF8.GetBytes("Secure Response");
    await server.SendTlsAsync(socket, response);
};

server.StartTcp(IPAddress.Any, 443);
```

#### 客户端

```csharp
var options = new IocpClientOptions
{
    EnableTls = true,
    AcceptAllCertificates = true, // 仅用于测试！生产环境请验证证书
    // 或使用自定义验证
    ServerCertificateValidationCallback = (sender, cert, chain, errors) =>
    {
        // 自定义证书验证逻辑
        return true; // 接受证书
    }
};

var client = new IocpSocketClient(options);
await client.ConnectAsync("example.com", 443);
```

### 2. 粘包处理

#### 长度前缀模式

协议固定为“4 字节小端序长度 + 消息体”，与操作系统及处理器架构无关。旧版本手动构造大端序长度前缀的调用方需要同步更新。

```csharp
var options = new IocpServerOptions
{
    FrameParserMode = FrameParserMode.LengthPrefixed,
    FrameParserInitialCapacity = 4096,
    FrameParserMaxMessageSize = 10 * 1024 * 1024 // 10MB
};

var server = new IocpSocketServer(options);

// OnReceived 会收到完整的消息（已去除长度前缀）
server.OnReceived = (socket, data) =>
{
    // data 是完整消息，不包含 4 字节长度前缀
    var message = Encoding.UTF8.GetString(data.Span);
    Console.WriteLine($"完整消息: {message}");
};
```

#### 分隔符模式

`FrameParserMaxMessageSize` 同样限制分隔符模式的消息体大小（不包含分隔符）；完整或未完成的消息超过上限时，解析报错并关闭连接。

```csharp
var options = new IocpServerOptions
{
    FrameParserMode = FrameParserMode.Delimiter,
    FrameParserDelimiter = new byte[] { (byte)'\n' },
    FrameParserInitialCapacity = 4096
};

var server = new IocpSocketServer(options);

// OnReceived 会收到每一行（不包含换行符）
server.OnReceived = (socket, data) =>
{
    var line = Encoding.UTF8.GetString(data.Span);
    Console.WriteLine($"收到一行: {line}");
};
```

#### 自定义解析器

```csharp
public class MyFrameParser : IFrameParser
{
    private readonly List<byte> _buffer = new();

    public void Append(byte[] buffer, int offset, int count)
    {
        for (int i = 0; i < count; i++)
        {
            _buffer.Add(buffer[offset + i]);
        }
    }

    public bool TryReadFrame(out ReadOnlyMemory<byte> frame)
    {
        // 自定义解析逻辑
        // 例如：查找特定的帧头和帧尾
        frame = default;
        
        // ... 实现解析逻辑 ...
        
        return false; // 或 true 如果找到完整帧
    }

    public void Dispose()
    {
        _buffer.Clear();
    }
}

// 使用自定义解析器
var options = new IocpServerOptions
{
    FrameParserFactory = socket => new MyFrameParser()
};

var server = new IocpSocketServer(options);
```

### 3. 性能监控

```csharp
// 启动监控任务
async Task MonitorAsync(IocpSocketServer server)
{
    while (true)
    {
        await Task.Delay(TimeSpan.FromSeconds(5));
        
        var snapshot = server.Metrics.GetSnapshot();
        
        Console.WriteLine($"""
            ╔══════════════════════════════════════╗
            ║         性能监控                      ║
            ╠══════════════════════════════════════╣
            ║ 活动连接: {snapshot.ActiveConnections,20} ║
            ║ 总连接数: {snapshot.TotalConnectionsAccepted,20} ║
            ║ 总断开数: {snapshot.TotalConnectionsClosed,20} ║
            ║ 接收流量: {FormatBytes(snapshot.TotalBytesReceived),20} ║
            ║ 发送流量: {FormatBytes(snapshot.TotalBytesSent),20} ║
            ║ 接收速率: {FormatBytes((long)snapshot.AverageReceiveBytesPerSecond),16}/s ║
            ║ 发送速率: {FormatBytes((long)snapshot.AverageSendBytesPerSecond),16}/s ║
            ║ 错误数量: {snapshot.TotalErrors,20} ║
            ║ 运行时间: {snapshot.Uptime,20:g} ║
            ╚══════════════════════════════════════╝
            """);
    }
}
```

### 4. UDP 服务器

```csharp
using var server = new IocpSocketServer();

server.OnReceived = (socket, data) =>
{
    // socket 是 UDP Socket（不是客户端 Socket）
    Console.WriteLine($"UDP 收到 {data.Length} 字节");
    
    // 注意：UDP 模式下无法直接回复
    // 需要使用 Socket.SendTo
};

server.StartUdp(IPAddress.Any, 9090, prepostReceives: 4);
```

---

## 最佳实践

### 1. 资源管理

```csharp
// ✅ 推荐：使用 using 语句
using var server = new IocpSocketServer();
server.StartTcp(IPAddress.Any, 8080);
// 自动释放资源

// ✅ 推荐：使用 try-finally
var server = new IocpSocketServer();
try
{
    server.StartTcp(IPAddress.Any, 8080);
    // ... 使用服务器
}
finally
{
    server.Dispose();
}

// ❌ 不推荐：忘记释放
var server = new IocpSocketServer();
server.StartTcp(IPAddress.Any, 8080);
// 内存泄漏！
```

### 2. 异常处理

```csharp
// ✅ 推荐：过滤无害异常
server.OnError = (socket, ex) =>
{
    if (ex is ObjectDisposedException) return; // 正常清理
    
    if (ex is SocketException se)
    {
        if (se.SocketErrorCode == SocketError.ConnectionReset)
            return; // 客户端正常断开
    }
    
    // 记录真正的错误
    _logger.LogError(ex, "Socket error");
};

// ❌ 不推荐：忽略所有异常
server.OnError = (socket, ex) => { }; // 可能掩盖真正的问题
```

### 3. 发送大量数据

```csharp
// ✅ 推荐：使用 SendAsync with 流控
foreach (var chunk in largeData)
{
    // 自动限制待发送队列，防止内存爆炸
    await server.SendAsync(socket, chunk);
}

// ❌ 不推荐：使用零拷贝发送大量数据
foreach (var chunk in largeData)
{
    // 无流控，可能导致内存和线程堆积
    server.SendZeroCopy(socket, chunk, 0, chunk.Length);
}
```

### 4. 连接管理

```csharp
// ✅ 推荐：使用 ConcurrentDictionary 管理连接
private readonly ConcurrentDictionary<Socket, ClientInfo> _clients = new();

server.OnClientConnected = socket =>
{
    _clients[socket] = new ClientInfo { Socket = socket };
};

server.OnClientDisconnected = socket =>
{
    _clients.TryRemove(socket, out _);
};

// ✅ 推荐：实现心跳机制
private async Task HeartbeatCheckAsync()
{
    while (true)
    {
        await Task.Delay(TimeSpan.FromSeconds(30));
        
        var now = DateTime.Now;
        foreach (var (socket, info) in _clients)
        {
            if (now - info.LastActivityTime > TimeSpan.FromMinutes(2))
            {
                server.Close(socket); // 关闭空闲连接
            }
        }
    }
}
```

### 5. 性能优化

```csharp
// ✅ 推荐：合理配置缓冲区大小
var options = new IocpServerOptions
{
    BufferSize = 65536, // 64KB，适合大文件传输
    // BufferSize = 8192, // 8KB，适合小消息场景
    PreallocatedSaeaCount = 100, // 预分配，减少运行时分配
    MaxPendingSends = 16 // 适中的流控限制
};

// ✅ 推荐：使用 Span/Memory 避免拷贝
server.OnReceived = (socket, data) =>
{
    // data 是 ReadOnlyMemory<byte>，零拷贝
    var span = data.Span;
    
    // 直接处理 Span，不要转换为数组
    ProcessDataSpan(span);
};

// ❌ 不推荐：不必要的拷贝
server.OnReceived = (socket, data) =>
{
    var array = data.ToArray(); // 不必要的拷贝
    ProcessDataArray(array);
};
```

---

## 常见问题

### Q1: 如何实现断线重连？

```csharp
private async Task ReconnectLoopAsync(IocpSocketClient client, string host, int port)
{
    int retryCount = 0;
    int maxRetries = 10;
    
    while (retryCount < maxRetries)
    {
        try
        {
            if (await client.ConnectAsync(host, port))
            {
                Console.WriteLine("重连成功");
                return;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"重连失败: {ex.Message}");
        }
        
        retryCount++;
        var delay = TimeSpan.FromSeconds(Math.Min(30, Math.Pow(2, retryCount)));
        Console.WriteLine($"等待 {delay.TotalSeconds}秒 后重试...");
        await Task.Delay(delay);
    }
    
    Console.WriteLine("达到最大重试次数，放弃重连");
}
```

### Q2: 如何限制连接数？

```csharp
private readonly SemaphoreSlim _connectionLimiter = new(1000, 1000); // 最多 1000 连接

server.OnClientConnected = async socket =>
{
    if (!await _connectionLimiter.WaitAsync(0))
    {
        // 连接数已满，拒绝连接
        server.Close(socket);
        return;
    }
    
    // 处理连接
    _clients[socket] = new ClientInfo();
};

server.OnClientDisconnected = socket =>
{
    _clients.TryRemove(socket, out _);
    _connectionLimiter.Release();
};
```

### Q3: 如何实现请求-响应模式？

```csharp
// 客户端
private readonly ConcurrentDictionary<int, TaskCompletionSource<byte[]>> _pendingRequests = new();
private int _requestId = 0;

public async Task<byte[]> SendRequestAsync(byte[] request, TimeSpan timeout)
{
    int requestId = Interlocked.Increment(ref _requestId);
    var tcs = new TaskCompletionSource<byte[]>();
    _pendingRequests[requestId] = tcs;
    
    // 发送：[4字节 RequestId] + [请求数据]
    var packet = new byte[4 + request.Length];
    System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(0, 4), requestId);
    request.CopyTo(packet, 4);
    
    await _client.SendAsync(packet);
    
    // 等待响应或超时
    using var cts = new CancellationTokenSource(timeout);
    cts.Token.Register(() => tcs.TrySetCanceled());
    
    try
    {
        return await tcs.Task;
    }
    finally
    {
        _pendingRequests.TryRemove(requestId, out _);
    }
}

// 处理响应
_client.OnReceived = data =>
{
    if (data.Length < 4) return;
    
    int requestId = System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(data.Slice(0, 4).Span);
    var responseData = data.Slice(4).ToArray();
    
    if (_pendingRequests.TryRemove(requestId, out var tcs))
    {
        tcs.TrySetResult(responseData);
    }
};
```

### Q4: 如何实现广播？

```csharp
public async Task BroadcastAsync(byte[] message, Socket? except = null)
{
    var tasks = new List<Task>();
    
    foreach (var socket in _clients.Keys)
    {
        if (socket != except)
        {
            tasks.Add(_server.SendAsync(socket, message));
        }
    }
    
    await Task.WhenAll(tasks);
}

// 使用
await BroadcastAsync(Encoding.UTF8.GetBytes("服务器公告"), except: senderSocket);
```

### Q5: 如何处理半包和粘包？

```csharp
// 方案 1：使用内置的长度前缀模式
var options = new IocpServerOptions
{
    FrameParserMode = FrameParserMode.LengthPrefixed
};

// 方案 2：使用分隔符模式
var options = new IocpServerOptions
{
    FrameParserMode = FrameParserMode.Delimiter,
    FrameParserDelimiter = new byte[] { 0xFF, 0xFF } // 自定义分隔符
};

// 方案 3：自定义解析器（参见"高级功能"章节）
```

---

## 附录

### A. IocpServerOptions 完整配置

```csharp
public sealed class IocpServerOptions
{
    public int BufferSize { get; set; } = 65536;               // 缓冲区大小
    public int MaxConnections { get; set; } = int.MaxValue;    // 最大连接数
    public bool EnableTls { get; set; } = false;               // 启用 TLS
    public TimeSpan TlsHandshakeTimeout { get; set; } = TimeSpan.FromSeconds(15); // 握手超时
    public X509Certificate2? ServerCertificate { get; set; }   // TLS 证书
    public int PreallocatedSaeaCount { get; set; } = 0;        // 预分配 SAEA
    public bool EnableMetrics { get; set; } = true;            // 启用监控
    public FrameParserMode FrameParserMode { get; set; }       // 粘包模式
    public Func<Socket, IFrameParser?>? FrameParserFactory     // 自定义解析器
    public int FrameParserInitialCapacity { get; set; } = 4096; // 解析器缓冲
    public int FrameParserMaxMessageSize { get; set; } = 10 * 1024 * 1024; // 最大消息体，适用于两种内置解析模式
    public byte[]? FrameParserDelimiter { get; set; }          // 分隔符
    public int MaxPendingSends { get; set; } = 16;             // 流控限制
}
```

### B. IocpClientOptions 完整配置

```csharp
public sealed class IocpClientOptions
{
    public int BufferSize { get; set; } = 8192;                // 缓冲区大小
    public int MaxPendingSends { get; set; } = 16;             // 流控限制
    public bool EnableTls { get; set; } = false;               // 启用 TLS
    public TimeSpan TlsHandshakeTimeout { get; set; } = TimeSpan.FromSeconds(15); // 握手超时
    public X509Certificate2[]? ClientCertificates { get; set; } // 客户端证书
    public bool CheckCertificateRevocation { get; set; } = false; // 检查吊销
    public bool AcceptAllCertificates { get; set; } = false;   // 接受所有证书
    public RemoteCertificateValidationCallback? ServerCertificateValidationCallback; // 证书验证
    public int PreallocatedSaeaCount { get; set; } = 2;        // 预分配 SAEA
    public bool EnableMetrics { get; set; } = true;            // 启用监控
    public FrameParserMode FrameParserMode { get; set; }       // 粘包模式
    public int FrameParserInitialCapacity { get; set; } = 4096; // 解析器缓冲
    public int FrameParserMaxMessageSize { get; set; } = 10 * 1024 * 1024; // 最大消息体，适用于两种内置解析模式
    public byte[]? FrameParserDelimiter { get; set; }          // 分隔符
}
```

---

## 更新日志

- **2024-01**: 初始版本
  - 完整的 API 文档
  - 所有公共方法的使用示例
  - 最佳实践指南
  - 常见问题解答

---

**文档版本**: 1.0  
**最后更新**: 2024

如有问题或建议，请提交 Issue 或 Pull Request。
