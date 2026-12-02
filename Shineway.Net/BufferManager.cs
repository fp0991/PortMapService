using System.Buffers;
using System.Net.Sockets;
using System.Runtime.CompilerServices;

namespace Shineway.Net;

/// <summary>SAEA 缓冲区的 ArrayPool 所有者。UserToken 可由调用方独立使用。</summary>
public sealed class BufferManager : IDisposable
{
    private readonly ArrayPool<byte> _pool;
    private readonly int _bufferSize;
    private readonly object _gate = new();
    private readonly ConditionalWeakTable<SocketAsyncEventArgs, OwnedBuffer> _buffers = new();
    private bool _disposed;
    private sealed class OwnedBuffer(byte[] buffer) { internal readonly byte[] Buffer = buffer; }

    public BufferManager(int bufferSize, bool useUnmanaged = false, ArrayPool<byte>? pool = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bufferSize);
        _bufferSize = bufferSize;
        _pool = pool ?? ArrayPool<byte>.Shared;
    }

    /// <summary>挂载或恢复该 SAEA 已租用的缓冲；仅在没有在途操作时调用。</summary>
    public void SetBuffer(SocketAsyncEventArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_buffers.TryGetValue(args, out var owned))
            {
                args.SetBuffer(owned.Buffer, 0, _bufferSize);
            }
            else
            {
                var buffer = _pool.Rent(_bufferSize);
                try { args.SetBuffer(buffer, 0, _bufferSize); }
                catch { _pool.Return(buffer); throw; }
                owned = new OwnedBuffer(buffer);
                _buffers.Add(args, owned);
            }
            if (args.UserToken is ConnectionToken token) token.Buffer = owned.Buffer;
            else if (args.UserToken is null) args.UserToken = new ConnectionToken(owned.Buffer);
        }
    }

    /// <summary>仅在 I/O 完成后归还缓冲。Dispose 后仍允许完成中的调用归还。</summary>
    public void FreeBuffer(SocketAsyncEventArgs args)
    {
        if (args is null) return;
        lock (_gate)
        {
            // 先解除挂载；在途 SAEA 会抛错，此时绝不能将其缓冲归还池。
            args.SetBuffer((byte[]?)null, 0, 0);
            if (_buffers.TryGetValue(args, out var owned))
            {
                _buffers.Remove(args);
                _pool.Return(owned.Buffer);
            }
            if (args.UserToken is ConnectionToken token) token.Buffer = null;
            args.UserToken = null;
        }
    }

    public byte[] RentManaged()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return _pool.Rent(_bufferSize);
        }
    }

    public void ReturnManaged(byte[] buffer)
    {
        if (buffer is not null) _pool.Return(buffer);
    }

    public int BufferSize => _bufferSize;

    public sealed class ConnectionToken
    {
        public byte[]? Buffer;
        public object? State;
        public ConnectionToken(byte[] buffer) => Buffer = buffer;
    }

    public void Dispose()
    {
        lock (_gate) _disposed = true;
        // 活动 I/O 的缓冲仍归其完成路径所有，不能在这里提前归还。
    }
}
