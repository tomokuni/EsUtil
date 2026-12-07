using System.Drawing.Drawing2D;
using EsUtil.Platform.Core.Svg;
using Xunit;

namespace EsUtil.Ui.WinForms.Interop.Tests;

/// <summary><see cref="SvgPathInterop"/> のテスト（SVG の図形から GDI+ のパスへの変換）。</summary>
/// <remarks>ウィンドウ（ハンドル）を必要としないため、オフスクリーンで図形の座標を検証できる。</remarks>
public sealed class SvgPathInteropTests
{
    /// <summary>絶対コマンドの図形が同じ座標のパスになることを検証する。</summary>
    [Fact]
    internal void ToGraphicsPath_絶対コマンドの図形を変換する()
    {
        using var path = SvgPathInterop.ToGraphicsPath("M1 2 L11 2 L11 12 Z");

        var bounds = path.GetBounds();
        Assert.Equal(1f, bounds.Left, 3);
        Assert.Equal(2f, bounds.Top, 3);
        Assert.Equal(11f, bounds.Right, 3);
        Assert.Equal(12f, bounds.Bottom, 3);
    }

    /// <summary>塗りの規則が交差の向き（nonzero）であることを検証する。</summary>
    [Fact]
    internal void ToGraphicsPath_塗りの規則が交差の向きである()
    {
        using var path = SvgPathInterop.ToGraphicsPath("M0 0 L1 0 L1 1 Z");

        Assert.Equal(FillMode.Winding, path.FillMode);
    }

    /// <summary>滑らかな 3 次ベジェ（S）と 2 次ベジェ（Q / T）が曲線として変換されることを検証する。</summary>
    [Fact]
    internal void ToGraphicsPath_曲線を含む図形を変換する()
    {
        using var path = SvgPathInterop.ToGraphicsPath("M0 0 C2 0 8 2 10 10 S18 20 20 30 Q30 40 40 30 T60 30");

        Assert.True(path.PointCount > 4);
        Assert.Equal(0f, path.GetBounds().Left, 3);
        Assert.Equal(60f, path.GetBounds().Right, 3);
    }

    /// <summary>アイコンの複数のパス データが 1 つのパスへまとまることを検証する。</summary>
    [Fact]
    internal void ToGraphicsPath_アイコンの複数のパスをまとめる()
    {
        var icon = new SvgIcon("test.svg", 24, 24, ["M0 0 L10 0 L10 10 Z", "M20 20 L30 20 L30 30 Z"], 0xFF000000);

        using var path = SvgPathInterop.ToGraphicsPath(icon);

        var bounds = path.GetBounds();
        Assert.Equal(0f, bounds.Left, 3);
        Assert.Equal(30f, bounds.Right, 3);
    }

    /// <summary>解析できないデータが空のパスになることを検証する（例外にしない）。</summary>
    /// <param name="data">パス データ。</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("M0")]
    [InlineData("M0 0 A1 1 0 0 1 2 2 Z")]
    internal void ToGraphicsPath_解析できないデータは空のパスになる(string? data)
    {
        using var path = SvgPathInterop.ToGraphicsPath(data);

        Assert.Equal(0, path.PointCount);
    }
}
