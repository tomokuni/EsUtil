using Xunit;

namespace EsUtil.Feature.Thumbnail.WinUI3.Tests;

/// <summary><see cref="ThumbnailControl"/> の公開操作と、一覧の配置・省略表示を検証する。</summary>
/// <remarks>ウィンドウを生成せず、項目の追加・選択・スクロール先・名前の省略規則を固定する。</remarks>
public sealed class ThumbnailControlTests
{
    /// <summary>項目の追加、選択、画像・名前、スクロール、再配置の入口を持つことを検証する。</summary>
    [Fact]
    internal void 公開API_項目選択スクロール配置の入口を持つ()
    {
        var type = typeof(ThumbnailControl);

        Assert.NotNull(type.GetProperty(nameof(ThumbnailControl.ItemCount)));
        Assert.NotNull(type.GetProperty(nameof(ThumbnailControl.SelectedIndex)));
        Assert.NotNull(type.GetProperty(nameof(ThumbnailControl.VisibleRange)));
        Assert.NotNull(type.GetProperty(nameof(ThumbnailControl.Options)));
        Assert.NotNull(type.GetProperty(nameof(ThumbnailControl.Appearance)));
        Assert.NotNull(type.GetMethod(nameof(ThumbnailControl.Add)));
        Assert.NotNull(type.GetMethod(nameof(ThumbnailControl.SetImage)));
        Assert.NotNull(type.GetMethod(nameof(ThumbnailControl.SetCaption)));
        Assert.NotNull(type.GetMethod(nameof(ThumbnailControl.ScrollToIndex)));
        Assert.NotNull(type.GetMethod(nameof(ThumbnailControl.RefreshLayout)));
        Assert.NotNull(type.GetMethod(nameof(ThumbnailControl.GetSlotBounds)));
        Assert.NotNull(type.GetMethod(nameof(ThumbnailControl.ClearItems)));
    }

    /// <summary>項目の矩形とスクロール先の範囲を求められることを検証する。</summary>
    [Fact]
    internal void Layout_可視範囲とスクロール先を求める()
    {
        var heights = Enumerable.Repeat(96.0, 100).ToArray();
        var layout = ThumbnailCore.ResolveLayout(300, 96, heights);

        Assert.True(layout.Count > 0);
        Assert.True(layout.Columns > 0);
        Assert.True(layout.GetVisibleRange(0, 200).Count < layout.Count);
        Assert.True(layout.GetVisibleRange(layout.GetSlot(90).Y, 200).Count > 0);
    }

    /// <summary>範囲外の項目は空の矩形を返すことを検証する。</summary>
    [Fact]
    internal void GetSlot_範囲外は空を返す()
    {
        var layout = ThumbnailCore.ResolveLayout(300, 96, [96, 96]);

        Assert.True(layout.GetSlot(-1).IsEmpty);
        Assert.True(layout.GetSlot(2).IsEmpty);
        Assert.True(layout.GetSlot(0).Width > 0);
    }

    /// <summary>長い名前は省略記号へ切り、ツールチップの差し替えを解決できることを検証する。</summary>
    [Fact]
    internal void Label_省略とツールチップを解決する()
    {
        var fit = ThumbnailPresenter.FitLabelText(
            "これはとても長い項目の名前です",
            50,
            24,
            12,
            false);

        Assert.True(fit.Contains("...", StringComparison.Ordinal));
        Assert.Equal(
            $"元の名前{Environment.NewLine}ホストの文言",
            ThumbnailPresenter.ResolveToolTipText("元の名前", "ホストの文言"));
    }

    /// <summary>項目の選択通知の値を保持することを検証する。</summary>
    [Fact]
    internal void ActivatedEventArgs_添字とタグを保持する()
    {
        var args = new ThumbnailActivatedEventArgs(7, "tag");

        Assert.Equal(7, args.Index);
        Assert.Equal("tag", args.Tag);
    }
}
