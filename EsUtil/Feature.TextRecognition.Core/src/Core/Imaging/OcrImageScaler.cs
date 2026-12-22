using System.Buffers;
using EsUtil.Platform.Core.Imaging;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Feature.TextRecognition.Core.Imaging;

/// <summary>認識へ渡す画像を作る（拡大・縮小と余白の埋めを行い、必要なら輪郭を強調する）。</summary>
/// <remarks>
/// <b>拡大にも対応する</b>（共通基盤の縮小 API は長辺の上限へ縮めるだけで、拡大できない）。
/// 補間は双線形である（PowerToys の高品質立方より単純だが、1.5 倍の拡大では差が出にくく、
/// 画素を 1 回走査するだけで済む）。<br/>
/// <b>画素はアルファ乗算済みの BGRA</b> である（共通基盤の画像と同じ並び）。 双線形の補間は
/// 乗算済みの値に対して行う（半透明の縁が暗くならない）。<br/>
/// <b>余白は背景色で埋める</b>（PowerToys と同じく元画像の左上の画素の色を使う）。<br/>
/// <b>強調は拡大したときだけ行う</b>（等倍では輪郭の差が無く、強めると文字の縁が濁るだけになる）。
/// </remarks>
internal static class OcrImageScaler
{
    /// <summary>強調で参照する近傍の半径（画素）。</summary>
    private const int SharpenRadius = 1;

    /// <summary>元画像を拡大・縮小し、余白を付けた画像を作る。</summary>
    /// <param name="source">元の画像（読み取り専用）。 破棄はしない。</param>
    /// <param name="width">出力の幅（ピクセル）。</param>
    /// <param name="height">出力の高さ（ピクセル）。</param>
    /// <param name="scaleX">横の倍率（1 より大きいと拡大）。</param>
    /// <param name="scaleY">縦の倍率（1 より大きいと拡大）。</param>
    /// <param name="offsetX">元画像を置く左端（余白の幅）。</param>
    /// <param name="offsetY">元画像を置く上端（余白の高さ）。</param>
    /// <param name="background">余白の色。</param>
    /// <param name="sharpenAmount">拡大したあとの輪郭の強調の強さ（0 は強調しない）。</param>
    /// <returns>生成した画像。 所有権は呼び出し側へ移る。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> が null の場合。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="width"/> または <paramref name="height"/> が 0 以下、
    /// または倍率が正でない場合。</exception>
    internal static EsBitmap Create(
        EsReadOnlyBitmap source,
        int width,
        int height,
        double scaleX,
        double scaleY,
        int offsetX,
        int offsetY,
        DrawingColor background,
        double sharpenAmount = 0)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(width, 0);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(height, 0);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(scaleX, 0);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(scaleY, 0);

        source.ThrowIfDisposed();

        var sourcePixels = source.ReadOnlyPixels;
        var sourceStride = source.Stride;
        var sourceWidth = source.Width;
        var sourceHeight = source.Height;

        // 背景はアルファ乗算済みで埋める（半透明の背景色はそのまま置くと縁が暗くなる）
        var alpha = background.A / 255d;
        var backgroundB = (byte)Math.Round(background.B * alpha);
        var backgroundG = (byte)Math.Round(background.G * alpha);
        var backgroundR = (byte)Math.Round(background.R * alpha);
        var backgroundA = background.A;

        var result = EsBitmap.Create(width, height);
        var destination = result.Pixels;
        var destinationStride = result.Stride;

        for (var y = 0; y < height; y++)
        {
            var row = y * destinationStride;
            var sourceY = ((y - offsetY) + 0.5) / scaleY - 0.5;
            for (var x = 0; x < width; x++)
            {
                var index = row + (x * 4);
                var sourceX = ((x - offsetX) + 0.5) / scaleX - 0.5;
                if (sourceX < -0.5 || sourceY < -0.5 || sourceX > sourceWidth - 0.5 || sourceY > sourceHeight - 0.5)
                {
                    destination[index] = backgroundB;
                    destination[index + 1] = backgroundG;
                    destination[index + 2] = backgroundR;
                    destination[index + 3] = backgroundA;
                    continue;
                }

                Sample(sourcePixels, sourceStride, sourceWidth, sourceHeight, sourceX, sourceY,
                    out var b, out var g, out var r, out var a);
                destination[index] = b;
                destination[index + 1] = g;
                destination[index + 2] = r;
                destination[index + 3] = a;
            }
        }

        if (sharpenAmount > 0 && (scaleX > 1 || scaleY > 1))
        {
            Sharpen(result, sharpenAmount);
        }

        return result;
    }

    /// <summary>輪郭を強調する（3×3 の平均との差を足すアンシャープ マスク）。</summary>
    /// <param name="image">対象の画像（書き換える）。</param>
    /// <param name="amount">強調の強さ（0〜2）。</param>
    /// <remarks>
    /// <b>色とアルファを別々に扱う</b>: 画素はアルファ乗算済みの BGRA であるため、色だけを強調する
    /// （アルファまで強めると縁が透ける）。 元の画素を別のバッファへ保持し、参照中に書き換えない。
    /// </remarks>
    private static void Sharpen(EsBitmap image, double amount)
    {
        var width = image.Width;
        var height = image.Height;
        var stride = image.Stride;
        var pixels = image.Pixels;
        var sourceLength = stride * height;
        var source = ArrayPool<byte>.Shared.Rent(sourceLength);
        try
        {
            pixels.CopyTo(source.AsSpan(0, sourceLength));

            var size = ((SharpenRadius * 2) + 1);
            var divisor = size * size;
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var index = (y * stride) + (x * 4);
                    for (var channel = 0; channel < 3; channel++)
                    {
                        var sum = 0;
                        for (var dy = -SharpenRadius; dy <= SharpenRadius; dy++)
                        {
                            var sy = Math.Clamp(y + dy, 0, height - 1);
                            for (var dx = -SharpenRadius; dx <= SharpenRadius; dx++)
                            {
                                var sx = Math.Clamp(x + dx, 0, width - 1);
                                sum += source[(sy * stride) + (sx * 4) + channel];
                            }
                        }

                        var center = source[index + channel];
                        var value = center + (amount * (center - (sum / (double)divisor)));
                        pixels[index + channel] = (byte)Math.Clamp((int)Math.Round(value), 0, 255);
                    }
                }
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(source, clearArray: false);
        }
    }

    /// <summary>双線形で 1 画素を読む。</summary>
    /// <param name="pixels">元の画素。</param>
    /// <param name="stride">元の行幅（バイト）。</param>
    /// <param name="width">元の幅。</param>
    /// <param name="height">元の高さ。</param>
    /// <param name="x">読み取る X 座標（画素の中心が整数）。</param>
    /// <param name="y">読み取る Y 座標（画素の中心が整数）。</param>
    /// <param name="b">青。</param>
    /// <param name="g">緑。</param>
    /// <param name="r">赤。</param>
    /// <param name="a">アルファ。</param>
    private static void Sample(
        ReadOnlySpan<byte> pixels,
        int stride,
        int width,
        int height,
        double x,
        double y,
        out byte b,
        out byte g,
        out byte r,
        out byte a)
    {
        var x0 = (int)Math.Floor(x);
        var y0 = (int)Math.Floor(y);
        var fx = x - x0;
        var fy = y - y0;
        var x1 = Math.Clamp(x0 + 1, 0, width - 1);
        var y1 = Math.Clamp(y0 + 1, 0, height - 1);
        x0 = Math.Clamp(x0, 0, width - 1);
        y0 = Math.Clamp(y0, 0, height - 1);

        var topLeft = (y0 * stride) + (x0 * 4);
        var topRight = (y0 * stride) + (x1 * 4);
        var bottomLeft = (y1 * stride) + (x0 * 4);
        var bottomRight = (y1 * stride) + (x1 * 4);

        b = Blend(pixels[topLeft], pixels[topRight], pixels[bottomLeft], pixels[bottomRight], fx, fy);
        g = Blend(pixels[topLeft + 1], pixels[topRight + 1], pixels[bottomLeft + 1], pixels[bottomRight + 1], fx, fy);
        r = Blend(pixels[topLeft + 2], pixels[topRight + 2], pixels[bottomLeft + 2], pixels[bottomRight + 2], fx, fy);
        a = Blend(pixels[topLeft + 3], pixels[topRight + 3], pixels[bottomLeft + 3], pixels[bottomRight + 3], fx, fy);
    }

    /// <summary>4 つの画素を双線形で混ぜる。</summary>
    /// <param name="topLeft">左上。</param>
    /// <param name="topRight">右上。</param>
    /// <param name="bottomLeft">左下。</param>
    /// <param name="bottomRight">右下。</param>
    /// <param name="fx">横の重み（0〜1）。</param>
    /// <param name="fy">縦の重み（0〜1）。</param>
    /// <returns>混ぜた値。</returns>
    private static byte Blend(byte topLeft, byte topRight, byte bottomLeft, byte bottomRight, double fx, double fy)
    {
        var top = (topLeft * (1 - fx)) + (topRight * fx);
        var bottom = (bottomLeft * (1 - fx)) + (bottomRight * fx);
        var value = (int)Math.Round((top * (1 - fy)) + (bottom * fy));
        return (byte)Math.Clamp(value, 0, 255);
    }
}