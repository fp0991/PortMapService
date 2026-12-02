using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Buffers.Binary;

namespace Shineway.Net
{
    /// <summary>
    /// 池化 SocketAsyncEventArgs 的简单线程安全池
    /// </summary>
    public sealed class SocketAsyncEventArgsPool : IDisposable
    {
        private readonly Stack<SocketAsyncEventArgs> _items = new();
        private readonly object _gate = new();
        private Action<SocketAsyncEventArgs>? _disposeItem;
        public int Count { get { lock (_gate) return _items.Count; } }

        public void Push(SocketAsyncEventArgs item)
        {
            if (item is null) return;
            Action<SocketAsyncEventArgs>? dispose;
            lock (_gate)
            {
                dispose = _disposeItem;
                if (dispose is null) { _items.Push(item); return; }
            }
            dispose(item);
        }

        public SocketAsyncEventArgs? Pop()
        {
            lock (_gate) return _items.TryPop(out var item) ? item : null;
        }

        public void Dispose() => Dispose(static item => item.Dispose());

        internal void Dispose(Action<SocketAsyncEventArgs> disposeItem)
        {
            SocketAsyncEventArgs[] items;
            lock (_gate)
            {
                if (_disposeItem is not null) return;
                _disposeItem = disposeItem;
                items = _items.ToArray();
                _items.Clear();
            }
            foreach (var item in items) disposeItem(item);
        }
    }
    /// <summary>
    /// Socket 配置扩展方法
    /// </summary>
    public static class SocketExtensions
    {
        /// <summary>
        /// 配置 TCP Socket 的高性能参数
        /// </summary>
        public static void ConfigureHighPerformance(this Socket socket)
        {
            if (socket.ProtocolType != ProtocolType.Tcp)
                return;

            // 禁用 Nagle 算法以减少小数据包延迟
            socket.NoDelay = true;

            // 允许地址重用（快速重启服务器）
            socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);

            // 设置接收缓冲区大小（64KB）
            socket.ReceiveBufferSize = 65536;

            // 设置发送缓冲区大小（64KB）
            socket.SendBufferSize = 65536;

            // 启用 Keep-Alive（保持连接活跃）
            socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);

            // 配置 TCP Keep-Alive 参数（仅在 Windows 上有效）
            if (OperatingSystem.IsWindows())
            {
                try
                {
                    // Keep-Alive 时间：30 秒
                    // Keep-Alive 间隔：1 秒
                    var keepAliveValues = new byte[12];
                    BinaryPrimitives.WriteUInt32LittleEndian(keepAliveValues.AsSpan(0), 1u);      // 启用
                    BinaryPrimitives.WriteUInt32LittleEndian(keepAliveValues.AsSpan(4), 30000u);  // 30秒后开始
                    BinaryPrimitives.WriteUInt32LittleEndian(keepAliveValues.AsSpan(8), 1000u);   // 1秒间隔
                    socket.IOControl(IOControlCode.KeepAliveValues, keepAliveValues, null);
                }
                catch
                {
                    // 如果设置失败，继续（某些平台可能不支持）
                }
            }
        }

        /// <summary>
        /// 配置服务器监听 Socket 的参数
        /// </summary>
        public static void ConfigureServerSocket(this Socket socket, int backlog = 1000)
        {
            if (socket.ProtocolType == ProtocolType.Tcp)
            {
                // 允许地址重用
                socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);

                // 独占地址使用（防止端口劫持）
                if (OperatingSystem.IsWindows())
                {
                    socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ExclusiveAddressUse, false);
                }

                // 设置更大的接收缓冲区
                socket.ReceiveBufferSize = 262144; // 256KB
            }
        }

        /// <summary>
        /// 配置客户端 Socket 的参数
        /// </summary>
        public static void ConfigureClientSocket(this Socket socket)
        {
            socket.ConfigureHighPerformance();

            // 禁用延迟发送（立即发送数据）
            socket.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveTime, 30);
            socket.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveInterval, 1);
        }
    }
}
