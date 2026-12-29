using System.Runtime.InteropServices.WindowsRuntime;
using EsUtil.Platform.Core.Imaging;
using Microsoft.UI.Xaml.Media.Imaging;

namespace EsUtil.Ui.WinUI3.Interop.Imaging;

/// <summary>コア画像と WinUI 3 の <see cref="WriteableBitmap"/> を相互変換する。</summary>
public static class EsBitmapExtensions
{
    /// <summary>読み取り専用画像の画素をストリームへ書き込みます。</summary>
    /// <param name="bitmap">変換元の読み取り専用画像。</param>
    /// <param name="stream">画素を書き込むストリーム。</param>
    internal static void WritePixels(EsReadOnlyBitmap bitmap, Stream stream)
    {
        ArgumentNullException.ThrowIfNull(bitmap);
        ArgumentNullException.ThrowIfNull(stream);
        stream.Write(bitmap.ReadOnlyPixels);
    }

    /// <summary>コア画像を WinUI 3 の書き換え可能な画像へ変換します。</summary>
    /// <param name="bitmap">変換元の読み取り専用画像。</param>
    /// <returns>表示用に複製された <see cref="WriteableBitmap"/>。所有権は呼び出し側です。</returns>
    public static WriteableBitmap ToWinUIWriteableBitmap(this EsReadOnlyBitmap bitmap)
    {
        ArgumentNullException.ThrowIfNull(bitmap);

        var result = new WriteableBitmap(bitmap.Width, bitmap.Height);
        using var stream = result.PixelBuffer.AsStream();
        WritePixels(bitmap, stream);
        result.Invalidate();
        return result;
    }
}
