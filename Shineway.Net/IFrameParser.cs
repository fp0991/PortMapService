namespace Shineway.Net
{
    /// <summary>
    /// 将接收到的字节追加到内部缓冲区，并依次读取完整帧。
    /// 调用者必须串行调用所有方法；解析器不保证线程安全。
    /// 使用完毕后应调用 Dispose 释放内部缓冲区。
    /// </summary>
    public interface IFrameParser : IDisposable
    {
        /// <summary>
        /// 追加接收到的数据片段，并使先前返回的帧内存失效。
        /// </summary>
        void Append(byte[] buffer, int offset, int count);

        /// <summary>
        /// 尝试读取下一完整帧。成功返回 true，frame 包含只读帧内容。
        /// 帧内存至少在本解析器下一次 Append 或 Dispose 之前有效，
        /// 连续调用 TryReadFrame 不会使已返回的帧失效。
        /// 如需保存更久，调用者必须复制内容。
        /// </summary>
        bool TryReadFrame(out ReadOnlyMemory<byte> frame);
    }
}
