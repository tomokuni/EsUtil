using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using Xunit;
using DrawingBitmap = System.Drawing.Bitmap;

namespace EsUtil.Feature.ZoomView.WinForms.Tests;

/// <summary>ズームビューの WinForms ハンドル・スクロールバー・描画の UI 操作テスト。</summary>
[Collection("WinFormsZoomViewUi")]
public sealed class ZoomViewWinFormsUiTests
{
    /// <summary>ハンドル付きでズームイン・パン・Fit・スクロールバー描画を実行できることを検証する。</summary>
    [Fact]
    internal void CreateControl_ズームパンFitを描く()
    {
        using var source = EsReadOnlyBitmap.Create(200, 100);
        using var control = new ZoomViewControl
        {
            Size = new System.Drawing.Size(200, 100),
            Source = source,
            IsCenterAlign = true,
        };

        Assert.True(control.IsFit);
        control.ZoomIn();
        Assert.False(control.IsFit);
        control.BeginPan(new EsPoint(100, 50));
        control.PanTo(new EsPoint(120, 60));
        control.EndPan();
        control.ZoomFit();

        Assert.True(control.IsFit);
        Assert.NotEqual(IntPtr.Zero, control.Handle);
        using var bitmap = new DrawingBitmap(200, 100);
        control.DrawToBitmap(bitmap, new System.Drawing.Rectangle(0, 0, 200, 100));
    }
}
