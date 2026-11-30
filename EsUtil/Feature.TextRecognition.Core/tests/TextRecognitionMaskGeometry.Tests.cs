using EsUtil.Feature.TextRecognition.Core.Geometry;
using EsUtil.Platform.Core.Geometry;
using Xunit;

namespace EsUtil.Feature.TextRecognition.Core.Tests;

/// <summary><see cref="TextRecognitionMaskGeometry"/> の検証。</summary>
public sealed class TextRecognitionMaskGeometryTests
{
    private static readonly EsRect s_area = new(0, 0, 100, 100);

    /// <summary>穴が無い場合は覆わないことを確認する。</summary>
    [Fact]
    internal void Resolve_returns_empty_without_holes()
        => Assert.Empty(TextRecognitionMaskGeometry.Resolve(s_area, []));

    /// <summary>中央の穴を除いた領域を矩形の集まりで覆うことを確認する。</summary>
    [Fact]
    internal void Resolve_covers_area_except_hole()
    {
        var hole = new EsRect(40, 40, 20, 20);

        var rects = TextRecognitionMaskGeometry.Resolve(s_area, [hole]);

        Assert.NotEmpty(rects);
        var covered = rects.Sum(rect => rect.Width * rect.Height);
        Assert.Equal((100 * 100) - (20 * 20), covered, 3);
        Assert.All(rects, rect => Assert.False(rect.Intersect(hole).Width > 0 && rect.Intersect(hole).Height > 0));
    }

    /// <summary>領域全体を覆う穴では何も覆わないことを確認する。</summary>
    [Fact]
    internal void Resolve_returns_empty_when_hole_covers_area()
        => Assert.Empty(TextRecognitionMaskGeometry.Resolve(s_area, [s_area]));

    /// <summary>領域の外の穴は無視することを確認する。</summary>
    [Fact]
    internal void Resolve_ignores_hole_outside_area()
    {
        var rects = TextRecognitionMaskGeometry.Resolve(s_area, [new EsRect(200, 200, 10, 10)]);

        var covered = Assert.Single(rects);
        Assert.Equal(s_area, covered);
    }

    /// <summary>重なった穴をまとめて除くことを確認する。</summary>
    [Fact]
    internal void Resolve_merges_overlapping_holes()
    {
        var first = new EsRect(10, 10, 30, 30);
        var second = new EsRect(20, 20, 30, 30);

        var rects = TextRecognitionMaskGeometry.Resolve(s_area, [first, second]);

        var covered = rects.Sum(rect => rect.Width * rect.Height);
        // 2 つの 30x30 の穴が 10 ずれて重なる → 和は 40x40 ではなく 1400（30x30x2 - 20x20）
        var expected = (100 * 100) - 1400;
        Assert.Equal(expected, covered, 3);
    }
}
