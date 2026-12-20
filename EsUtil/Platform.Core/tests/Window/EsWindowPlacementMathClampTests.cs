using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Window;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Window;

/// <summary><see cref="EsWindowPlacementMath.ClampToVisibleAreaOrOrigin"/> の表示領域内への補正ロジックを検証します。</summary>
public sealed class EsWindowPlacementMathClampTests
{
    /// <summary>プライマリモニタのみの表示領域（1920x1200）。</summary>
    private static readonly EsRect s_primaryArea = new(0, 0, 1920, 1200);

    /// <summary>全モニタの外接矩形（左側に負座標のモニタがある構成）。</summary>
    private static readonly EsRect s_multiMonitorArea = new(-1920, 0, 3840, 1200);

    /// <summary>補正対象のウィンドウサイズ（800x600）。</summary>
    private static readonly EsSize s_defaultWindowSize = new(800, 600);

    [Fact]
    internal void ClampToVisibleArea_領域内の位置はそのまま返す()
    {
        var result = EsWindowPlacementMath.ClampToVisibleAreaOrOrigin(new EsPoint(100, 200), s_defaultWindowSize, s_primaryArea);

        Assert.Equal(new EsPoint(100, 200), result);
    }

    [Fact]
    internal void ClampToVisibleArea_右にはみ出す場合は右端へ詰める()
    {
        var result = EsWindowPlacementMath.ClampToVisibleAreaOrOrigin(new EsPoint(1500, 100), s_defaultWindowSize, s_primaryArea);

        Assert.Equal(new EsPoint(1120, 100), result);
    }

    [Fact]
    internal void ClampToVisibleArea_下にはみ出す場合は下端へ詰める()
    {
        var result = EsWindowPlacementMath.ClampToVisibleAreaOrOrigin(new EsPoint(100, 900), s_defaultWindowSize, s_primaryArea);

        Assert.Equal(new EsPoint(100, 600), result);
    }

    [Fact]
    internal void ClampToVisibleArea_左にはみ出す場合は左端へ詰める()
    {
        var result = EsWindowPlacementMath.ClampToVisibleAreaOrOrigin(new EsPoint(-100, 100), s_defaultWindowSize, s_primaryArea);

        Assert.Equal(new EsPoint(0, 100), result);
    }

    [Fact]
    internal void ClampToVisibleArea_上にはみ出す場合は上端へ詰める()
    {
        var result = EsWindowPlacementMath.ClampToVisibleAreaOrOrigin(new EsPoint(100, -50), s_defaultWindowSize, s_primaryArea);

        Assert.Equal(new EsPoint(100, 0), result);
    }

    [Theory]
    [InlineData(2000, 100)]
    [InlineData(100, 1300)]
    [InlineData(-900, 100)]
    [InlineData(100, -700)]
    internal void ClampToVisibleArea_完全に領域外の場合は原点へ移動する(double x, double y)
    {
        var result = EsWindowPlacementMath.ClampToVisibleAreaOrOrigin(new EsPoint(x, y), s_defaultWindowSize, s_primaryArea);

        Assert.Equal(new EsPoint(0, 0), result);
    }

    [Theory]
    [InlineData(1920, 100)]
    [InlineData(100, 1200)]
    [InlineData(-800, 100)]
    internal void ClampToVisibleArea_境界で接する場合は重なりとみなさない(double x, double y)
    {
        var result = EsWindowPlacementMath.ClampToVisibleAreaOrOrigin(new EsPoint(x, y), s_defaultWindowSize, s_primaryArea);

        Assert.Equal(new EsPoint(0, 0), result);
    }

    [Fact]
    internal void ClampToVisibleArea_ウィンドウが領域より大きい場合は先頭へ寄せる()
    {
        var result = EsWindowPlacementMath.ClampToVisibleAreaOrOrigin(new EsPoint(100, 100), new EsSize(2400, 1400), s_primaryArea);

        Assert.Equal(new EsPoint(0, 0), result);
    }

    [Fact]
    internal void ClampToVisibleArea_負座標を含む領域内の位置はそのまま返す()
    {
        var result = EsWindowPlacementMath.ClampToVisibleAreaOrOrigin(new EsPoint(-1500, 100), s_defaultWindowSize, s_multiMonitorArea);

        Assert.Equal(new EsPoint(-1500, 100), result);
    }

    [Fact]
    internal void ClampToVisibleArea_負座標を含む領域の右端へ詰める()
    {
        var result = EsWindowPlacementMath.ClampToVisibleAreaOrOrigin(new EsPoint(1500, 100), s_defaultWindowSize, s_multiMonitorArea);

        Assert.Equal(new EsPoint(1120, 100), result);
    }
}
