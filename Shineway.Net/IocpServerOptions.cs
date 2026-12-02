using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;

namespace Shineway.Net;

/// <summary>
/// 服务器选项
/// </summary>
public sealed class IocpServerOptions
{
    /// <summary>
    /// 缓冲区大小（字节），默认 65536
    /// </summary>
    public int BufferSize { get; set; } = 65536;

    /// <summary>
    /// 最大并发连接数，默认 int.MaxValue 表示不受限
    /// </summary>
    public int MaxConnections { get; set; } = int.MaxValue;

    /// <summary>
    /// 是否启用 TLS/SSL（TCP 路径），启用后必须提供 ServerCertificate
    /// </summary>
    public bool EnableTls { get; set; }

    /// <summary>
    /// TLS/SSL 使用的服务器证书
    /// </summary>
    public X509Certificate2? ServerCertificate { get; set; }

    /// <summary>TLS 握手超时，默认 15 秒；可设为 Timeout.InfiniteTimeSpan。</summary>
    public TimeSpan TlsHandshakeTimeout { get; set; } = TimeSpan.FromSeconds(15);

    /// <summary>
    /// 是否使用非托管缓冲区（已弃用，保留以兼容配置）
    /// </summary>
    public bool UseUnmanagedMemory { get; set; }

    /// <summary>
    /// 预分配 SAEA 池大小（默认 0，不预分配）
    /// </summary>
    public int PreallocatedSaeaCount { get; set; }

    /// <summary>
    /// 是否启用性能指标收集（默认 true）
    /// </summary>
    public bool EnableMetrics { get; set; } = true;

    /// <summary>
    /// 粘包解析模式（默认 None，不启用解析）
    /// </summary>
    public FrameParserMode FrameParserMode { get; set; } = FrameParserMode.None;

    /// <summary>
    /// 由 options 提供的自定义 FrameParserFactory（优先于 FrameParserMode）
    /// </summary>
    public Func<Socket, IFrameParser?>? FrameParserFactory { get; set; }

    /// <summary>
    /// 解析器初始缓冲大小（字节），用于 LengthPrefixed / Delimiter
    /// </summary>
    public int FrameParserInitialCapacity { get; set; } = 4096;

    /// <summary>
    /// 最大消息大小（字节），对 LengthPrefixed 和 Delimiter 生效
    /// </summary>
    public int FrameParserMaxMessageSize { get; set; } = 10 * 1024 * 1024;

    /// <summary>
    /// 定界符（用于 Delimiter 模式），默认 null（使用 \n）
    /// </summary>
    public byte[]? FrameParserDelimiter { get; set; }

    /// <summary>
    /// 每连接最大待发送操作数（流控），默认 16
    /// 设置过大会增加内存占用，过小会降低吞吐量
    /// </summary>
    public int MaxPendingSends { get; set; } = 16;
}
