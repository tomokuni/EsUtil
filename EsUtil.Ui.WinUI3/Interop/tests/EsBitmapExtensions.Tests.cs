using EsUtil.Platform.Core.Imaging;
using EsUtil.Ui.WinUI3.Interop.Imaging;
using Xunit;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Ui.WinUI3.Interop.Tests;

/// <summary><see cref="EsBitmapExtensions"/> の WinUI 3 画像変換テスト。</summary>
public sealed class EsBitmapExtensionsTests
{
    /// <summary>読み取り専用画像の画素をストリームへ書き込むとバイト列が一致することを検証する。</summary>
    [Fact]
    internal void WritePixels_画素をストリームへ書く()
    {
        using var source = EsBitmap.Create(2, 2, DrawingColor.Red);
        source.SetReadOnly();
        using var read = EsReadOnlyBitmap.FromBitmap(source);
        using var stream = new MemoryStream();

        EsBitmapExtensions.WritePixels(read, stream);

        Assert.Equal(read.ReadOnlyPixels, stream.ToArray());
    }

    /// <summary>null の読み取り専用画像を WinUI 3 の表示用画像へ変換したときに例外を送出することを検証する。</summary>
    [Fact]
    internal void ToWinUIWriteableBitmap_nullではArgumentNullExceptionを送出する()
    {
        EsReadOnlyBitmap? read = null;

        Assert.Throws<ArgumentNullException>(() => read!.ToWinUIWriteableBitmap());
    }
}
