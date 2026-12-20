using System.Buffers.Binary;
using EsUtil.Platform.Core.Imaging;

namespace EsUtil.Platform.Core.Native.Win;

/// <summary>クリップボードの画像（<c>CF_DIB</c>）の内容を解釈し、DIB のバイト列を組み立てる。</summary>
/// <remarks>
/// <b>クリップボードの開閉・移動可能メモリ・所有権の移動は <see cref="WinClipboard"/> が単一所有する</b>（<see cref="WinClipboard.TryReadDib"/> / <see cref="WinClipboard.TryWriteDib"/>）。<br/>
/// <b>内容の解釈（BITMAPINFOHEADER の解析）と DIB の組み立ては本クラスが行う</b>（32 / 24 / 16 / 8 bpp・上下反転の有無）。<br/>
/// <b>画素の形式はコアの画像に合わせる</b>: 読み取りはアルファ乗算済みの BGRA8888 へ直し、書き込みは乗算を解いた BGRA8888 から組む。<br/>
/// 失敗は例外にせず戻り値で表す（他アプリがクリップボードを使用中・内容が画像の形式として解釈できない場合がある）。
/// </remarks>
internal static class WinClipboardDib
{
    /// <summary>BITMAPINFOHEADER のサイズ（バイト）。</summary>
    private const int HeaderSize = 40;

    /// <summary>圧縮なし（<c>BI_RGB</c>）。</summary>
    private const uint BI_RGB = 0;

    /// <summary>カラー マスク付き（<c>BI_BITFIELDS</c>）。</summary>
    private const uint BI_BITFIELDS = 3;

    /// <summary>アルファ マスク付き（<c>BI_ALPHABITFIELDS</c>）。</summary>
    private const uint BI_ALPHABITFIELDS = 6;

    /// <summary>DIB メモリ（BITMAPINFOHEADER 先頭）を解析して画像を生成する。</summary>
    /// <param name="dibPointer">DIB メモリの先頭ポインター。</param>
    /// <returns>生成した画像（BGRA8888・アルファ乗算済み）。 解析できない場合は null。</returns>
    /// <remarks>クリップボードを使わずに解析だけを検証できるよう internal にする。</remarks>
    internal static unsafe EsBitmap? Decode(IntPtr dibPointer)
    {
        if (dibPointer == IntPtr.Zero)
        {
            return null;
        }

        var p = (byte*)dibPointer;
        var headerSize = *(int*)p;
        if (headerSize < HeaderSize)
        {
            return null;
        }

        var width = *(int*)(p + 4);
        var signedHeight = *(int*)(p + 8);
        var planes = *(ushort*)(p + 12);
        var bitCount = *(ushort*)(p + 14);
        var compression = *(uint*)(p + 16);
        var colorsUsed = *(uint*)(p + 32);

        if (width <= 0 || signedHeight == 0 || signedHeight == int.MinValue || planes != 1)
        {
            return null;
        }

        // JPEG / PNG の圧縮 DIB は画素の並びが異なるため対象外
        if (compression is not (BI_RGB or BI_BITFIELDS or BI_ALPHABITFIELDS))
        {
            return null;
        }

        // 対応するビット数は画素の 1 行を BGRA へ展開できるものだけにする
        if (bitCount is not (8 or 16 or 24 or 32))
        {
            return null;
        }

        var topDown = signedHeight < 0;
        var height = Math.Abs(signedHeight);
        var palette = p + headerSize;
        var pixel = palette;

        if (bitCount == 8)
        {
            var colors = colorsUsed > 0 ? colorsUsed : 256u;
            pixel += (int)colors * 4;
        }
        else if (headerSize == HeaderSize)
        {
            // BITMAPINFOHEADER（40 バイト）の直後に色マスクが続く形式がある（V4 以降のヘッダーはヘッダー内に持つ）
            if (compression == BI_BITFIELDS)
            {
                pixel += 12;
            }
            else if (compression == BI_ALPHABITFIELDS)
            {
                pixel += 16;
            }
        }

        var stride = (((long)width * bitCount) + 31) / 32 * 4;
        if (stride > int.MaxValue || stride * height > int.MaxValue)
        {
            return null;
        }

        var pixels = new byte[(long)width * height * 4];
        fixed (byte* destination = pixels)
        {
            for (var y = 0; y < height; y++)
            {
                var source = pixel + (y * stride);
                var target = destination + ((topDown ? y : height - 1 - y) * width * 4);

                switch (bitCount)
                {
                    case 32:
                        Copy32Bpp(source, target, width);
                        break;
                    case 24:
                        Copy24Bpp(source, target, width);
                        break;
                    case 16:
                        Copy16Bpp(source, target, width, compression == BI_RGB);
                        break;
                    case 8:
                        Copy8Bpp(source, target, width, (uint*)palette);
                        break;
                }
            }
        }

        return EsBitmap.FromPixelCopy(width, height, pixels);
    }

    /// <summary>画像を DIB（BITMAPINFOHEADER + 画素）のバイト列へ組み立てる。</summary>
    /// <param name="image">組み立てる画像（BGRA8888・アルファ乗算済み）。</param>
    /// <returns>DIB のバイト列（32bpp・圧縮なし・下から上）。 組み立てられない場合は空。</returns>
    /// <remarks>
    /// <b>下から上（<c>biHeight</c> が正値）にする</b>: 上から下（負値）は規格上は正しいが、
    /// 受け取る側が対応していないことがある（実測 2026-11-12: 上から下だと <c>System.Windows.Forms.Clipboard.GetImage</c> が null を返し、
    /// Avalonia の <c>TryGetBitmapAsync</c> も読めなかった。 下から上にすると両方で読めた）。<br/>
    /// <b>乗算を解いてから組む</b>: DIB の画素はアルファ乗算を前提としないため、コアの画像（乗算済み）を乗算なしの BGRA8888 へ直す。
    /// </remarks>
    internal static byte[] Encode(EsReadOnlyBitmap image)
    {
        ArgumentNullException.ThrowIfNull(image);

        var width = image.Width;
        var height = image.Height;
        if (width <= 0 || height <= 0 || width > int.MaxValue / 4)
        {
            return [];
        }

        var rowBytes = width * 4;
        var imageSize = (long)rowBytes * height;
        if (imageSize > int.MaxValue - HeaderSize)
        {
            return [];
        }

        var dib = new byte[HeaderSize + (int)imageSize];
        WriteHeader(dib.AsSpan(0, HeaderSize), width, height, (int)imageSize);

        var pixels = image.ReadOnlyPixels;
        for (var y = 0; y < height; y++)
        {
            var source = pixels.Slice(y * rowBytes, rowBytes);
            var destination = dib.AsSpan(HeaderSize + ((height - 1 - y) * rowBytes), rowBytes);
            CopyStraight(source, destination, width);
        }

        return dib;
    }

    /// <summary>乗算済みの 1 行を、乗算なしの BGRA8888 へ直して書き込む。</summary>
    /// <param name="source">乗算済みの画素の行。</param>
    /// <param name="destination">書き込み先の行。</param>
    /// <param name="width">幅（ピクセル）。</param>
    private static void CopyStraight(ReadOnlySpan<byte> source, Span<byte> destination, int width)
    {
        for (var x = 0; x < width; x++)
        {
            var offset = x * 4;
            var alpha = source[offset + 3];
            if (alpha is 0 or 255)
            {
                source.Slice(offset, 4).CopyTo(destination.Slice(offset, 4));
                continue;
            }

            for (var channel = 0; channel < 3; channel++)
            {
                var value = (source[offset + channel] * 255) + (alpha / 2);
                destination[offset + channel] = (byte)Math.Min(255, value / alpha);
            }

            destination[offset + 3] = alpha;
        }
    }

    /// <summary>BITMAPINFOHEADER を書き込む。</summary>
    /// <param name="header">書き込み先（40 バイト）。</param>
    /// <param name="width">幅（ピクセル）。</param>
    /// <param name="height">高さ（ピクセル）。</param>
    /// <param name="imageSize">画素データのバイト数。</param>
    /// <remarks>高さは正値（下から上）にする（<see cref="Encode"/> の注記を参照）。</remarks>
    private static void WriteHeader(Span<byte> header, int width, int height, int imageSize)
    {
        BinaryPrimitives.WriteInt32LittleEndian(header[0..], HeaderSize);
        BinaryPrimitives.WriteInt32LittleEndian(header[4..], width);
        BinaryPrimitives.WriteInt32LittleEndian(header[8..], height);
        BinaryPrimitives.WriteInt16LittleEndian(header[12..], 1);
        BinaryPrimitives.WriteInt16LittleEndian(header[14..], 32);
        BinaryPrimitives.WriteUInt32LittleEndian(header[16..], BI_RGB);
        BinaryPrimitives.WriteUInt32LittleEndian(header[20..], (uint)imageSize);
        BinaryPrimitives.WriteInt32LittleEndian(header[24..], 0);
        BinaryPrimitives.WriteInt32LittleEndian(header[28..], 0);
        BinaryPrimitives.WriteUInt32LittleEndian(header[32..], 0);
        BinaryPrimitives.WriteUInt32LittleEndian(header[36..], 0);
    }

    /// <summary>32bpp（BGRA）の 1 行をコピーする（アルファ乗算済みへ直す）。</summary>
    private static unsafe void Copy32Bpp(byte* source, byte* target, int width)
    {
        for (var x = 0; x < width; x++)
        {
            var offset = x * 4;
            // アルファが 0 の環境（BI_RGB）は不透明として扱う
            var alpha = source[offset + 3];
            alpha = alpha == 0 ? (byte)255 : alpha;
            target[offset] = Premultiply(source[offset], alpha);
            target[offset + 1] = Premultiply(source[offset + 1], alpha);
            target[offset + 2] = Premultiply(source[offset + 2], alpha);
            target[offset + 3] = alpha;
        }
    }

    /// <summary>色成分をアルファで乗算する。</summary>
    private static byte Premultiply(byte value, byte alpha)
    {
        if (alpha == 255)
        {
            return value;
        }

        return alpha == 0 ? (byte)0 : (byte)((value * alpha + 127) / 255);
    }

    /// <summary>24bpp（BGR）の 1 行を BGRA へ展開する。</summary>
    private static unsafe void Copy24Bpp(byte* source, byte* target, int width)
    {
        for (var x = 0; x < width; x++)
        {
            var offset = x * 4;
            target[offset] = source[x * 3];
            target[offset + 1] = source[(x * 3) + 1];
            target[offset + 2] = source[(x * 3) + 2];
            target[offset + 3] = 255;
        }
    }

    /// <summary>16bpp の 1 行を BGRA へ展開する。</summary>
    /// <param name="source">元の行。</param>
    /// <param name="target">書き込み先の行。</param>
    /// <param name="width">幅（ピクセル）。</param>
    /// <param name="isRgb555">true の場合は RGB555（圧縮なし）、false の場合は RGB565（マスク付き）。</param>
    private static unsafe void Copy16Bpp(byte* source, byte* target, int width, bool isRgb555)
    {
        for (var x = 0; x < width; x++)
        {
            var offset = x * 4;
            var value = *(ushort*)(source + (x * 2));
            if (isRgb555)
            {
                var r = (value >> 10) & 0x1F;
                var g = (value >> 5) & 0x1F;
                var b = value & 0x1F;
                target[offset] = (byte)((b << 3) | (b >> 2));
                target[offset + 1] = (byte)((g << 3) | (g >> 2));
                target[offset + 2] = (byte)((r << 3) | (r >> 2));
            }
            else
            {
                var r = (value >> 11) & 0x1F;
                var g = (value >> 5) & 0x3F;
                var b = value & 0x1F;
                target[offset] = (byte)((b << 3) | (b >> 2));
                target[offset + 1] = (byte)((g << 2) | (g >> 4));
                target[offset + 2] = (byte)((r << 3) | (r >> 2));
            }

            target[offset + 3] = 255;
        }
    }

    /// <summary>8bpp（パレット）の 1 行を BGRA へ展開する。</summary>
    private static unsafe void Copy8Bpp(byte* source, byte* target, int width, uint* palette)
    {
        for (var x = 0; x < width; x++)
        {
            var offset = x * 4;
            var color = palette[source[x]];
            target[offset] = (byte)color;
            target[offset + 1] = (byte)(color >> 8);
            target[offset + 2] = (byte)(color >> 16);
            target[offset + 3] = 255;
        }
    }
}
