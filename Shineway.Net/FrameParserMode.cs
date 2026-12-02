namespace Shineway.Net;

/// <summary>
/// 粘包解析器模式
/// </summary>
public enum FrameParserMode
{
    None = 0,
    LengthPrefixed = 1,
    Delimiter = 2
}
