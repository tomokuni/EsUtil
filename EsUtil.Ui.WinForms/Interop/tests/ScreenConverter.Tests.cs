using EsUtil.Platform.Core.Geometry;
using EsUtil.Ui.WinForms.Interop.Coord;
using Xunit;

namespace EsUtil.Ui.WinForms.Interop.Tests;

/// <summary><see cref="ScreenConverter"/> のDIPと画面物理座標の変換テスト。</summary>
/// <remarks>ウィンドウやモニターを生成せず、座標の丸めと原点だけを検証する。</remarks>
public sealed class ScreenConverterTests
{
    /// <summary>原点をDPIの倍率で最小長さへせず0として変換する。</summary>
    [Theory]
    [InlineData(1.0)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    internal void ToPhysicalPoint_原点を0として変換する(double scaling)
    {
        var point = ScreenConverter.ToPhysicalPoint(new EsPoint(0, 0), scaling);

        Assert.Equal(new EsPointInt(0, 0), point);
    }

    /// <summary>DIP座標を物理座標へ変換し、割り戻せることを確認する。</summary>
    [Theory]
    [InlineData(1.0)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    internal void 往復_DIP座標を物理座標へ経由して戻せる(double scaling)
    {
        var original = new EsPoint(12.4, -20.6);

        var physical = ScreenConverter.ToPhysicalPoint(original, scaling);
        var restored = ScreenConverter.ToDipPoint(new System.Drawing.Point(physical.X, physical.Y), scaling);

        Assert.Equal(original.X, restored.X, 1.0);
        Assert.Equal(original.Y, restored.Y, 1.0);
    }

    [Fact]
    internal void ToPhysicalPoint_中間値は0から遠い側へ丸める()
    {
        var point = ScreenConverter.ToPhysicalPoint(new EsPoint(80.4, -80.4), 1.25);

        Assert.Equal(new EsPointInt(101, -101), point);
    }
}
