using EsUtil.Platform.Core.Imaging;

namespace EsUtil.Feature.TextRecognition.RapidOcr.Internal;

/// <summary>ONNX へ画素を供給する画像（元画像を借用して双線形で読める）。</summary>
/// <remarks>
/// <b>並びは BGRA</b>である（共通基盤の画像と同じ）。 ONNX へは PaddleOCR と同じ <b>BGR</b> の順で渡す。<br/>
/// <b>拡大・縮小は双線形で行う</b>（PaddleOCR の <c>cv2.resize</c> に合わせる。 最近傍では小さい文字が崩れる）。
/// </remarks>
internal sealed class RapidOcrImage
{
    /// <summary>元画像。</summary>
    private readonly EsReadOnlyBitmap _source;

    /// <summary>幅を取得する。</summary>
    internal int Width { get; }

    /// <summary>高さを取得する。</summary>
    internal int Height { get; }

    /// <summary>読み取り専用の画像を借用する。</summary>
    /// <param name="source">元の画像。 破棄はしない。</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> が null の場合。</exception>
    private RapidOcrImage(EsReadOnlyBitmap source)
    {
        Width = source.Width;
        Height = source.Height;
        _source = source;
    }

    /// <summary>読み取り専用の画像を借用する画像を作る。</summary>
    /// <param name="source">元の画像。 破棄はしない。</param>
    /// <returns>元画像を借用する画像。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> が null の場合。</exception>
    internal static RapidOcrImage From(EsReadOnlyBitmap source)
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
        var pixels = _source.ReadOnlyPixels;
        var stride = _source.Stride;
        var x0 = (int)Math.Floor(x);
        var y0 = (int)Math.Floor(y);
        var tx = x - x0;
        var ty = y - y0;

        var x1 = Math.Clamp(x0 + 1, 0, Width - 1);
        var y1 = Math.Clamp(y0 + 1, 0, Height - 1);
        x0 = Math.Clamp(x0, 0, Width - 1);
        y0 = Math.Clamp(y0, 0, Height - 1);

        var topLeft = (y0 * stride) + (x0 * 4);
        var topRight = (y0 * stride) + (x1 * 4);
        var bottomLeft = (y1 * stride) + (x0 * 4);
        var bottomRight = (y1 * stride) + (x1 * 4);
        var leftWeight = 1 - tx;
        var rightWeight = tx;
        var topWeight = 1 - ty;
        var bottomWeight = ty;

        return (
            Blend(pixels, topLeft, topRight, bottomLeft, bottomRight, 0, leftWeight, rightWeight, topWeight, bottomWeight),
            Blend(pixels, topLeft, topRight, bottomLeft, bottomRight, 1, leftWeight, rightWeight, topWeight, bottomWeight),
            Blend(pixels, topLeft, topRight, bottomLeft, bottomRight, 2, leftWeight, rightWeight, topWeight, bottomWeight));
    }

    private static byte Blend(
        ReadOnlySpan<byte> pixels,
        int topLeft,
        int topRight,
        int bottomLeft,
        int bottomRight,
        int offset,
        double leftWeight,
        double rightWeight,
        double topWeight,
        double bottomWeight)
    {
        var value = ((pixels[topLeft + offset] * leftWeight) + (pixels[topRight + offset] * rightWeight)) * topWeight
            + ((pixels[bottomLeft + offset] * leftWeight) + (pixels[bottomRight + offset] * rightWeight)) * bottomWeight;
        return (byte)Math.Clamp((int)Math.Round(value), 0, 255);
    }
}