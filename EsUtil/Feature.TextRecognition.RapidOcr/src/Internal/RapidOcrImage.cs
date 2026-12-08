using EsUtil.Platform.Core.Imaging;

namespace EsUtil.Feature.TextRecognition.RapidOcr.Internal;

/// <summary>ONNX へ渡すために画素を密な配列へ写した画像（双線形で読める）。</summary>
/// <remarks>
/// <b>並びは BGRA</b>である（共通基盤の画像と同じ）。 ONNX へは PaddleOCR と同じ <b>BGR</b> の順で渡す
/// （実測 2026-12-01: RGB の順で渡すと認識結果が崩れた）。<br/>
/// <b>拡大・縮小は双線形で行う</b>（PaddleOCR の <c>cv2.resize</c> に合わせる。 最近傍では小さい文字が崩れる）。
/// </remarks>
internal sealed class RapidOcrImage
{
    /// <summary>画素（BGRA・行の余白なし）。</summary>
    private readonly byte[] _pixels;

    /// <summary>幅を取得する。</summary>
    internal int Width { get; }

    /// <summary>高さを取得する。</summary>
    internal int Height { get; }

    /// <summary>読み取り専用の画像から写す。</summary>
    /// <param name="source">元の画像。 破棄はしない。</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> が null の場合。</exception>
    private RapidOcrImage(EsReadOnlyBitmap source)
    {
        Width = source.Width;
        Height = source.Height;
        _pixels = new byte[Width * Height * 4];

        var pixels = source.ReadOnlyPixels;
        var stride = source.Stride;
        var rowBytes = Width * 4;
        for (var y = 0; y < Height; y++)
        {
            pixels.Slice(y * stride, rowBytes).CopyTo(_pixels.AsSpan(y * rowBytes, rowBytes));
        }
    }

    /// <summary>読み取り専用の画像から写した画像を作る。</summary>
    /// <param name="source">元の画像。 破棄はしない。</param>
    /// <returns>写した画像。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> が null の場合。</exception>
    internal static RapidOcrImage CopyFrom(EsReadOnlyBitmap source)
    {
        ArgumentNullException.ThrowIfNull(source);
        source.ThrowIfDisposed();
        return new RapidOcrImage(source);
    }

    /// <summary>指定した位置の画素を双線形で読む。</summary>
    /// <param name="x">X 座標（画素の中心が整数）。</param>
    /// <param name="y">Y 座標（画素の中心が整数）。</param>
    /// <returns>青・緑・赤の値（0〜255）。</returns>
    internal (byte B, byte G, byte R) SampleBilinear(double x, double y)
    {
        var x0 = (int)Math.Floor(x);
        var y0 = (int)Math.Floor(y);
        var tx = x - x0;
        var ty = y - y0;

        var x1 = Math.Clamp(x0 + 1, 0, Width - 1);
        var y1 = Math.Clamp(y0 + 1, 0, Height - 1);
        x0 = Math.Clamp(x0, 0, Width - 1);
        y0 = Math.Clamp(y0, 0, Height - 1);

        var topLeft = ((y0 * Width) + x0) * 4;
        var topRight = ((y0 * Width) + x1) * 4;
        var bottomLeft = ((y1 * Width) + x0) * 4;
        var bottomRight = ((y1 * Width) + x1) * 4;
        var leftWeight = 1 - tx;
        var rightWeight = tx;
        var topWeight = 1 - ty;
        var bottomWeight = ty;

        return (Blend(0), Blend(1), Blend(2));

        byte Blend(int offset)
        {
            var value = ((_pixels[topLeft + offset] * leftWeight) + (_pixels[topRight + offset] * rightWeight)) * topWeight
                + ((_pixels[bottomLeft + offset] * leftWeight) + (_pixels[bottomRight + offset] * rightWeight)) * bottomWeight;
            return (byte)Math.Clamp((int)Math.Round(value), 0, 255);
        }
    }
}