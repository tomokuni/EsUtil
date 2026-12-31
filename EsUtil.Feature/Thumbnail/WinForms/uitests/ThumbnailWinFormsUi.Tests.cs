using Xunit;
using DrawingBitmap = System.Drawing.Bitmap;

namespace EsUtil.Feature.Thumbnail.WinForms.Tests;

/// <summary>サムネイル一覧の WinForms ハンドル・スクロール・描画の UI 操作テスト。</summary>
[Collection("WinFormsThumbnailUi")]
public sealed class ThumbnailWinFormsUiTests
{
    /// <summary>ハンドル付きで項目をスクロールし、描画面へ描けることを検証する。</summary>
    [Fact]
    internal void CreateControl_項目をスクロールして描く()
    {
        using var control = new ThumbnailControl
        {
            Size = new System.Drawing.Size(200, 120),
            ImageWidth = 64,
        };
        for (var i = 0; i < 20; i++)
        {
            control.Add(null, $"項目{i}");
        }

        Assert.NotEqual(IntPtr.Zero, control.Handle);
        control.RefreshLayout();
        control.ScrollToIndex(15);

        Assert.True(control.VisibleRange.First <= 15);
        Assert.True(control.VisibleRange.Last >= 15);
        using var bitmap = new DrawingBitmap(200, 120);
        control.DrawToBitmap(bitmap, new System.Drawing.Rectangle(0, 0, 200, 120));
    }
}
