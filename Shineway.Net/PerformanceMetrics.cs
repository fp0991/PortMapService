using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Shineway.Net
{
    /// <summary>
    /// 服务器性能指标收集器（线程安全）
    /// </summary>
    public sealed class PerformanceMetrics
    {
        private long _totalBytesReceived;
        private long _totalBytesSent;
        private long _totalMessagesReceived;
        private long _totalMessagesSent;
        private long _totalConnectionsAccepted;
        private long _totalConnectionsClosed;
        private long _totalErrors;
        private long _activeConnections;
        
        // 用于计算速率的时间戳
        private readonly Stopwatch _uptime = Stopwatch.StartNew();
        private long _lastResetTicks;

        public PerformanceMetrics()
        {
            _lastResetTicks = _uptime.ElapsedTicks;
        }

        /// <summary>
        /// 总接收字节数
        /// </summary>
        public long TotalBytesReceived => Interlocked.Read(ref _totalBytesReceived);

        /// <summary>
        /// 总发送字节数
        /// </summary>
        public long TotalBytesSent => Interlocked.Read(ref _totalBytesSent);

        /// <summary>
        /// 总接收消息数
        /// </summary>
        public long TotalMessagesReceived => Interlocked.Read(ref _totalMessagesReceived);

        /// <summary>
        /// 总发送消息数
        /// </summary>
        public long TotalMessagesSent => Interlocked.Read(ref _totalMessagesSent);

        /// <summary>
        /// 总接受连接数
        /// </summary>
        public long TotalConnectionsAccepted => Interlocked.Read(ref _totalConnectionsAccepted);

        /// <summary>
        /// 总关闭连接数
        /// </summary>
        public long TotalConnectionsClosed => Interlocked.Read(ref _totalConnectionsClosed);

        /// <summary>
        /// 当前活动连接数
        /// </summary>
        public long ActiveConnections => Interlocked.Read(ref _activeConnections);

        /// <summary>
        /// 总错误数
        /// </summary>
        public long TotalErrors => Interlocked.Read(ref _totalErrors);

        /// <summary>
        /// 运行时间
        /// </summary>
        public TimeSpan Uptime => _uptime.Elapsed;

        /// <summary>
        /// 平均接收速率（字节/秒）
        /// </summary>
        public double AverageReceiveBytesPerSecond
        {
            get
            {
                var seconds = _uptime.Elapsed.TotalSeconds;
                return seconds > 0 ? TotalBytesReceived / seconds : 0;
            }
        }

        /// <summary>
        /// 平均发送速率（字节/秒）
        /// </summary>
        public double AverageSendBytesPerSecond
        {
            get
            {
                var seconds = _uptime.Elapsed.TotalSeconds;
                return seconds > 0 ? TotalBytesSent / seconds : 0;
            }
        }

        /// <summary>
        /// 平均消息接收速率（消息/秒）
        /// </summary>
        public double AverageMessagesReceivedPerSecond
        {
            get
            {
                var seconds = _uptime.Elapsed.TotalSeconds;
                return seconds > 0 ? TotalMessagesReceived / seconds : 0;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void RecordBytesReceived(int bytes)
        {
            Interlocked.Add(ref _totalBytesReceived, bytes);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void RecordBytesSent(int bytes)
        {
            Interlocked.Add(ref _totalBytesSent, bytes);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void RecordMessageReceived()
        {
            Interlocked.Increment(ref _totalMessagesReceived);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void RecordMessageSent()
        {
            Interlocked.Increment(ref _totalMessagesSent);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void RecordConnectionAccepted()
        {
            Interlocked.Increment(ref _totalConnectionsAccepted);
            Interlocked.Increment(ref _activeConnections);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void RecordConnectionClosed()
        {
            Interlocked.Increment(ref _totalConnectionsClosed);
            Interlocked.Decrement(ref _activeConnections);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void RecordError()
        {
            Interlocked.Increment(ref _totalErrors);
        }

        /// <summary>
        /// 重置所有计数器
        /// </summary>
        public void Reset()
        {
            Interlocked.Exchange(ref _totalBytesReceived, 0);
            Interlocked.Exchange(ref _totalBytesSent, 0);
            Interlocked.Exchange(ref _totalMessagesReceived, 0);
            Interlocked.Exchange(ref _totalMessagesSent, 0);
            Interlocked.Exchange(ref _totalConnectionsAccepted, 0);
            Interlocked.Exchange(ref _totalConnectionsClosed, 0);
            Interlocked.Exchange(ref _totalErrors, 0);
            Interlocked.Exchange(ref _activeConnections, 0);
            _lastResetTicks = _uptime.ElapsedTicks;
        }

        /// <summary>
        /// 获取性能快照
        /// </summary>
        public PerformanceSnapshot GetSnapshot()
        {
            return new PerformanceSnapshot
            {
                TotalBytesReceived = TotalBytesReceived,
                TotalBytesSent = TotalBytesSent,
                TotalMessagesReceived = TotalMessagesReceived,
                TotalMessagesSent = TotalMessagesSent,
                TotalConnectionsAccepted = TotalConnectionsAccepted,
                TotalConnectionsClosed = TotalConnectionsClosed,
                ActiveConnections = ActiveConnections,
                TotalErrors = TotalErrors,
                Uptime = Uptime,
                AverageReceiveBytesPerSecond = AverageReceiveBytesPerSecond,
                AverageSendBytesPerSecond = AverageSendBytesPerSecond,
                AverageMessagesReceivedPerSecond = AverageMessagesReceivedPerSecond
            };
        }

        public override string ToString()
        {
            return $"Connections: {ActiveConnections} active ({TotalConnectionsAccepted} total), " +
                   $"Bytes: {TotalBytesReceived:N0} recv, {TotalBytesSent:N0} sent, " +
                   $"Messages: {TotalMessagesReceived:N0} recv, {TotalMessagesSent:N0} sent, " +
                   $"Errors: {TotalErrors}, Uptime: {Uptime:g}";
        }
    }

    /// <summary>
    /// 性能指标快照（不可变）
    /// </summary>
    public sealed class PerformanceSnapshot
    {
        public long TotalBytesReceived { get; init; }
        public long TotalBytesSent { get; init; }
        public long TotalMessagesReceived { get; init; }
        public long TotalMessagesSent { get; init; }
        public long TotalConnectionsAccepted { get; init; }
        public long TotalConnectionsClosed { get; init; }
        public long ActiveConnections { get; init; }
        public long TotalErrors { get; init; }
        public TimeSpan Uptime { get; init; }
        public double AverageReceiveBytesPerSecond { get; init; }
        public double AverageSendBytesPerSecond { get; init; }
        public double AverageMessagesReceivedPerSecond { get; init; }

        public override string ToString()
        {
            return $"=== Performance Snapshot ===\n" +
                   $"Active Connections: {ActiveConnections:N0}\n" +
                   $"Total Connections: {TotalConnectionsAccepted:N0} accepted, {TotalConnectionsClosed:N0} closed\n" +
                   $"Bytes Received: {TotalBytesReceived:N0} ({AverageReceiveBytesPerSecond:N0} bytes/sec)\n" +
                   $"Bytes Sent: {TotalBytesSent:N0} ({AverageSendBytesPerSecond:N0} bytes/sec)\n" +
                   $"Messages Received: {TotalMessagesReceived:N0} ({AverageMessagesReceivedPerSecond:N0} msgs/sec)\n" +
                   $"Messages Sent: {TotalMessagesSent:N0}\n" +
                   $"Total Errors: {TotalErrors:N0}\n" +
                   $"Uptime: {Uptime:g}";
        }
    }
}
