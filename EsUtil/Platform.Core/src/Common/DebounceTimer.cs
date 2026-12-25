namespace EsUtil.Platform.Core.Common;

/// <summary>最後の要求だけを遅延して実行するデバウンスタイマーです。</summary>
/// <remarks>
/// 同期処理とキャンセル可能な非同期処理を単一の API で扱います。<br/>
/// <see cref="Request"/> を繰り返すと保留中の実行をキャンセルし、最後の要求だけを遅延時間後に実行します。
/// </remarks>
public sealed class DebounceTimer : IDisposable
{
    /// <summary>遅延時間を指定しない場合の既定値です。</summary>
    public static readonly TimeSpan DefaultDelay = TimeSpan.FromMilliseconds(250);

    private readonly Lock _lock = new();
    private readonly Func<CancellationToken, Task> _action;
    private readonly TimeSpan _delay;
    private CancellationTokenSource? _pending;
    private long _generation;
    private long _delayedActionGeneration = -1;
    private bool _disposed;

    /// <summary>同期処理を遅延実行するデバウンスタイマーを初期化します。</summary>
    /// <param name="action">遅延時間経過後に実行する処理。</param>
    /// <param name="delay">遅延時間。null または負の値の場合は既定値を使います。</param>
    public DebounceTimer(Action action, TimeSpan? delay = null)
    {
        ArgumentNullException.ThrowIfNull(action);
        _action = _ =>
        {
            action();
            return Task.CompletedTask;
        };
        _delay = ResolveDelay(delay);
    }

    /// <summary>キャンセル可能な非同期処理を遅延実行するデバウンスタイマーを初期化します。</summary>
    /// <param name="action">遅延時間経過後に実行する処理。</param>
    /// <param name="delay">遅延時間。null または負の値の場合は既定値を使います。</param>
    public DebounceTimer(Func<CancellationToken, Task> action, TimeSpan? delay = null)
    {
        ArgumentNullException.ThrowIfNull(action);
        _action = action;
        _delay = ResolveDelay(delay);
    }

    /// <summary>保留中の実行をキャンセルし、遅延時間後に最後の要求だけを実行します。</summary>
    public void Request()
    {
        lock (_lock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _pending?.Cancel();
            _pending?.Dispose();
            _pending = new CancellationTokenSource();
            var pending = _pending;
            _generation++;
            _delayedActionGeneration = -1;
            _ = RunAsync(pending, _generation);
        }
    }

    /// <summary>保留中の実行をキャンセルします。</summary>
    public void CancelPending()
    {
        lock (_lock)
        {
            _generation++;
            _delayedActionGeneration = -1;
            _pending?.Cancel();
            _pending?.Dispose();
            _pending = null;
        }
    }

    /// <summary>保留中の実行をキャンセルし、処理を同期的に直ちに実行します。</summary>
    public void RunNow()
    {
        bool shouldRun;
        lock (_lock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            shouldRun = _delayedActionGeneration != _generation;
            _generation++;
            _delayedActionGeneration = -1;
            CancelPendingCore();
        }

        if (shouldRun)
        {
            _action(CancellationToken.None).GetAwaiter().GetResult();
        }
    }

    /// <summary>保留中の実行をキャンセルし、処理をキャンセル可能な非同期操作として直ちに実行します。</summary>
    /// <param name="cancellationToken">実行のキャンセル トークン。</param>
    public async Task RunNowAsync(CancellationToken cancellationToken = default)
    {
        bool shouldRun;
        lock (_lock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            shouldRun = _delayedActionGeneration != _generation;
            _generation++;
            _delayedActionGeneration = -1;
            CancelPendingCore();
        }

        if (shouldRun)
        {
            await _action(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        lock (_lock)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _generation++;
            _delayedActionGeneration = -1;
            CancelPendingCore();
        }
    }

    /// <summary>遅延時間経過後に処理を実行します。</summary>
    private async Task RunAsync(CancellationTokenSource pending, long generation)
    {
        try
        {
            await Task.Delay(_delay, pending.Token).ConfigureAwait(false);

            Task actionTask;
            lock (_lock)
            {
                if (_disposed ||
                    _generation != generation ||
                    !ReferenceEquals(_pending, pending) ||
                    pending.IsCancellationRequested)
                {
                    return;
                }

                _delayedActionGeneration = generation;
                actionTask = _action(pending.Token);
            }

            await actionTask.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // 後続の要求または Dispose により遅延実行がキャンセルされた場合は正常終了です。
        }
        finally
        {
            lock (_lock)
            {
                if (ReferenceEquals(_pending, pending))
                {
                    pending.Dispose();
                    _pending = null;
                }
            }
        }
    }

    /// <summary>保留中の実行をロック内でキャンセルします。</summary>
    private void CancelPendingCore()
    {
        _pending?.Cancel();
        _pending?.Dispose();
        _pending = null;
    }

    /// <summary>遅延時間を正規化します。</summary>
    private static TimeSpan ResolveDelay(TimeSpan? delay)
        => delay is { } value && value >= TimeSpan.Zero ? value : DefaultDelay;
}
