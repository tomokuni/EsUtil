using System.Runtime.InteropServices;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Native.Win;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Native;

/// <summary><see cref="WinClipboardDib"/> の DIB の解析と組み立てのテスト。</summary>
/// <remarks>
/// クリップボードを開かずに解析（<see cref="WinClipboardDib.Decode"/>）と組み立て（<see cref="WinClipboardDib.Encode"/>）だけを検証する。<br/>
/// クリップボードの内容はアプリの外（他プロセス）が作るため、並び（上下反転・bpp）の取り違えは
/// 実際に貼り付けるまで気付けない。 DIB をメモリ上に組み立てて固定する。
/// </remarks>
public class WinClipboardDibTests
{
    /// <summary>BITMAPINFOHEADER のサイズ（バイト）。</summary>
    private const int HeaderSize = 40;

    /// <summary>32bpp ボトムアップの DIB を上下反転して読み取ることを検証する。</summary>
    [Fact]
    internal void Decode_32bppボトムアップのDIBを上下反転して読み取る()
    {
        // 2 x 2。 下の行を青、上の行を赤にして、上下が反転されないことを確かめる
        var dib = CreateDib(width: 2, height: 2, bitsPerPixel: 32, topDown: false, bottomRowBlue: true);

        try
        {
            using var image = WinClipboardDib.Decode(dib);

            Assert.NotNull(image);
            Assert.Equal(2, image.Width);
            Assert.Equal(2, image.Height);

            // 上端の画素は「上の行」（赤）でなければならない
            var top = image.GetPixel(0, 0);
            Assert.Equal(255, top.R);
            Assert.Equal(0, top.B);

            var bottom = image.GetPixel(0, 1);
            Assert.Equal(0, bottom.R);
            Assert.Equal(255, bottom.B);
        }
        finally
        {
            Marshal.FreeHGlobal(dib);
        }
    }

    /// <summary>24bpp の DIB を BGRA へ展開することを検証する。</summary>
    [Fact]
    internal void Decode_24bppのDIBをBGRAへ展開する()
    {
        var dib = CreateDib(width: 2, height: 2, bitsPerPixel: 24, topDown: true, bottomRowBlue: false);

        try
        {
            using var image = WinClipboardDib.Decode(dib);

            Assert.NotNull(image);
            var pixel = image.GetPixel(1, 1);
            // 上から下（topDown）の 24bpp は行の並びがそのまま。 1 行目は赤
            Assert.Equal(255, pixel.R);
            Assert.Equal(0, pixel.B);
            Assert.Equal(255, pixel.A);
        }
        finally
        {
            Marshal.FreeHGlobal(dib);
        }
    }

    /// <summary>32bpp の半透明の画素をアルファ乗算済みへ直すことを検証する。</summary>
    [Fact]
    internal void Decode_32bppの半透明の画素をアルファ乗算済みへ直す()
    {
        var dib = Marshal.AllocHGlobal(HeaderSize + 4);
        try
        {
            WriteHeader(dib, width: 1, bitsPerPixel: 32, signedHeight: 1, compression: 0);
            Marshal.WriteByte(dib, HeaderSize, 200);      // B
            Marshal.WriteByte(dib, HeaderSize + 1, 100);  // G
            Marshal.WriteByte(dib, HeaderSize + 2, 50);   // R
            Marshal.WriteByte(dib, HeaderSize + 3, 128);  // A

            using var image = WinClipboardDib.Decode(dib);

            Assert.NotNull(image);
            var pixel = image.GetPixel(0, 0);
            Assert.Equal(100, pixel.B);
            Assert.Equal(50, pixel.G);
            Assert.Equal(25, pixel.R);
            Assert.Equal(128, pixel.A);
        }
        finally
        {
            Marshal.FreeHGlobal(dib);
        }
    }

    /// <summary>32bpp のアルファが 0 の画素を不透明として扱うことを検証する。</summary>
    [Fact]
    internal void Decode_32bppのアルファ0は不透明として扱う()
    {
        var dib = Marshal.AllocHGlobal(HeaderSize + 4);
        try
        {
            WriteHeader(dib, width: 1, bitsPerPixel: 32, signedHeight: 1, compression: 0);
            Marshal.WriteByte(dib, HeaderSize, 10);
            Marshal.WriteByte(dib, HeaderSize + 1, 20);
            Marshal.WriteByte(dib, HeaderSize + 2, 30);
            Marshal.WriteByte(dib, HeaderSize + 3, 0);

            using var image = WinClipboardDib.Decode(dib);

            Assert.NotNull(image);
            var pixel = image.GetPixel(0, 0);
            Assert.Equal(10, pixel.B);
            Assert.Equal(20, pixel.G);
            Assert.Equal(30, pixel.R);
            Assert.Equal(255, pixel.A);
        }
        finally
        {
            Marshal.FreeHGlobal(dib);
        }
    }

    /// <summary>ヘッダーが短い場合は null を返すことを検証する。</summary>
    [Fact]
    internal void Decode_ヘッダーが短い場合はnullを返す()
    {
        var bytes = new byte[16];
        var dib = Marshal.AllocHGlobal(bytes.Length);
        try
        {
            Marshal.Copy(bytes, 0, dib, bytes.Length);
            Assert.Null(WinClipboardDib.Decode(dib));
        }
        finally
        {
            Marshal.FreeHGlobal(dib);
        }
    }

    /// <summary>未対応のビット数を null として扱うことを検証する。</summary>
    [Fact]
    internal void Decode_未対応のビット数はnullを返す()
    {
        var dib = CreateDib(width: 2, height: 2, bitsPerPixel: 32, topDown: false, bottomRowBlue: true);
        try
        {
            Marshal.WriteInt16(dib, 14, 1);
            Assert.Null(WinClipboardDib.Decode(dib));
        }
        finally
        {
            Marshal.FreeHGlobal(dib);
        }
    }

    /// <summary>組み立てた DIB を解析して同じ画素に戻ることを検証する。</summary>
    [Fact]
    internal void Encode_組み立てたDIBを解析して同じ画素に戻る()
    {
        using var bitmap = EsBitmap.Create(2, 2);
        bitmap.SetPixel(0, 0, b: 0, g: 0, r: 255, a: 255);
        bitmap.SetPixel(1, 0, b: 0, g: 0, r: 255, a: 255);
        bitmap.SetPixel(0, 1, b: 255, g: 0, r: 0, a: 255);
        bitmap.SetPixel(1, 1, b: 255, g: 0, r: 0, a: 255);
        bitmap.SetReadOnly();
        using var image = EsReadOnlyBitmap.FromBitmap(bitmap);

        var dib = WinClipboardDib.Encode(image);
        Assert.NotEmpty(dib);

        // 32bpp・圧縮なし・下から上（高さは正値）
        Assert.Equal(HeaderSize, BitConverter.ToInt32(dib, 0));
        Assert.Equal(2, BitConverter.ToInt32(dib, 4));
        Assert.Equal(2, BitConverter.ToInt32(dib, 8));
        Assert.Equal(32, BitConverter.ToInt16(dib, 14));

        var handle = GCHandle.Alloc(dib, GCHandleType.Pinned);
        try
        {
            using var decoded = WinClipboardDib.Decode(handle.AddrOfPinnedObject());
            Assert.NotNull(decoded);
            var top = decoded.GetPixel(0, 0);
            Assert.Equal(255, top.R);
            Assert.Equal(0, top.B);
            var bottom = decoded.GetPixel(0, 1);
            Assert.Equal(0, bottom.R);
            Assert.Equal(255, bottom.B);
        }
        finally
        {
            handle.Free();
        }
    }

    /// <summary>乗算済みの画素を乗算なしへ直して書き込むことを検証する。</summary>
    [Fact]
    internal void Encode_乗算済みの画素を乗算なしへ直す()
    {
        using var bitmap = EsBitmap.Create(1, 1);
        bitmap.SetPixel(0, 0, b: 100, g: 50, r: 25, a: 128);
        bitmap.SetReadOnly();
        using var image = EsReadOnlyBitmap.FromBitmap(bitmap);

        var dib = WinClipboardDib.Encode(image);

        // WinClipboardDib.Encode の乗算なし変換は (値 × 255 + α/2) ÷ α で丸める
        Assert.Equal(199, dib[HeaderSize]);
        Assert.Equal(100, dib[HeaderSize + 1]);
        Assert.Equal(50, dib[HeaderSize + 2]);
        Assert.Equal(128, dib[HeaderSize + 3]);
    }

    /// <summary>テスト用の DIB（BITMAPINFOHEADER + 画素）を組み立てる。</summary>
    /// <param name="width">幅（ピクセル）。</param>
    /// <param name="height">高さ（ピクセル）。</param>
    /// <param name="bitsPerPixel">1 ピクセルあたりのビット数（24 または 32）。</param>
    /// <param name="topDown">true の場合は上から下（<c>biHeight</c> が負値）。</param>
    /// <param name="bottomRowBlue">true の場合は下の行を青、上の行を赤にする。</param>
    /// <returns>確保した DIB メモリ（<see cref="Marshal.FreeHGlobal(IntPtr)"/> で解放する）。</returns>
    private static IntPtr CreateDib(int width, int height, int bitsPerPixel, bool topDown, bool bottomRowBlue)
    {
        var stride = ((width * bitsPerPixel) + 31) / 32 * 4;
        var size = HeaderSize + (stride * height);
        var dib = Marshal.AllocHGlobal(size);
        WriteHeader(dib, width, bitsPerPixel, topDown ? -height : height, compression: 0);

        var bytesPerPixel = bitsPerPixel / 8;
        for (var y = 0; y < height; y++)
        {
            // 上の行を赤・下の行を青にする（bottomRowBlue のとき）
            var isTopRow = topDown ? y == 0 : y == height - 1;
            var isRed = bottomRowBlue ? isTopRow : !isTopRow;

            for (var x = 0; x < width; x++)
            {
                var offset = HeaderSize + (y * stride) + (x * bytesPerPixel);
                Marshal.WriteByte(dib, offset, (byte)(isRed ? 0 : 255));     // B
                Marshal.WriteByte(dib, offset + 1, 0);                        // G
                Marshal.WriteByte(dib, offset + 2, (byte)(isRed ? 255 : 0));  // R
                if (bytesPerPixel == 4)
                {
                    Marshal.WriteByte(dib, offset + 3, 255);                  // A
                }
            }
        }

        return dib;
    }

    /// <summary>BITMAPINFOHEADER を書き込む。</summary>
    private static void WriteHeader(IntPtr dib, int width, int bitsPerPixel, int signedHeight, uint compression)
    {
        var stride = ((width * bitsPerPixel) + 31) / 32 * 4;
        Marshal.WriteInt32(dib, 0, HeaderSize);
        Marshal.WriteInt32(dib, 4, width);
        Marshal.WriteInt32(dib, 8, signedHeight);
        Marshal.WriteInt16(dib, 12, 1);
        Marshal.WriteInt16(dib, 14, (short)bitsPerPixel);
        Marshal.WriteInt32(dib, 16, (int)compression);
        Marshal.WriteInt32(dib, 20, stride * Math.Abs(signedHeight));
    }
}
