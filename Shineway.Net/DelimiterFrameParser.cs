using System.Buffers;

namespace Shineway.Net
{
    /// <summary>
    /// 分隔符帧解析器，返回不包含分隔符的帧内容。
    /// 最大消息大小不包含分隔符，在 TryReadFrame 时验证。
    /// </summary>
    public sealed class DelimiterFrameParser : IFrameParser, IDisposable
    {
        private byte[] _buf;
        private int _start;
        private int _end;
        private int _scan;
        private int _matched;
        private readonly byte[] _delimiter;
        private readonly int[] _prefixLengths;
        private readonly int _initialCapacity;
        private readonly int _maxMessageSize;
        private bool _disposed;
        private readonly ArrayPool<byte> _pool;

        public DelimiterFrameParser(byte[] delimiter, int initialCapacity = 4096)
            : this(delimiter, initialCapacity, 10 * 1024 * 1024)
        {
        }

        public DelimiterFrameParser(byte[] delimiter, int initialCapacity, int maxMessageSize)
        {
            if (delimiter == null || delimiter.Length == 0)
                throw new ArgumentException("Delimiter cannot be null or empty.", nameof(delimiter));
            ArgumentOutOfRangeException.ThrowIfNegative(initialCapacity);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxMessageSize);

            _pool = ArrayPool<byte>.Shared;
            _delimiter = (byte[])delimiter.Clone();
            _maxMessageSize = maxMessageSize;
            _prefixLengths = _delimiter.Length == 1 ? Array.Empty<int>() : new int[_delimiter.Length];
            for (int i = 1, matched = 0; i < _delimiter.Length; i++)
            {
                while (matched > 0 && _delimiter[i] != _delimiter[matched])
                    matched = _prefixLengths[matched - 1];
                if (_delimiter[i] == _delimiter[matched]) matched++;
                _prefixLengths[i] = matched;
            }
            _initialCapacity = Math.Max(delimiter.Length, initialCapacity);
            _buf = Array.Empty<byte>();
        }

        public void Append(byte[] buffer, int offset, int count)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(DelimiterFrameParser));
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
            if (_start == _end) _start = _end = _scan = 0;
            if (count <= _buf.Length - _end) return;
            if (required <= _buf.Length)
            {
                Buffer.BlockCopy(_buf, _start, _buf, 0, available);
                _scan -= _start;
                _start = 0;
                _end = available;
                return;
            }
            int newSize = (int)Math.Max(required, Math.Min((long)_buf.Length * 2, Array.MaxLength));
            var newBuf = _pool.Rent(newSize);
            Buffer.BlockCopy(_buf, _start, newBuf, 0, available);
            var oldBuf = _buf;
            _buf = newBuf;
            _scan -= _start;
            _start = 0;
            _end = available;
            _pool.Return(oldBuf);
        }

        public bool TryReadFrame(out ReadOnlyMemory<byte> frame)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(DelimiterFrameParser));
            frame = default;
            if (_delimiter.Length == 1)
            {
                int index = _buf.AsSpan(_scan, _end - _scan).IndexOf(_delimiter[0]);
                int frameEnd = index < 0 ? _end : _scan + index;
                int length = frameEnd - _start;
                if (length > _maxMessageSize)
                    throw new InvalidOperationException($"Frame length exceeds maximum message size: {_maxMessageSize}");
                if (index < 0)
                {
                    _scan = _end;
                    return false;
                }
                frame = new ReadOnlyMemory<byte>(_buf, _start, length);
                _start = _scan = frameEnd + 1;
                return true;
            }
            // 保存搜索游标和已匹配前缀，跨 Append 继续搜索，避免重复扫描已有数据。
            while (_scan < _end)
            {
                byte value = _buf[_scan++];
                while (_matched > 0 && value != _delimiter[_matched])
                    _matched = _prefixLengths[_matched - 1];
                if (value == _delimiter[_matched]) _matched++;

                // 尾部仍可能成为分隔符的字节不计入消息内容。
                int length = _scan - _start - _matched;
                if (length > _maxMessageSize)
                    throw new InvalidOperationException($"Frame length exceeds maximum message size: {_maxMessageSize}");
                if (_matched == _delimiter.Length)
                {
                    frame = new ReadOnlyMemory<byte>(_buf, _start, length);
                    _start = _scan;
                    _matched = 0;
                    // 直到下一次 Append 才允许压缩或重新使用已返回帧的内存。
                    return true;
                }
            }
            return false;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_buf.Length != 0)
                _pool.Return(_buf);
            _buf = null!;
            _start = _end = _scan = _matched = 0;
        }
    }
}
