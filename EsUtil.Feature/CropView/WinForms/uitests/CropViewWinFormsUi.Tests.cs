using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using Xunit;
using DrawingBitmap = System.Drawing.Bitmap;

namespace EsUtil.Feature.CropView.WinForms.Tests;

/// <summary>画像切り出しビューの WinForms ハンドル・ズーム・選択・ルーペの UI 操作テスト。</summary>
[Collection("WinFormsCropViewUi")]
public sealed class CropViewWinFormsUiTests
{
    /// <summary>ハンドル付きでズーム・選択・ルーペを切り替え、描画面へ描けることを検証する。</summary>
    [Fact]
    internal void CreateControl_ズーム選択ルーペを描く()
    {
        using var source = EsReadOnlyBitmap.Create(200, 120);
        using var control = new CropViewControl
        {
            Size = new System.Drawing.Size(200, 120),
            Source = source,
        };
        control.SetSelection(new EsRect(20, 20, 80, 50));
        control.SetLoupePosition(new EsPoint(100, 60));
        control.ZoomIn();
        control.ZoomFit();

        Assert.True(control.HasSelection);
        Assert.True(control.IsLoupeVisible);
        Assert.NotEqual(IntPtr.Zero, control.Handle);
        using var bitmap = new DrawingBitmap(200, 120);
        control.DrawToBitmap(bitmap, new System.Drawing.Rectangle(0, 0, 200, 120));
    }
}
