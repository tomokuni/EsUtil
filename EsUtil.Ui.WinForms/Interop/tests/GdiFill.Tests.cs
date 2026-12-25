using EsUtil.Platform.Core.Geometry;
using EsUtil.Ui.WinForms.Interop.Imaging;
using Xunit;
using DrawingBrush = System.Drawing.SolidBrush;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Ui.WinForms.Interop.Tests;

/// <summary><see cref="GdiFill"/> のテスト（角丸の輪郭と塗り）。</summary>
/// <remarks>ウィンドウ（ハンドル）を必要としないため、オフスクリーンのビットマップ上で検証できる。</remarks>
public sealed class GdiFillTests
{
    private static readonly DrawingColor s_red = DrawingColor.FromArgb(255, 255, 0, 0);

    /// <summary>スレッドごとの共有ブラシを外部へ公開しないことを検証する。</summary>
    [Fact]
    internal void 公開API_ブラシを所有権として公開しない()
    {
        Assert.Null(typeof(GdiFill).GetMethod("GetBrush"));
    }

    /// <summary>角を丸めた輪郭では、角の画素が塗られないことを検証する。</summary>
    [Fact]
    internal void CreateRoundRect_角を丸める()
    {
        using var target = TestHelper.CreateTarget(40, 40);
        using var brush = new DrawingBrush(s_red);

        using var path = GdiFill.CreateRoundRect(new EsRect(0, 0, 40, 40), 12);
        target.Graphics.FillPath(brush, path);

        Assert.NotEqual(s_red, target.GetPixel(1, 1));
        Assert.Equal(s_red, target.GetPixel(20, 20));
    }

    /// <summary>半径が短辺の半分を超えても、輪郭が矩形の外へ出ないことを検証する。</summary>
    [Fact]
    internal void CreateRoundRect_半径が大きくても矩形の外へ出ない()
    {
        using var target = TestHelper.CreateTarget(40, 30);
        using var brush = new DrawingBrush(s_red);

        using var path = GdiFill.CreateRoundRect(new EsRect(5, 5, 30, 20), 1000);
        target.Graphics.FillPath(brush, path);

        Assert.NotEqual(s_red, target.GetPixel(5, 5));
        Assert.NotEqual(s_red, target.GetPixel(4, 4));
        Assert.Equal(s_red, target.GetPixel(20, 15));
    }

    /// <summary>半径 0 では四角形として角まで塗ることを検証する。</summary>
    [Fact]
    internal void CreateRoundRect_半径0は四角形()
    {
        using var target = TestHelper.CreateTarget(40, 40);
        using var brush = new DrawingBrush(s_red);

        using var path = GdiFill.CreateRoundRect(new EsRect(4, 4, 32, 32), 0);
        target.Graphics.FillPath(brush, path);

        Assert.Equal(s_red, target.GetPixel(4, 4));
        Assert.Equal(s_red, target.GetPixel(35, 35));
    }

    /// <summary>幅または高さが 0 の矩形では塗らないことを検証する（例外にしない）。</summary>
    [Fact]
    internal void RoundRect_幅0は塗らない()
    {
        using var target = TestHelper.CreateTarget(40, 40);

        GdiFill.FillRoundRect(target.Graphics, new EsRect(0, 0, 0, 20), 4, s_red);

        Assert.Equal(0, target.CountColor(0, 0, 40, 40, s_red));
    }
}
