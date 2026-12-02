namespace Shineway.Net;

/// <summary>每连接发送配额；关闭会取消排队任务，并等最后一个使用者离开后释放原语。</summary>
internal sealed class SendFlowController : IDisposable
{
    private readonly SemaphoreSlim _semaphore;
    private CancellationTokenSource? _shutdown;
    private readonly object _gate = new();
    private int _users;
    private bool _disposed;
    private bool _canceling;
    private bool _cleaned;

    public SendFlowController(int maxPendingSends)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxPendingSends);
        _semaphore = new SemaphoreSlim(maxPendingSends, maxPendingSends);
    }

    public Task WaitAsync(CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            if (_disposed) return Task.FromCanceled(new CancellationToken(true));
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            if (_semaphore.Wait(0))
            {
                // Dispose 也持有同一把锁；此处无需注册连接关闭令牌。
                if (cancellationToken.IsCancellationRequested)
                {
                    _semaphore.Release();
                    return Task.FromCanceled(cancellationToken);
                }
                _users++;
                return Task.CompletedTask;
            }
            _users++;
            return WaitCoreAsync(cancellationToken);
        }
    }

    private async Task WaitCoreAsync(CancellationToken cancellationToken)
    {
        bool acquired = false;
        try
        {
            // WaitAsync 仍持有 _gate；首次 await 前同步创建，Dispose 不会与此处交错。
            var shutdown = _shutdown ??= new CancellationTokenSource();
            using var linked = cancellationToken.CanBeCanceled
                ? CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, shutdown.Token)
                : null;
            var token = linked?.Token ?? shutdown.Token;
            await _semaphore.WaitAsync(token).ConfigureAwait(false);
            acquired = true;
            token.ThrowIfCancellationRequested();
        }
        catch
        {
            if (acquired) _semaphore.Release();
            EndUse();
            throw;
        }
    }

    public void Release()
    {
        lock (_gate)
        {
            if (_cleaned || _users == 0) return;
            _semaphore.Release();
            _users--;
            CleanupIfIdle();
        }
    }

    private void EndUse()
    {
        lock (_gate)
        {
            _users--;
            CleanupIfIdle();
        }
    }

    private void CleanupIfIdle()
    {
        if (_disposed && !_canceling && _users == 0 && !_cleaned)
        {
            _cleaned = true;
            _semaphore.Dispose();
            _shutdown?.Dispose();
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            _canceling = true;
        }
        try { _shutdown?.Cancel(); }
        finally
        {
            lock (_gate)
            {
                _canceling = false;
                CleanupIfIdle();
            }
        }
    }
}
