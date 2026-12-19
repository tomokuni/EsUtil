using System.Reflection;
using EsUtil.Ui.MewUI.Interop.Imaging;
using Xunit;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Ui.MewUI.Interop.Tests;

/// <summary><see cref="ImageBinding"/> の変換結果の解放テスト。</summary>
public class ImageBindingTests
{
    [Fact]
    internal void Resolve_同じ参照の画像が破棄されたら保持中の参照を解放する()
    {
        var bitmap = TestHelper.CreateBitmap(2, 2, DrawingColor.Red);
        using var binding = new ImageBinding();
        try
        {
            var source = typeof(ImageBinding).GetField("_source", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(source);
            source.SetValue(binding, bitmap);
            bitmap.Dispose();

            Assert.Null(binding.Resolve(bitmap));
            Assert.Null(source.GetValue(binding));
        }
        finally
        {
            bitmap.Dispose();
        }
    }
}
