using EsUtil.Feature.Loupe.Core.Internal;
using Xunit;

namespace EsUtil.Feature.Loupe.Tests.Core.Internal;

/// <summary><see cref="LoupeSelectionRefreshCoalescer"/> のフレーム集約を検証する。</summary>
public class LoupeSelectionRefreshCoalescerTests
{
    [Fact]
    internal void Request_連続要求を1回の実行へ集約する()
    {
        var coalescer = new LoupeSelectionRefreshCoalescer();
        var scheduled = 0;

        for (var i = 0; i < 1000; i++)
        {
            if (coalescer.Request())
            {
                scheduled++;
            }
        }

        coalescer.Complete();
        coalescer.Complete();

        Assert.Equal(1000, coalescer.RequestCount);
        Assert.Equal(1, scheduled);
        Assert.Equal(1, coalescer.ExecutionCount);
    }

    [Fact]
    internal void Complete_保留中でなければ実行回数を増やさない()
    {
        var coalescer = new LoupeSelectionRefreshCoalescer();

        coalescer.Complete();
        coalescer.Complete();

        Assert.Equal(0, coalescer.ExecutionCount);
    }

    [Fact]
    internal void Cancel_保留中の要求を解除する()
    {
        var coalescer = new LoupeSelectionRefreshCoalescer();

        Assert.True(coalescer.Request());
        coalescer.Cancel();

        Assert.True(coalescer.Request());
        coalescer.Complete();

        Assert.Equal(2, coalescer.RequestCount);
        Assert.Equal(1, coalescer.ExecutionCount);
    }
}
