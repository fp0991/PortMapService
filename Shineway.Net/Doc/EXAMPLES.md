# IocpSocketServer & IocpSocketClient 实用示例集

## 📚 目录

1. [基础示例](#基础示例)
2. [聊天应用](#聊天应用)
3. [文件传输](#文件传输)
4. [RPC 调用](#rpc-调用)
5. [HTTP 服务器](#http-服务器)
6. [游戏服务器](#游戏服务器)
7. [心跳与重连](#心跳与重连)
8. [负载均衡](#负载均衡)

---

## 基础示例

### 示例 1：简单的 Echo 服务器和客户端

**服务器端**:
```csharp
using Shineway.Net;
using System.Net;
using System.Text;

var server = new IocpSocketServer();

server.OnClientConnected = socket =>
    Console.WriteLine($"客户端连接: {socket.RemoteEndPoint}");

server.OnReceived = async (socket, data) =>
{
    Console.WriteLine($"收到: {Encoding.UTF8.GetString(data.Span)}");
    await server.SendAsync(socket, data.ToArray());
};

server.StartTcp(IPAddress.Any, 8080);
Console.WriteLine("Echo 服务器运行在 8080 端口");
Console.ReadLine();
```

**客户端**:
```csharp
using Shineway.Net;
using System.Text;

var client = new IocpSocketClient();

client.OnReceived = data =>
    Console.WriteLine($"Echo: {Encoding.UTF8.GetString(data.Span)}");

await client.ConnectAsync("localhost", 8080);

while (true)
{
    var input = Console.ReadLine();
    if (string.IsNullOrEmpty(input)) break;
    
    await client.SendAsync(Encoding.UTF8.GetBytes(input));
}
```

---

## 聊天应用

### 示例 2：多人聊天室

**服务器端**:
```csharp
using Shineway.Net;
using System.Collections.Concurrent;
using System.Net;
using System.Text;

public class ChatRoomServer
{
    private readonly IocpSocketServer _server;
    private readonly ConcurrentDictionary<Socket, User> _users = new();

    public ChatRoomServer()
    {
        var options = new IocpServerOptions
        {
            BufferSize = 8192,
            FrameParserMode = FrameParserMode.Delimiter,
            FrameParserDelimiter = new byte[] { (byte)'\n' }
        };

        _server = new IocpSocketServer(options);
        SetupHandlers();
    }

    private void SetupHandlers()
    {
        _server.OnClientConnected = socket =>
        {
            var user = new User { Socket = socket };
            _users[socket] = user;
            Console.WriteLine($"用户连接: {socket.RemoteEndPoint}");
        };

        _server.OnClientDisconnected = socket =>
        {
            if (_users.TryRemove(socket, out var user))
            {
                Console.WriteLine($"{user.Name ?? "匿名"} 离开了聊天室");
                Broadcast($"[系统] {user.Name ?? "匿名"} 离开了聊天室", except: socket);
            }
        };

        _server.OnReceived = async (socket, data) =>
        {
            var message = Encoding.UTF8.GetString(data.Span);
            
            if (_users.TryGetValue(socket, out var user))
            {
                if (string.IsNullOrEmpty(user.Name))
                {
                    // 第一条消息是昵称
                    user.Name = message.Trim();
                    Console.WriteLine($"用户 {user.Name} 加入聊天室");
                    Broadcast($"[系统] {user.Name} 加入了聊天室", except: socket);
                    await SendToAsync(socket, "欢迎来到聊天室！\n");
                }
                else
                {
                    // 处理聊天消息
                    if (message.StartsWith("/"))
                    {
                        await HandleCommand(socket, user, message);
                    }
                    else
                    {
                        Console.WriteLine($"[{user.Name}] {message}");
                        Broadcast($"[{user.Name}] {message}", except: socket);
                    }
                }
            }
        };
    }

    private async Task HandleCommand(Socket socket, User user, string command)
    {
        if (command.StartsWith("/list"))
        {
            var userList = string.Join(", ", _users.Values.Select(u => u.Name ?? "匿名"));
            await SendToAsync(socket, $"在线用户: {userList}\n");
        }
        else if (command.StartsWith("/whisper "))
        {
            // /whisper 用户名 消息
            var parts = command.Split(' ', 3);
            if (parts.Length >= 3)
            {
                var targetName = parts[1];
                var message = parts[2];
                
                var target = _users.Values.FirstOrDefault(u => u.Name == targetName);
                if (target != null)
                {
                    await SendToAsync(target.Socket, $"[私聊 {user.Name}] {message}\n");
                    await SendToAsync(socket, $"[已发送给 {targetName}] {message}\n");
                }
                else
                {
                    await SendToAsync(socket, $"用户 {targetName} 不存在\n");
                }
            }
        }
        else
        {
            await SendToAsync(socket, "未知命令。可用命令: /list, /whisper\n");
        }
    }

    private void Broadcast(string message, Socket? except = null)
    {
        var data = Encoding.UTF8.GetBytes(message + "\n");
        
        foreach (var socket in _users.Keys)
        {
            if (socket != except)
            {
                _ = _server.SendAsync(socket, data);
            }
        }
    }

    private async Task SendToAsync(Socket socket, string message)
    {
        var data = Encoding.UTF8.GetBytes(message);
        await _server.SendAsync(socket, data);
    }

    public void Start(int port)
    {
        _server.StartTcp(IPAddress.Any, port);
        Console.WriteLine($"聊天室服务器启动在端口 {port}");
    }

    public void Stop()
    {
        _server.CloseAll();
        _server.Dispose();
    }
}

public class User
{
    public Socket Socket { get; set; }
    public string? Name { get; set; }
    public DateTime JoinTime { get; set; } = DateTime.Now;
}

// 启动
var server = new ChatRoomServer();
server.Start(8080);
Console.ReadLine();
server.Stop();
```

**客户端**:
```csharp
using Shineway.Net;
using System.Text;

var options = new IocpClientOptions
{
    FrameParserMode = FrameParserMode.Delimiter,
    FrameParserDelimiter = new byte[] { (byte)'\n' }
};

var client = new IocpSocketClient(options);

client.OnReceived = data =>
{
    var message = Encoding.UTF8.GetString(data.Span);
    Console.WriteLine(message);
};

await client.ConnectAsync("localhost", 8080);

Console.Write("请输入昵称: ");
var nickname = Console.ReadLine();
await client.SendAsync(Encoding.UTF8.GetBytes(nickname + "\n"));

while (true)
{
    var input = Console.ReadLine();
    if (string.IsNullOrEmpty(input)) break;
    
    await client.SendAsync(Encoding.UTF8.GetBytes(input + "\n"));
}
```

---

## 文件传输

### 示例 3：大文件传输服务器

```csharp
using Shineway.Net;
using System.Buffers;
using System.Net;
using System.Text;

public class FileTransferServer
{
    private readonly IocpSocketServer _server;
    private readonly string _downloadPath;

    public FileTransferServer(string downloadPath)
    {
        _downloadPath = downloadPath;
        
        var options = new IocpServerOptions
        {
            BufferSize = 65536, // 64KB 大缓冲区
            FrameParserMode = FrameParserMode.LengthPrefixed
        };

        _server = new IocpSocketServer(options);
        SetupHandlers();
    }

    private void SetupHandlers()
    {
        _server.OnReceived = async (socket, data) =>
        {
            // 协议: [1字节命令] + [数据]
            if (data.Length < 1) return;

            var command = data.Span[0];
            var payload = data.Slice(1);

            switch (command)
            {
                case 1: // LIST - 列出文件
                    await HandleListFiles(socket);
                    break;
                    
                case 2: // DOWNLOAD - 下载文件
                    var filename = Encoding.UTF8.GetString(payload.Span);
                    await HandleDownload(socket, filename);
                    break;
                    
                case 3: // UPLOAD - 上传文件（接收文件名）
                    var uploadName = Encoding.UTF8.GetString(payload.Span);
                    await HandleUploadStart(socket, uploadName);
                    break;
            }
        };
    }

    private async Task HandleListFiles(Socket socket)
    {
        var files = Directory.GetFiles(_downloadPath)
            .Select(Path.GetFileName)
            .ToArray();

        var list = string.Join("|", files);
        var response = new byte[1 + Encoding.UTF8.GetByteCount(list)];
        response[0] = 1; // LIST 响应
        Encoding.UTF8.GetBytes(list, 0, list.Length, response, 1);

        await SendWithLength(socket, response);
    }

    private async Task HandleDownload(Socket socket, string filename)
    {
        var filePath = Path.Combine(_downloadPath, filename);
        
        if (!File.Exists(filePath))
        {
            await SendError(socket, "文件不存在");
            return;
        }

        var fileInfo = new FileInfo(filePath);
        Console.WriteLine($"发送文件: {filename} ({FormatFileSize(fileInfo.Length)})");

        // 发送文件头: [2=DOWNLOAD] + [8字节文件大小] + [文件名]
        var header = new byte[1 + 8 + Encoding.UTF8.GetByteCount(filename)];
        header[0] = 2; // DOWNLOAD 响应
        System.Buffers.Binary.BinaryPrimitives.WriteInt64LittleEndian(header.AsSpan(1, 8), fileInfo.Length);
        Encoding.UTF8.GetBytes(filename).CopyTo(header, 9);
        
        await SendWithLength(socket, header);

        // 流式发送文件内容
        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        var buffer = ArrayPool<byte>.Shared.Rent(65536);
        
        try
        {
            long totalSent = 0;
            int bytesRead;
            
            while ((bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length)) > 0)
            {
                // 使用 SendAsync 自动流控
                await _server.SendAsync(socket, buffer, 0, bytesRead);
                totalSent += bytesRead;
                
                // 显示进度
                var progress = (double)totalSent / fileInfo.Length * 100;
                Console.Write($"\r进度: {progress:F1}%");
            }
            
            Console.WriteLine($"\n文件发送完成: {filename}");
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private async Task HandleUploadStart(Socket socket, string filename)
    {
        // 实现上传逻辑...
        Console.WriteLine($"接收文件上传: {filename}");
    }

    private async Task SendWithLength(Socket socket, byte[] data)
    {
        // 发送长度前缀 + 数据
        var packet = new byte[4 + data.Length];
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(0, 4), data.Length);
        Buffer.BlockCopy(data, 0, packet, 4, data.Length);
        
        await _server.SendAsync(socket, packet);
    }

    private async Task SendError(Socket socket, string message)
    {
        var data = new byte[1 + Encoding.UTF8.GetByteCount(message)];
        data[0] = 255; // ERROR
        Encoding.UTF8.GetBytes(message).CopyTo(data, 1);
        await SendWithLength(socket, data);
    }

    private static string FormatFileSize(long bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB", "TB" };
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len /= 1024;
        }
        return $"{len:0.##} {sizes[order]}";
    }

    public void Start(int port)
    {
        _server.StartTcp(IPAddress.Any, port);
        Console.WriteLine($"文件传输服务器启动在端口 {port}");
        Console.WriteLine($"共享目录: {_downloadPath}");
    }
}

// 启动
var server = new FileTransferServer(@"C:\Share");
server.Start(9090);
Console.ReadLine();
```

---

## RPC 调用

### 示例 4：简单的 RPC 框架

```csharp
using Shineway.Net;
using System.Collections.Concurrent;
using System.Text.Json;

// RPC 消息格式
public class RpcRequest
{
    public int Id { get; set; }
    public string Method { get; set; }
    public JsonElement[] Args { get; set; }
}

public class RpcResponse
{
    public int Id { get; set; }
    public bool Success { get; set; }
    public JsonElement? Result { get; set; }
    public string? Error { get; set; }
}

// RPC 客户端
public class RpcClient : IDisposable
{
    private readonly IocpSocketClient _client;
    private readonly ConcurrentDictionary<int, TaskCompletionSource<RpcResponse>> _pending = new();
    private int _requestId = 0;

    public RpcClient()
    {
        var options = new IocpClientOptions
        {
            FrameParserMode = FrameParserMode.LengthPrefixed
        };

        _client = new IocpSocketClient(options);
        _client.OnReceived = HandleResponse;
    }

    public async Task<bool> ConnectAsync(string host, int port)
    {
        return await _client.ConnectAsync(host, port);
    }

    private void HandleResponse(ReadOnlyMemory<byte> data)
    {
        try
        {
            var response = JsonSerializer.Deserialize<RpcResponse>(data.Span);
            
            if (response != null && _pending.TryRemove(response.Id, out var tcs))
            {
                tcs.TrySetResult(response);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"RPC 响应解析失败: {ex.Message}");
        }
    }

    public async Task<T?> CallAsync<T>(string method, params object[] args)
    {
        int id = Interlocked.Increment(ref _requestId);
        var tcs = new TaskCompletionSource<RpcResponse>();
        _pending[id] = tcs;

        var request = new RpcRequest
        {
            Id = id,
            Method = method,
            Args = args.Select(a => JsonSerializer.SerializeToElement(a)).ToArray()
        };

        var json = JsonSerializer.Serialize(request);
        var data = Encoding.UTF8.GetBytes(json);
        
        await _client.SendLengthPrefixedAsync(data);

        // 等待响应（5秒超时）
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        cts.Token.Register(() => tcs.TrySetCanceled());

        try
        {
            var response = await tcs.Task;
            
            if (response.Success && response.Result.HasValue)
            {
                return response.Result.Value.Deserialize<T>();
            }
            else
            {
                throw new Exception(response.Error ?? "RPC 调用失败");
            }
        }
        finally
        {
            _pending.TryRemove(id, out _);
        }
    }

    public void Dispose()
    {
        _client.Dispose();
    }
}

// RPC 服务器
public class RpcServer
{
    private readonly IocpSocketServer _server;
    private readonly Dictionary<string, Func<JsonElement[], Task<object?>>> _methods = new();

    public RpcServer()
    {
        var options = new IocpServerOptions
        {
            FrameParserMode = FrameParserMode.LengthPrefixed
        };

        _server = new IocpSocketServer(options);
        _server.OnReceived = async (socket, data) => await HandleRequest(socket, data);
        
        // 注册方法
        RegisterMethods();
    }

    private void RegisterMethods()
    {
        Register("Add", async args =>
        {
            var a = args[0].GetInt32();
            var b = args[1].GetInt32();
            return a + b;
        });

        Register("Echo", async args =>
        {
            return args[0].GetString();
        });

        Register("GetServerTime", async args =>
        {
            return DateTime.Now;
        });
    }

    public void Register(string method, Func<JsonElement[], Task<object?>> handler)
    {
        _methods[method] = handler;
    }

    private async Task HandleRequest(Socket socket, ReadOnlyMemory<byte> data)
    {
        try
        {
            var request = JsonSerializer.Deserialize<RpcRequest>(data.Span);
            
            if (request == null) return;

            RpcResponse response;

            if (_methods.TryGetValue(request.Method, out var handler))
            {
                try
                {
                    var result = await handler(request.Args);
                    
                    response = new RpcResponse
                    {
                        Id = request.Id,
                        Success = true,
                        Result = JsonSerializer.SerializeToElement(result)
                    };
                }
                catch (Exception ex)
                {
                    response = new RpcResponse
                    {
                        Id = request.Id,
                        Success = false,
                        Error = ex.Message
                    };
                }
            }
            else
            {
                response = new RpcResponse
                {
                    Id = request.Id,
                    Success = false,
                    Error = $"方法 '{request.Method}' 不存在"
                };
            }

            var json = JsonSerializer.Serialize(response);
            var responseData = Encoding.UTF8.GetBytes(json);
            
            await _server.SendLengthPrefixedAsync(socket, responseData);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"RPC 请求处理失败: {ex.Message}");
        }
    }

    public void Start(int port)
    {
        _server.StartTcp(IPAddress.Any, port);
        Console.WriteLine($"RPC 服务器启动在端口 {port}");
    }
}

// 使用示例
class Program
{
    static async Task Main()
    {
        // 启动服务器
        var server = new RpcServer();
        server.Start(7070);

        // 创建客户端
        using var client = new RpcClient();
        await client.ConnectAsync("localhost", 7070);

        // 调用远程方法
        var sum = await client.CallAsync<int>("Add", 10, 20);
        Console.WriteLine($"10 + 20 = {sum}");

        var echo = await client.CallAsync<string>("Echo", "Hello RPC!");
        Console.WriteLine($"Echo: {echo}");

        var time = await client.CallAsync<DateTime>("GetServerTime");
        Console.WriteLine($"Server Time: {time}");
    }
}
```

---

## 心跳与重连

### 示例 5：带心跳检测的客户端

```csharp
using Shineway.Net;
using System.Diagnostics;

public class RobustClient : IDisposable
{
    private readonly IocpSocketClient _client;
    private readonly string _host;
    private readonly int _port;
    private Timer? _heartbeatTimer;
    private Timer? _reconnectTimer;
    private DateTime _lastReceiveTime;
    private bool _disposed;

    public event Action? OnConnected;
    public event Action? OnDisconnected;
    public event Action<ReadOnlyMemory<byte>>? OnDataReceived;

    public RobustClient(string host, int port)
    {
        _host = host;
        _port = port;
        _client = new IocpSocketClient();
        
        _client.OnConnected = () =>
        {
            _lastReceiveTime = DateTime.Now;
            StartHeartbeat();
            OnConnected?.Invoke();
            Console.WriteLine("✅ 已连接");
        };

        _client.OnDisconnected = () =>
        {
            StopHeartbeat();
            OnDisconnected?.Invoke();
            Console.WriteLine("❌ 连接断开");
            
            // 启动重连
            StartReconnect();
        };

        _client.OnReceived = data =>
        {
            _lastReceiveTime = DateTime.Now;
            
            // 检查是否是心跳响应
            if (data.Length == 1 && data.Span[0] == 0xFF)
            {
                // 心跳响应，不触发用户回调
                return;
            }
            
            OnDataReceived?.Invoke(data);
        };
    }

    public async Task<bool> ConnectAsync()
    {
        return await _client.ConnectAsync(_host, _port);
    }

    public async Task<bool> SendAsync(byte[] data)
    {
        return await _client.SendAsync(data);
    }

    private void StartHeartbeat()
    {
        _heartbeatTimer = new Timer(_ =>
        {
            // 每 10 秒发送一次心跳
            _ = SendHeartbeatAsync();
            
            // 检查是否超过 30 秒没有收到数据
            if ((DateTime.Now - _lastReceiveTime).TotalSeconds > 30)
            {
                Console.WriteLine("⚠️  心跳超时，主动断开");
                _client.Disconnect();
            }
        }, null, TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(10));
    }

    private void StopHeartbeat()
    {
        _heartbeatTimer?.Dispose();
        _heartbeatTimer = null;
    }

    private async Task SendHeartbeatAsync()
    {
        try
        {
            // 发送心跳包（单字节 0xFF）
            await _client.SendAsync(new byte[] { 0xFF });
        }
        catch
        {
            // 心跳发送失败，连接可能已断开
        }
    }

    private void StartReconnect()
    {
        if (_disposed) return;

        int attempt = 0;
        _reconnectTimer = new Timer(async _ =>
        {
            attempt++;
            Console.WriteLine($"🔄 尝试重连 ({attempt})...");

            if (await ConnectAsync())
            {
                Console.WriteLine("✅ 重连成功");
                _reconnectTimer?.Dispose();
                _reconnectTimer = null;
            }
            else if (attempt >= 10)
            {
                Console.WriteLine("❌ 达到最大重连次数，停止重连");
                _reconnectTimer?.Dispose();
                _reconnectTimer = null;
            }
        }, null, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5));
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        StopHeartbeat();
        _reconnectTimer?.Dispose();
        _client.Dispose();
    }
}

// 使用示例
using var client = new RobustClient("localhost", 8080);

client.OnConnected = () => Console.WriteLine("连接建立");
client.OnDisconnected = () => Console.WriteLine("连接丢失");
client.OnDataReceived = data =>
{
    var text = Encoding.UTF8.GetString(data.Span);
    Console.WriteLine($"收到: {text}");
};

await client.ConnectAsync();
Console.ReadLine();
```

---

更多示例请参考完整文档 `USAGE_GUIDE.md`。

---

**示例集版本**: 1.0  
**最后更新**: 2024
