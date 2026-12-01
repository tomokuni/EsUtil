using EsUtil.Feature.TextRecognition.RapidOcr.Internal;
using EsUtil.Platform.Core.Geometry;
using Xunit;

namespace EsUtil.Feature.TextRecognition.RapidOcr.Tests;

/// <summary><see cref="RapidOcrDbPostProcessor"/> の検証。</summary>
public sealed class RapidOcrDbPostProcessorTests
{
    /// <summary>離れた 2 つの塊を別の領域として求めることを確認する。</summary>
    [Fact]
    internal void FindBoxes_splits_components()
    {
        const int width = 40;
        const int height = 20;
        // 左（2..6, 5..9）と右（20..24, 5..9）に文字らしさの高い塊を置く
        bool IsInk(int x, int y)
            => (x is >= 2 and <= 6 && y is >= 5 and <= 9) || (x is >= 20 and <= 24 && y is >= 5 and <= 9);

        var boxes = RapidOcrDbPostProcessor.FindBoxes(
            (x, y) => IsInk(x, y) ? 0.9f : 0.0f, width, height, 0.3, 1.0);

        Assert.Equal(2, boxes.Count);
        // 読み順は左から右（同じ行）
        Assert.True(boxes[0].Bounds.X < boxes[1].Bounds.X);
        Assert.True(boxes[0].Bounds.Width > 0);
    }

    /// <summary>小さすぎる塊を捨てることを確認する。</summary>
    [Fact]
    internal void FindBoxes_ignores_small_components()
    {
        var boxes = RapidOcrDbPostProcessor.FindBoxes(
            (x, y) => x == 5 && y == 5 ? 0.9f : 0.0f, 20, 20, 0.3, 1.0);

        Assert.Empty(boxes);
    }

    /// <summary>領域を面積と周長から広げることを確認する。</summary>
    [Fact]
    internal void Expand_grows_by_area_over_perimeter()
    {
        // 100x20 の領域を 1.5 倍で広げる: offset = 100 * 20 * 1.5 / (2 * 120) = 12.5
        var expanded = RapidOcrDbPostProcessor.Expand(100, 100, 100, 20, 1.5, 1000, 1000);

        Assert.Equal(new EsRectInt(87, 87, 126, 46), expanded);
    }

    /// <summary>広げても地図の外へはみ出さないことを確認する。</summary>
    [Fact]
    internal void Expand_clamps_to_map()
    {
        var expanded = RapidOcrDbPostProcessor.Expand(0, 0, 10, 10, 1.5, 10, 10);

        Assert.Equal(0, expanded.X);
        Assert.Equal(0, expanded.Y);
        Assert.True(expanded.Right <= 10);
        Assert.True(expanded.Bottom <= 10);
    }

    /// <summary>同じ行の領域を左から右へ並べることを確認する。</summary>
    [Fact]
    internal void SortReadingOrder_groups_rows()
    {
        var boxes = new List<RapidOcrTextBox>
        {
            new(new EsRectInt(300, 2, 50, 20), 0.9),
            new(new EsRectInt(10, 0, 50, 20), 0.9),
            new(new EsRectInt(10, 100, 50, 20), 0.9),
        };

        var ordered = RapidOcrDbPostProcessor.SortReadingOrder(boxes);

        Assert.Equal(10, ordered[0].Bounds.X);
        Assert.Equal(300, ordered[1].Bounds.X);
        Assert.Equal(100, ordered[2].Bounds.Y);
    }
}