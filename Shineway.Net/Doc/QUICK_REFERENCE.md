# IocpSocketServer & IocpSocketClient 快速参考

## 📖 IocpSocketServer 快速参考

### 创建服务器

```csharp
// 基本创建
using var server = new IocpSocketServer();

// 高级配置
var options = new IocpServerOptions
{
    BufferSize = 65536,                     // 缓冲区 64KB
    MaxConnections = 10000,                 // 最大连接数
    EnableTls = false,                      // TLS 加密
    FrameParserMode = FrameParserMode.LengthPrefixed, // 粘包处理
    MaxPendingSends = 16                    // 发送流控
};
using var server = new IocpSocketServer(options);
```

### 事件处理

```csharp
// 连接事件
server.OnClientConnected = socket => Console.WriteLine($"连接: {socket.RemoteEndPoint}");
server.OnClientDisconnected = socket => Console.WriteLine("断开连接");

// 数据接收
server.OnReceived = (socket, data) =>
{
    var text = Encoding.UTF8.GetString(data.Span);
    Console.WriteLine($"收到: {text}");
};

// 错误处理
server.OnError = (socket, ex) =>
{
    if (ex is not (ObjectDisposedException or SocketException))
        Console.WriteLine($"错误: {ex.Message}");
};
```

### 启动服务器

```csharp
// TCP 服务器
server.StartTcp(IPAddress.Any, 8080);
server.StartTcp(IPAddress.Any, 8080, backlog: 200);

// UDP 服务器
server.StartUdp(IPAddress.Any, 9090);
server.StartUdp(IPAddress.Any, 9090, prepostReceives: 8);
```

### 发送数据

```csharp
// 异步发送（推荐）
await server.SendAsync(socket, data);
await server.SendAsync(socket, data, offset, count);
await server.SendAsync(socket, readOnlyMemory);

// 同步发送
server.Send(socket, data, offset, count);

// TLS 发送
await server.SendTlsAsync(socket, data);
await server.SendTlsAsync(socket, data, cancellationToken);
```

### 连接管理

```csharp
// 关闭单个连接
bool closed = server.Close(socket);

// 关闭所有连接
server.CloseAll();

// 获取连接数
int count = server.ConnectionCount;
```

### 性能监控

```csharp
var metrics = server.Metrics;
Console.WriteLine($"活动连接: {metrics.ActiveConnections}");
Console.WriteLine($"总接收: {metrics.TotalBytesReceived} 字节");
Console.WriteLine($"总发送: {metrics.TotalBytesSent} 字节");
Console.WriteLine($"错误数: {metrics.TotalErrors}");
Console.WriteLine($"运行时间: {metrics.Uptime}");
```

---

## 📖 IocpSocketClient 快速参考

### 创建客户端

```csharp
// 基本创建
using var client = new IocpSocketClient();

// 高级配置
var options = new IocpClientOptions
{
    BufferSize = 8192,                      // 缓冲区 8KB
    MaxPendingSends = 16,                   // 发送流控
    EnableTls = false,                      // TLS 加密
    FrameParserMode = FrameParserMode.None, // 粘包处理
    EnableMetrics = true                    // 性能监控
};
using var client = new IocpSocketClient(options);
```

### 事件处理

```csharp
// 连接事件
client.OnConnected = () => Console.WriteLine("已连接");
client.OnDisconnected = () => Console.WriteLine("已断开");

// 数据接收
client.OnReceived = data =>
{
    var text = Encoding.UTF8.GetString(data.Span);
    Console.WriteLine($"收到: {text}");
};

// 错误处理
client.OnError = ex => Console.WriteLine($"错误: {ex.Message}");
```

### 连接服务器

```csharp
// 异步连接（推荐）
bool success = await client.ConnectAsync("localhost", 8080);
bool success = await client.ConnectAsync("example.com", 8080, cancellationToken);

// 同步连接
bool success = client.Connect("localhost", 8080);

// 检查连接状态
if (client.IsConnected)
{
    Console.WriteLine("已连接");
}
```

### 发送数据

```csharp
// 异步发送（推荐）
await client.SendAsync(data);
await client.SendAsync(data, offset, count);
await client.SendAsync(data, cancellationToken);

// 同步发送
client.Send(data);
client.Send(data, offset, count);

// 零拷贝发送（高性能，仅非 TLS）
client.SendZeroCopy(data, offset, count);

// 协议辅助方法
await client.SendLengthPrefixedAsync(payload); // 添加 4 字节小端序长度前缀
await client.SendDelimitedAsync(payload);      // 添加分隔符
await client.SendDelimitedAsync(payload, delimiter: (byte)'|');
```

### 断开连接

```csharp
// 主动断开
client.Disconnect();

// 自动释放（推荐使用 using）
client.Dispose();
```

### 性能监控

```csharp
var metrics = client.Metrics;
Console.WriteLine($"接收: {metrics.TotalBytesReceived} 字节");
Console.WriteLine($"发送: {metrics.TotalBytesSent} 字节");
Console.WriteLine($"错误: {metrics.TotalErrors}");
```

---

## 🔧 常用代码片段

### 1. 完整的 Echo 服务器

```csharp
using var server = new IocpSocketServer();
server.OnReceived = async (socket, data) => await server.SendAsync(socket, data.ToArray());
server.StartTcp(IPAddress.Any, 8080);
Console.ReadLine();
```

### 2. 完整的 Echo 客户端

```csharp
using var client = new IocpSocketClient();
client.OnReceived = data => Console.WriteLine($"收到: {Encoding.UTF8.GetString(data.Span)}");
await client.ConnectAsync("localhost", 8080);
await client.SendAsync(Encoding.UTF8.GetBytes("Hello!"));
Console.ReadLine();
```

### 3. 带连接管理的服务器

```csharp
var clients = new ConcurrentDictionary<Socket, ClientInfo>();

server.OnClientConnected = socket => clients[socket] = new ClientInfo();
server.OnClientDisconnected = socket => clients.TryRemove(socket, out _);
server.OnReceived = async (socket, data) =>
{
    // 广播给所有其他客户端
    foreach (var other in clients.Keys.Where(s => s != socket))
        await server.SendAsync(other, data.ToArray());
};
```

### 4. 带重连的客户端

```csharp
client.OnDisconnected = async () =>
{
    for (int i = 0; i < 5; i++)
    {
        await Task.Delay(TimeSpan.FromSeconds(2 * i));
        if (await client.ConnectAsync("localhost", 8080))
        {
            Console.WriteLine("重连成功");
            return;
        }
    }
};
```

### 5. 带粘包处理的服务器

```csharp
var options = new IocpServerOptions
{
    FrameParserMode = FrameParserMode.LengthPrefixed
};
var server = new IocpSocketServer(options);

server.OnReceived = (socket, data) =>
{
    // data 已经是完整的消息（去除了长度前缀）
    var message = Encoding.UTF8.GetString(data.Span);
    Console.WriteLine($"完整消息: {message}");
};
```

### 6. TLS 服务器

```csharp
var cert = new X509Certificate2("server.pfx", "password");
var options = new IocpServerOptions
{
    EnableTls = true,
    ServerCertificate = cert
};
var server = new IocpSocketServer(options);

server.OnReceived = async (socket, data) =>
{
    await server.SendTlsAsync(socket, responseData);
};
```

### 7. TLS 客户端

```csharp
var options = new IocpClientOptions
{
    EnableTls = true,
    AcceptAllCertificates = true // 仅测试用！
};
var client = new IocpSocketClient(options);
await client.ConnectAsync("secure-server.com", 443);
```

### 8. 性能监控

```csharp
_ = Task.Run(async () =>
{
    while (true)
    {
        await Task.Delay(TimeSpan.FromSeconds(5));
        var m = server.Metrics;
        Console.WriteLine($"连接: {m.ActiveConnections}, " +
                        $"收发: {m.TotalBytesReceived}/{m.TotalBytesSent}, " +
                        $"错误: {m.TotalErrors}");
    }
});
```

### 9. 流式发送大文件

```csharp
const int chunkSize = 65536; // 64KB
var fileData = File.ReadAllBytes("large.dat");

for (int i = 0; i < fileData.Length; i += chunkSize)
{
    int size = Math.Min(chunkSize, fileData.Length - i);
    // 自动流控，防止内存爆炸
    await server.SendAsync(socket, fileData, i, size);
}
```

### 10. 限制连接数

```csharp
var limiter = new SemaphoreSlim(1000, 1000);

server.OnClientConnected = async socket =>
{
    if (!await limiter.WaitAsync(0))
    {
        server.Close(socket); // 拒绝连接
        return;
    }
    clients[socket] = new ClientInfo();
};

server.OnClientDisconnected = socket =>
{
    clients.TryRemove(socket, out _);
    limiter.Release();
};
```

---

## ⚡ 性能提示

### ✅ 推荐做法

```csharp
// 使用 using 语句管理资源
using var server = new IocpSocketServer();

// 使用 SendAsync 而不是 Send
await server.SendAsync(socket, data);

// 处理 Span/Memory 避免拷贝
server.OnReceived = (socket, data) =>
{
    ProcessSpan(data.Span); // 零拷贝
};

// 预分配 SAEA 提升性能
var options = new IocpServerOptions
{
    PreallocatedSaeaCount = 100
};

// 合理配置缓冲区
var options = new IocpServerOptions
{
    BufferSize = 65536 // 大文件传输用 64KB
    // BufferSize = 8192 // 小消息用 8KB
};
```

### ❌ 避免的做法

```csharp
// 不要忘记释放资源
var server = new IocpSocketServer(); // 内存泄漏！

// 不要使用 ToArray 进行不必要的拷贝
server.OnReceived = (socket, data) =>
{
    var array = data.ToArray(); // 不必要的拷贝
};

// 不要在发送大量数据时不用流控
foreach (var chunk in hugeDataSet)
{
    server.SendZeroCopy(socket, chunk, 0, chunk.Length); // 可能内存爆炸
}

// 不要忽略所有异常
server.OnError = (s, ex) => { }; // 可能掩盖问题
```

---

## 🐛 故障排查

### 连接失败

```csharp
// 检查防火墙
// 检查端口是否被占用
// 检查 IP 地址是否正确

// 增加日志
client.OnError = ex => Console.WriteLine($"连接错误: {ex.Message}");
```

### 数据发送失败

```csharp
// 检查连接状态
if (!client.IsConnected)
{
    Console.WriteLine("未连接");
    await ReconnectAsync();
}

// 检查是否超过流控限制（默认 16）
var options = new IocpClientOptions
{
    MaxPendingSends = 32 // 增加限制
};
```

### 内存泄漏

```csharp
// 确保使用 using 或 Dispose
using var server = new IocpSocketServer();

// 确保清理客户端字典
server.OnClientDisconnected = socket =>
{
    _clients.TryRemove(socket, out _); // 清理引用
};
```

### 性能问题

```csharp
// 监控性能指标
var metrics = server.Metrics;
if (metrics.TotalErrors > 1000)
{
    Console.WriteLine("错误率过高！");
}

// 检查活动连接数
if (metrics.ActiveConnections > 5000)
{
    Console.WriteLine("连接数过多！");
}
```

---

## 📚 更多资源

- **完整文档**: 参见 `USAGE_GUIDE.md`
- **代码审查报告**: 参见 `CODE_REVIEW_REPORT.md`
- **示例项目**: 参见 `Test/` 和 `HttpServer/` 目录

---

**快速参考版本**: 1.0  
**适用于**: IocpSocketServer & IocpSocketClient v1.0+
