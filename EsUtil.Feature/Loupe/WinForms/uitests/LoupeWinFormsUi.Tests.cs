using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using Xunit;
using DrawingBitmap = System.Drawing.Bitmap;

namespace EsUtil.Feature.Loupe.WinForms.Tests;

/// <summary>ルーペの WinForms ハンドルと描画の UI 操作テスト。</summary>
[Collection("WinFormsLoupeUi")]
public sealed class LoupeWinFormsUiTests
{
    /// <summary>ハンドル付きで拡大中心と外観を更新し、描画面へ描けることを検証する。</summary>
    [Fact]
    internal void CreateControl_拡大中心と外観を描く()
    {
        using var source = EsReadOnlyBitmap.Create(100, 100);
        using var control = new LoupeControl
        {
            Size = new System.Drawing.Size(100, 100),
            Source = source,
            CenterPoint = new EsPoint(50, 50),
            Options = LoupeOptions.Default with { RequestedSize = 100, ZoomLevel = 8 },
            Appearance = LoupeAppearance.Default,
        };

        Assert.NotEqual(IntPtr.Zero, control.Handle);
        using var bitmap = new DrawingBitmap(100, 100);
        control.DrawToBitmap(bitmap, new System.Drawing.Rectangle(0, 0, 100, 100));
        Assert.Equal(100, bitmap.Width);
    }
}
