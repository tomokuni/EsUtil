using EsUtil.Platform.Core.Geometry;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Geometry;

/// <summary><see cref="EsLoupeOverlayRasterizer"/> の矩形ラスタ化テスト（UI 非依存・並列実行）。</summary>
public sealed class EsLoupeOverlayRasterizerTests
{
    [Fact]
    internal void EnumerateVisibleSegments_矩形の4辺をラスタ化する()
    {
        var segments = EsLoupeOverlayRasterizer.EnumerateVisibleSegments(
            new EsRect(10, 10, 20, 20),
            new EsPoint(0, 0),
            2,
            100,
            1,
            true,
            2,
            2);

        Assert.NotEmpty(segments);
        Assert.All(segments, segment => Assert.True(segment.Bounds.Width >= 1 || segment.Bounds.Height >= 1));
    }

    [Fact]
    internal void EnumerateVisibleSegments_ルーペ外は除外する()
    {
        var segments = EsLoupeOverlayRasterizer.EnumerateVisibleSegments(
            new EsRect(100, 100, 20, 20),
            new EsPoint(0, 0),
            2,
            16,
            1,
            true,
            2,
            2);

        Assert.Empty(segments);
    }

    [Fact]
    internal void EnumerateVisibleSegments_無効な入力は空になる()
    {
        Assert.Empty(EsLoupeOverlayRasterizer.EnumerateVisibleSegments(
            new EsRect(0, 0, 10, 10),
            new EsPoint(0, 0),
            0,
            64,
            1,
            false,
            1,
            1));
    }
}
