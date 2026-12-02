using System.Buffers;
using System.Buffers.Binary;

namespace Shineway.Net
{
    /// <summary>
    /// 长度前缀帧解析器（4 字节小端序长度 + 内容）。
    /// 实现 IDisposable 以便在 Close 时释放内部缓冲区。
    /// </summary>
    public sealed class LengthPrefixedFrameParser : IFrameParser, IDisposable
    {
        private byte[] _buf;
        private int _start;
        private int _end;
        private readonly int _initialCapacity;
        private readonly int _maxMessageSize;
        private bool _disposed;
        private readonly ArrayPool<byte> _pool;

        public LengthPrefixedFrameParser(int initialCapacity = 4096, int maxMessageSize = 10 * 1024 * 1024)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(initialCapacity);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxMessageSize);
            _pool = ArrayPool<byte>.Shared;
            _initialCapacity = Math.Max(4, initialCapacity);
            _buf = Array.Empty<byte>();
            _start = 0;
            _end = 0;
            _maxMessageSize = maxMessageSize;
            _disposed = false;
        }

        public void Append(byte[] buffer, int offset, int count)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(LengthPrefixedFrameParser));
            ArgumentNullException.ThrowIfNull(buffer);
            ArgumentOutOfRangeException.ThrowIfNegative(offset);
            ArgumentOutOfRangeException.ThrowIfNegative(count);
            if (offset > buffer.Length || count > buffer.Length - offset)
                throw new ArgumentException("Offset and count must identify a range within buffer.");
            if (count == 0) return;
            EnsureCapacity(count);
            Buffer.BlockCopy(buffer, offset, _buf, _end, count);
            _end += count;
        }

        private void EnsureCapacity(int count)
        {
            int available = _end - _start;
            long required = (long)available + count;
            if (required > Array.MaxLength)
                throw new InvalidOperationException("Buffered data exceeds the maximum array length.");

            if (_buf.Length == 0)
            {
                _buf = _pool.Rent(Math.Max(_initialCapacity, count));
                return;
            }
            if (_start == _end) _start = _end = 0;
            if (count <= _buf.Length - _end) return;
            if (required <= _buf.Length)
            {
                Buffer.BlockCopy(_buf, _start, _buf, 0, available);
                _start = 0;
                _end = available;
                return;
            }
            int newSize = (int)Math.Max(required, Math.Min((long)_buf.Length * 2, Array.MaxLength));
            
            var newBuf = _pool.Rent(newSize);
            if (_end > _start)
            {
                Buffer.BlockCopy(_buf, _start, newBuf, 0, _end - _start);
            }
            
            var oldBuf = _buf;
            _buf = newBuf;
            _end = _end - _start;
            _start = 0;
            
            _pool.Return(oldBuf);
        }

        public bool TryReadFrame(out ReadOnlyMemory<byte> frame)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(LengthPrefixedFrameParser));
            frame = default;
            int available = _end - _start;
            if (available < 4) return false;

            int len = BinaryPrimitives.ReadInt32LittleEndian(_buf.AsSpan(_start, 4));
            if (len < 0 || len > _maxMessageSize) throw new InvalidOperationException($"Invalid frame length: {len}");

            if (available - 4 < len) return false;

            frame = new ReadOnlyMemory<byte>(_buf, _start + 4, len);
            _start += 4 + len;

            // 保留已返回帧的内存；下一次 Append 才允许压缩或重新使用缓冲区。
            return true;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            
            if (_buf.Length != 0)
                _pool.Return(_buf);
            _buf = null!; // 避免再次使用
            _start = _end = 0;
        }
    }
}
