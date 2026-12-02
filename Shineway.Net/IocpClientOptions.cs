using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;

namespace Shineway.Net;

/// <summary>
/// 客户端选项
/// </summary>
public sealed class IocpClientOptions
{
    /// <summary>
    /// 缓冲区大小（字节），默认 8192
    /// </summary>
    public int BufferSize { get; set; } = 8192;

    /// <summary>在默认 Socket 选项设置后、连接前执行的可选配置。</summary>
    public Action<Socket>? ConfigureSocket { get; set; }

    /// <summary>
    /// 最大待发送操作数（流控），默认 16
    /// </summary>
    public int MaxPendingSends { get; set; } = 16;

    /// <summary>
    /// 是否启用 TLS/SSL，启用后使用 SendAsync 发送数据
    /// </summary>
    public bool EnableTls { get; set; }

    /// <summary>TLS 握手超时，默认 15 秒；InfiniteTimeSpan 表示不设超时。</summary>
    public TimeSpan TlsHandshakeTimeout { get; set; } = TimeSpan.FromSeconds(15);

    /// <summary>
    /// 客户端证书集合（用于双向 TLS 认证）
    /// </summary>
    public X509Certificate2[]? ClientCertificates { get; set; }

    /// <summary>
    /// 是否检查证书吊销列表
    /// </summary>
    public bool CheckCertificateRevocation { get; set; }

    /// <summary>
    /// 是否接受所有服务器证书（不安全，仅用于开发）
    /// </summary>
    public bool AcceptAllCertificates { get; set; }

    /// <summary>
    /// 自定义服务器证书验证回调
    /// </summary>
    public RemoteCertificateValidationCallback? ServerCertificateValidationCallback { get; set; }

    /// <summary>
    /// 预分配 SAEA 池大小（默认 2）
    /// </summary>
    public int PreallocatedSaeaCount { get; set; } = 2;

    /// <summary>
    /// 是否启用性能指标收集（默认 true）
    /// </summary>
    public bool EnableMetrics { get; set; } = true;

    /// <summary>
    /// 粘包解析模式（默认 None，不启用解析）
    /// </summary>
    public FrameParserMode FrameParserMode { get; set; } = FrameParserMode.None;

    /// <summary>
    /// 解析器初始缓冲大小（字节）
    /// </summary>
    public int FrameParserInitialCapacity { get; set; } = 4096;

    /// <summary>
    /// 最大消息大小（字节），适用于 LengthPrefixed 和 Delimiter（不含分隔符）
    /// </summary>
    public int FrameParserMaxMessageSize { get; set; } = 10 * 1024 * 1024;

    /// <summary>
    /// 定界符（用于 Delimiter 模式），默认 null（使用 \n）
    /// </summary>
    public byte[]? FrameParserDelimiter { get; set; }
}
