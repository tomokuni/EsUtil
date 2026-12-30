using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using Xunit;
using DrawingBitmap = System.Drawing.Bitmap;

namespace EsUtil.Feature.AreaSelector.WinForms.Tests;

/// <summary>領域選択の WinForms ハンドル・ルーペ・描画の UI 操作テスト。</summary>
[Collection("WinFormsAreaSelectorUi")]
public sealed class AreaSelectorWinFormsUiTests
{
    /// <summary>ハンドル付きで選択とルーペを設定し、描画面へ描けることを検証する。</summary>
    [Fact]
    internal void CreateControl_選択とルーペを描く()
    {
        using var source = EsReadOnlyBitmap.Create(200, 120);
        using var control = new AreaSelectorControl
        {
            Size = new System.Drawing.Size(200, 120),
        };
        control.SetLoupeSource(source);
        control.SetLoupePosition(new EsPoint(100, 60));
        control.SetSelection(new EsRect(20, 20, 80, 50));

        Assert.True(control.HasSelection);
        Assert.True(control.IsLoupeVisible);
        Assert.NotEqual(IntPtr.Zero, control.Handle);
        using var bitmap = new DrawingBitmap(200, 120);
        control.DrawToBitmap(bitmap, new System.Drawing.Rectangle(0, 0, 200, 120));
    }
}
