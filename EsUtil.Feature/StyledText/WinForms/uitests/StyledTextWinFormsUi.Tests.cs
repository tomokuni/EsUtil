using Xunit;
using DrawingBitmap = System.Drawing.Bitmap;

namespace EsUtil.Feature.StyledText.WinForms.Tests;

/// <summary>本文編集コントロールの WinForms ハンドルと描画の UI 操作テスト。</summary>
[Collection("WinFormsStyledTextUi")]
public sealed class StyledTextWinFormsUiTests
{
    /// <summary>ハンドル付きで編集・変換中文字列・選択を書いて描けることを検証する。</summary>
    [Fact]
    internal void CreateControl_編集と変換中文字列を描く()
    {
        using var control = new StyledTextControl
        {
            Size = new System.Drawing.Size(300, 100),
            RichTextValue = RichText.Create("あいう", TextDefaults.DefaultStyle),
        };

        control.BeginEdit();
        control.PreeditText = "変換";
        control.Select(1, 1);

        Assert.NotEqual(IntPtr.Zero, control.Handle);
        using var bitmap = new DrawingBitmap(300, 100);
        control.DrawToBitmap(bitmap, new System.Drawing.Rectangle(0, 0, 300, 100));
        Assert.True(bitmap.Width == 300 && bitmap.Height == 100);
    }

    /// <summary>実 OS のクリップボードへコピー・切り取り・貼り付けを行うことを検証する。</summary>
    [Fact]
    internal void Clipboard_コピー切り取り貼り付けを実OSへ行う()
    {
        TestHelper.SkipUnlessRealOsState("StyledText の実 OS のクリップボードを書き換える");

        TestHelper.RunSta(() =>
        {
            var previous = System.Windows.Forms.Clipboard.GetDataObject();
            try
            {
                using var control = new StyledTextControl
                {
                    RichTextValue = RichText.Create("abc", TextDefaults.DefaultStyle),
                };
                control.BeginEdit();
                control.SelectAll();

                Assert.True(control.TryCopyAsync().GetAwaiter().GetResult());
                Assert.Equal("abc", System.Windows.Forms.Clipboard.GetText());

                Assert.True(control.TryCutAsync().GetAwaiter().GetResult());
                Assert.Equal("", control.RichTextValue.PlainText);

                var pasted = control.PasteAsync().GetAwaiter().GetResult();
                Assert.Equal("abc", pasted);
                Assert.Equal("abc", control.RichTextValue.PlainText);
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
