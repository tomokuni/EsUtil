using EsUtil.Platform.Core.Geometry;
using Xunit;
using DrawingBitmap = System.Drawing.Bitmap;

namespace EsUtil.Feature.Marquee.WinForms.Tests;

/// <summary>マーキー選択の WinForms ハンドルと描画の UI 操作テスト。</summary>
[Collection("WinFormsMarqueeUi")]
public sealed class MarqueeWinFormsUiTests
{
    /// <summary>ハンドル付きで選択を確定・キャンセルでき、描画面へ描けることを検証する。</summary>
    [Fact]
    internal void CreateControl_選択を確定キャンセルして描く()
    {
        using var control = new MarqueeControl
        {
            Size = new System.Drawing.Size(200, 120),
            Appearance = MarqueeAppearance.Default,
        };
        control.SetSelection(new EsRect(20, 20, 80, 50));

        Assert.True(control.HasSelection);
        Assert.NotEqual(IntPtr.Zero, control.Handle);
        using var bitmap = new DrawingBitmap(200, 120);
        control.DrawToBitmap(bitmap, new System.Drawing.Rectangle(0, 0, 200, 120));

        control.RequestConfirm();
        Assert.False(control.HasSelection);

        control.SetSelection(new EsRect(10, 10, 40, 30));
        control.RequestCancel();
        Assert.False(control.HasSelection);
    }
}
