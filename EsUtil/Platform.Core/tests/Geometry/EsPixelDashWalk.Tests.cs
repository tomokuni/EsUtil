using EsUtil.Platform.Core.Geometry;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Geometry;

/// <summary><see cref="EsPixelDashWalk"/> の仕様テスト。</summary>
public sealed class EsPixelDashWalkTests
{
    [Fact]
    internal void ForEach_水平辺を破線区間へ分割する()
    {
        var spans = new List<EsPixelDashSpan>();

        EsPixelDashWalk.ForEach(
            new EsPoint(0, 10),
            new EsPoint(6, 10),
            dashed: true,
            dashLength: 2,
            gapLength: 1,
            spans.Add);

        Assert.Equal(
            [
                new EsPixelDashSpan(true, 0, 2, 10, 0),
                new EsPixelDashSpan(true, 3, 5, 10, 1),
            ],
            spans);
    }

    [Fact]
    internal void ForEach_垂直辺を破線区間へ分割する()
    {
        var spans = new List<EsPixelDashSpan>();

        EsPixelDashWalk.ForEach(
            new EsPoint(10, 0),
            new EsPoint(10, 5),
            dashed: true,
            dashLength: 2,
            gapLength: 1,
            spans.Add);

        Assert.Equal(
            [
                new EsPixelDashSpan(false, 0, 2, 10, 0),
                new EsPixelDashSpan(false, 3, 5, 10, 1),
            ],
            spans);
    }

    [Fact]
    internal void ForEach_実線は1画素刻みで分割する()
    {
        var spans = new List<EsPixelDashSpan>();

        EsPixelDashWalk.ForEach(
            new EsPoint(0, 0),
            new EsPoint(3, 0),
            dashed: false,
            dashLength: 0,
            gapLength: 0,
            spans.Add);

        Assert.Equal(
            [
                new EsPixelDashSpan(true, 0, 1, 0, 0),
                new EsPixelDashSpan(true, 1, 2, 0, 1),
                new EsPixelDashSpan(true, 2, 3, 0, 2),
            ],
            spans);
    }

    [Fact]
    internal void ForEach_sinkがnullなら例外を送出する()
    {
        Assert.Throws<ArgumentNullException>(() =>
            EsPixelDashWalk.ForEach(
                new EsPoint(0, 0),
                new EsPoint(1, 0),
                dashed: true,
                dashLength: 1,
                gapLength: 1,
                null!));
    }
}
