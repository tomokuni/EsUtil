using Xunit;

namespace EsUtil.Feature.Thumbnail.WinUI3.Tests;

/// <summary>大量項目の可視範囲を WinUI 3 の仮想要素化へ反映する回帰テスト。</summary>
public class ThumbnailVirtualizationTests
{
    /// <summary>可視範囲とスクロール先の範囲が全項目より小さいことを検証する。</summary>
    [Fact]
    internal void 大量項目の可視範囲は全項目より小さい()
    {
        var heights = Enumerable.Repeat(96.0, 100).ToArray();
        var layout = ThumbnailCore.ResolveLayout(300, 96, heights);

        var first = layout.GetVisibleRange(0, 200);
        var scrolled = layout.GetVisibleRange(layout.GetSlot(90).Y, 200);

        Assert.True(first.Count < heights.Length);
        Assert.True(scrolled.Count > 0);
        Assert.True(scrolled.Count < heights.Length);
    }
}
