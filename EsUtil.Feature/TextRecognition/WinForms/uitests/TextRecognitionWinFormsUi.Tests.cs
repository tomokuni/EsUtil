using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Ocr;
using Xunit;
using DrawingBitmap = System.Drawing.Bitmap;

namespace EsUtil.Feature.TextRecognition.WinForms.Tests;

/// <summary>文字認識重ね表示の WinForms ハンドルと描画の UI 操作テスト。</summary>
[Collection("WinFormsTextRecognitionUi")]
public sealed class TextRecognitionWinFormsUiTests
{
    /// <summary>ハンドル付きで選択範囲と計画を描けることを検証する。</summary>
    [Fact]
    internal void CreateControl_選択範囲と計画を描く()
    {
        using var control = new TextRecognitionControl
        {
            Size = new System.Drawing.Size(200, 80),
            Plan = new TextRecognitionDrawPlan(
                [new TextRecognitionDrawLine(new EsRect(0, 20, 200, 30), "文字認識", 20, 0, 20)],
                [],
                0),
        };

        Assert.NotEqual(IntPtr.Zero, control.Handle);
        using var bitmap = new DrawingBitmap(200, 80);
        control.DrawToBitmap(bitmap, new System.Drawing.Rectangle(0, 0, 200, 80));
        Assert.Equal(200, bitmap.Width);
    }

    /// <summary>実 OS のクリップボードへ選択文字をコピーできることを検証する。</summary>
    [Fact]
    internal void Clipboard_選択文字を実OSへコピーする()
    {
        TestHelper.SkipUnlessRealOsState("文字認識の実 OS のクリップボードを書き換える");

        TestHelper.RunSta(() =>
        {
            var previous = System.Windows.Forms.Clipboard.GetDataObject();
            try
            {
                var line = new TextRecognitionDocumentLine(
                    "文字",
                    new EsRectInt(10, 10, 40, 20),
                    [new TextRecognitionWord("文字", new EsRectInt(10, 10, 40, 20))]);
                var document = new TextRecognitionDocument(200, 80, "ja", "test", [line]);
                using var control = new TextRecognitionControl
                {
                    Document = document,
                };
                control.SelectAll();

                Assert.True(control.TryCopyAsync().GetAwaiter().GetResult());
                Assert.Equal("文字", System.Windows.Forms.Clipboard.GetText());
            }
            finally
            {
                if (previous is null)
                {
                    System.Windows.Forms.Clipboard.Clear();
                }
                else
                {
                    System.Windows.Forms.Clipboard.SetDataObject(previous, copy: true);
                }
            }
        });
    }
}
