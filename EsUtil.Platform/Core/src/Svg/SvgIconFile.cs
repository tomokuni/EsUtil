using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;

namespace EsUtil.Platform.Core.Svg;

/// <summary>SVG の図形から複数サイズのウィンドウ アイコン（ICO）を組み立てる。</summary>
/// <remarks>
/// <b>画素の作り方</b>: 表示ツリーに依存しない <see cref="SvgPathRasterizer"/> が形状から作り、
/// PNG への符号化は <see cref="EsImageCodec"/>（WIC）が担う。<br/>
/// <b>ICO の形式</b>: 各エントリの画像データを PNG で持つ形式（Windows Vista 以降が対応）。
/// 32bpp の DIB を自前で組み立てるより単純で、透過もそのまま保持できる。<br/>
/// <b>Windows 専用</b>: PNG の符号化に WIC を使う。
/// </remarks>
public static class SvgIconFile
{
    /// <summary>SVG の図形から ICO のバイト列を組み立てる。</summary>
    /// <param name="figures">アイコンの図形（SVG の viewBox 座標）。</param>
    /// <param name="sizes">含める画像の一辺（ピクセル）。 1 以上。</param>
    /// <param name="argb">塗りの色（<c>0xAARRGGBB</c>）。</param>
    /// <returns>ICO のバイト列。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="figures"/> または <paramref name="sizes"/> が null の場合。</exception>
    /// <exception cref="ArgumentException"><paramref name="sizes"/> が空の場合、または 256 を超えるサイズを含む場合。</exception>
    /// <remarks>ICO の 1 エントリの幅・高さは 1 バイトで表すため、256 は 0 と書く。 256 を超えるサイズは表せない。</remarks>
    public static byte[] CreateIco(IReadOnlyList<SvgPathFigure> figures, IReadOnlyList<int> sizes, uint argb)
    {
        ArgumentNullException.ThrowIfNull(figures);
        ArgumentNullException.ThrowIfNull(sizes);
        if (sizes.Count == 0)
        {
            throw new ArgumentException("ICO に含めるサイズがありません。", nameof(sizes));
        }

        var images = new List<byte[]>(sizes.Count);
        foreach (var size in sizes)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(size, 256, nameof(sizes));
            var pixels = SvgPathRasterizer.Rasterize(figures, size, argb);
            images.Add(EsImageCodec.Encode(pixels, new EsSizeInt(size, size), EsImageFileFormat.Png));
        }

        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);

        // ICONDIR（予約 0 / 種別 1 = アイコン / エントリ数）
        writer.Write((ushort)0);
        writer.Write((ushort)1);
        writer.Write((ushort)images.Count);

        // ICONDIRENTRY は 16 バイト固定。 画像データの後ろにまとめて置くため、先にオフセットを計算する
        var offset = 6 + (16 * images.Count);
        for (var i = 0; i < images.Count; i++)
        {
            var size = sizes[i];

            // 256 は 1 バイトで表せないため 0 と書く（ICO の仕様）
            writer.Write((byte)(size >= 256 ? 0 : size));
            writer.Write((byte)(size >= 256 ? 0 : size));
            writer.Write((byte)0);   // パレット数
            writer.Write((byte)0);   // 予約
            writer.Write((ushort)1); // プレーン数
            writer.Write((ushort)32);
            writer.Write(images[i].Length);
            writer.Write(offset);
            offset += images[i].Length;
        }

        foreach (var image in images)
        {
            writer.Write(image);
        }

        writer.Flush();
        return stream.ToArray();
    }
}
