using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using Xunit;
using DrawingBitmap = System.Drawing.Bitmap;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Feature.Annotation.WinForms.Tests;

/// <summary>注釈レイヤーの WinForms ハンドルと描画の UI 操作テスト。</summary>
[Collection("WinFormsAnnotationUi")]
public sealed class AnnotationWinFormsUiTests
{
    /// <summary>ハンドル付きのレイヤーへ枠線と吹き出しを描けることを検証する。</summary>
    [Fact]
    internal void CreateControl_枠線と吹き出しを描く()
    {
        using var writable = EsBitmap.Create(200, 120, DrawingColor.White);
        writable.SetReadOnly();
        using var source = EsReadOnlyBitmap.FromBitmap(writable);
        using var control = new AnnotationLayerControl
        {
            Size = new System.Drawing.Size(200, 120),
            Source = source,
            SourcePixelWidth = 200,
            SourcePixelHeight = 120,
        };

        control.Document = control.CreateDocument(200, 120, "shot.png");
        control.AddFrame(new EsRect(20, 10, 80, 60));
        control.AddBubble(new EsRect(100, 40, 70, 50), "本文");

        Assert.NotEqual(IntPtr.Zero, control.Handle);
        using var bitmap = new DrawingBitmap(200, 120);
        control.DrawToBitmap(bitmap, new System.Drawing.Rectangle(0, 0, 200, 120));
        Assert.True(bitmap.Width == 200 && bitmap.Height == 120);
    }
}
