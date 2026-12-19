using Xunit;

namespace EsUtil.Feature.Thumbnail.Tests;

/// <summary><see cref="ThumbnailLayoutResult"/> の仕様テスト（スクロール位置の解決）。</summary>
public class ThumbnailLayoutResultTests
{
    /// <summary>見えている項目は動かさず、切れている項目だけが見える位置へ動かすことを検証する。</summary>
    [Fact]
    internal void 切れている項目だけが見える位置へ動かす()
    {
        var presenter = new ThumbnailPresenter();
        var layout = presenter.ResolveLayout(300, 96, [96, 96, 96, 96, 96, 96]);

        // 先頭の項目は見えている（動かさない）
        Assert.Null(layout.ResolveScrollOffset(0, 0, 200));

        // 上へ切れている項目は上端を先頭へ合わせる
        var topCut = layout.GetSlot(1).Y + 20;
        Assert.Equal(layout.GetSlot(1).Y, layout.ResolveScrollOffset(1, topCut, 200));

        // 下へ切れている項目は下端を見えている高さの末尾へ合わせる
        Assert.Equal(layout.GetSlot(5).Bottom - 50, layout.ResolveScrollOffset(5, 0, 50));

        // 範囲外の添字は動かさない
        Assert.Null(layout.ResolveScrollOffset(-1, 0, 200));
        Assert.Null(layout.ResolveScrollOffset(layout.Count, 0, 200));
    }
}
