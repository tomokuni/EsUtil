using EsUtil.Platform.Core.Common;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Common;

/// <summary><see cref="DebounceTimer"/> の遅延実行とキャンセルを検証します。</summary>
public class DebounceTimerTests
{
    /// <summary>連続した要求は最後の要求だけを実行します。</summary>
    [Fact]
    internal async Task Request_連続した要求は最後の要求だけ実行する()
    {
        var count = 0;
        using var timer = new DebounceTimer(() => count++, TimeSpan.FromMilliseconds(30));

        timer.Request();
        await Task.Delay(TimeSpan.FromMilliseconds(10), TestContext.Current.CancellationToken);
        timer.Request();

        await Task.Delay(TimeSpan.FromMilliseconds(80), TestContext.Current.CancellationToken);

        Assert.Equal(1, count);
    }

    /// <summary>保留中の実行をキャンセルした場合は処理を実行しません。</summary>
    [Fact]
    internal async Task CancelPending_保留中の実行をキャンセルする()
    {
        var count = 0;
        using var timer = new DebounceTimer(() => count++, TimeSpan.FromMilliseconds(30));

        timer.Request();
        timer.CancelPending();

        await Task.Delay(TimeSpan.FromMilliseconds(80), TestContext.Current.CancellationToken);

        Assert.Equal(0, count);
    }

    /// <summary>RunNowAsync は保留中の遅延実行をキャンセルして直ちに処理します。</summary>
    [Fact]
    internal async Task RunNowAsync_保留中の遅延実行をキャンセルして直ちに実行する()
    {
        var count = 0;
        using var timer = new DebounceTimer(() => count++, TimeSpan.FromMilliseconds(30));

        timer.Request();
        await timer.RunNowAsync(TestContext.Current.CancellationToken);

        await Task.Delay(TimeSpan.FromMilliseconds(80), TestContext.Current.CancellationToken);

        Assert.Equal(1, count);
    }

    /// <summary>遅延実行が開始済みの場合は直後に重複実行しないことを検証します。</summary>
    [Fact]
    internal async Task RunNowAsync_遅延実行の開始後は重複実行しない()
    {
        var count = 0;
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var timer = new DebounceTimer(
            () =>
            {
                Interlocked.Increment(ref count);
                started.TrySetResult();
            },
            TimeSpan.FromMilliseconds(10));

        timer.Request();
        await started.Task.WaitAsync(TestContext.Current.CancellationToken);

        await timer.RunNowAsync(TestContext.Current.CancellationToken);
        await Task.Delay(TimeSpan.FromMilliseconds(30), TestContext.Current.CancellationToken);

        Assert.Equal(1, count);
    }

    /// <summary>Dispose の後は要求を拒否します。</summary>
    [Fact]
    internal void Request_Dispose後は拒否する()
    {
        var timer = new DebounceTimer(static () => { });
        timer.Dispose();

        Assert.Throws<ObjectDisposedException>(timer.Request);
    }

    /// <summary>キャンセル トークン付きの処理はキャンセル後に実行しません。</summary>
    [Fact]
    internal async Task Request_キャンセルトークン付き処理をキャンセルする()
    {
        var count = 0;
        using var timer = new DebounceTimer(
            async token =>
            {
                await Task.Delay(TimeSpan.FromMilliseconds(10), token);
                count++;
            },
            TimeSpan.FromMilliseconds(30));

        timer.Request();
        timer.CancelPending();

        await Task.Delay(TimeSpan.FromMilliseconds(80), TestContext.Current.CancellationToken);

        Assert.Equal(0, count);
    }
}
