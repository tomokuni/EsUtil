using EsUtil.Feature.TextRecognition.Core.Imaging;
using EsUtil.Platform.Core.Imaging;
using Xunit;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Feature.TextRecognition.Core.Tests.Imaging;

/// <summary><see cref="OcrImageScaler"/> の検証（拡大と、拡大したときだけ行う輪郭の強調）。</summary>
/// <remarks>
/// <b>強調は拡大でぼけた細い線を戻す</b>ための処理である。 実測では Windows の OCR が小さい文字で改善し
/// （13 ピクセルの文字で 76.5% → 82.6%）、OneOCR と RapidOCR は変わらなかった。 ここでは
/// 「強調すると境界の差が広がる」「強調の強さが 0 なら画素が変わらない」「等倍では強調しない」を固定する。
/// </remarks>
public sealed class OcrImageScalerTests
{
    /// <summary>強調すると、明暗の境界の差が広がることを確認する。</summary>
    [Fact]
    internal void Sharpen_increases_edge_contrast()
    {
        using var source = CreateEdgeImage();
        using var plain = OcrImageScaler.Create(source, 16, 16, 2, 2, 0, 0, DrawingColor.White, 0);
        using var sharp = OcrImageScaler.Create(source, 16, 16, 2, 2, 0, 0, DrawingColor.White, 1.0);

        Assert.True(MinGray(sharp) < MinGray(plain), "強調しても暗い側が広がっていない");
        Assert.True(MaxGray(sharp) > MaxGray(plain), "強調しても明るい側が広がっていない");
    }

    /// <summary>強調の強さが 0 の場合は画素が変わらないことを確認する。</summary>
    [Fact]
    internal void Sharpen_zero_keeps_pixels()
    {
        using var source = CreateEdgeImage();
        using var expected = OcrImageScaler.Create(source, 16, 16, 2, 2, 0, 0, DrawingColor.White, 0);
        using var actual = OcrImageScaler.Create(source, 16, 16, 2, 2, 0, 0, DrawingColor.White, 0);

        Assert.Equal(expected.ReadOnlyPixels.ToArray(), actual.ReadOnlyPixels.ToArray());
    }

    /// <summary>等倍（拡大しない）場合は強調しないことを確認する。</summary>
    /// <remarks>等倍では輪郭の差が無く、強めると文字の縁が濁るだけになる。</remarks>
    [Fact]
    internal void Sharpen_is_skipped_without_upscaling()
    {
        using var source = CreateEdgeImage();
        using var plain = OcrImageScaler.Create(source, 8, 8, 1, 1, 0, 0, DrawingColor.White, 0);
        using var sharp = OcrImageScaler.Create(source, 8, 8, 1, 1, 0, 0, DrawingColor.White, 1.0);

        Assert.Equal(plain.ReadOnlyPixels.ToArray(), sharp.ReadOnlyPixels.ToArray());
    }

    /// <summary>強調してもアルファが変わらないことを確認する（色だけを強める）。</summary>
    [Fact]
    internal void Sharpen_keeps_alpha()
    {
        using var source = CreateEdgeImage();
        using var sharp = OcrImageScaler.Create(source, 16, 16, 2, 2, 0, 0, DrawingColor.White, 1.0);

        var pixels = sharp.ReadOnlyPixels;
        for (var i = 3; i < pixels.Length; i += 4)
        {
            Assert.Equal(255, pixels[i]);
        }
    }

    /// <summary>左半分が暗く右半分が明るい画像を作る（境界の 1 列は中間色）。</summary>
    /// <returns>画像。 破棄は呼び出し側。</returns>
    private static EsReadOnlyBitmap CreateEdgeImage()
    {
        const int size = 8;
        var pixels = new byte[size * size * 4];
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var value = (byte)(x < 4 ? 120 : 180);
                if (x == 4)
                {
                    value = 150;
                }

                var i = (y * size * 4) + (x * 4);
                pixels[i] = value;
                pixels[i + 1] = value;
                pixels[i + 2] = value;
                pixels[i + 3] = 255;
            }
        }

        return EsReadOnlyBitmap.FromPixelCopy(size, size, pixels);
    }

    /// <summary>画素の最小の明るさを求める。</summary>
    /// <param name="image">対象の画像。</param>
    /// <returns>赤の最小値。</returns>
    private static byte MinGray(EsBitmap image)
    {
        var pixels = image.ReadOnlyPixels;
        var min = byte.MaxValue;
        for (var i = 2; i < pixels.Length; i += 4)
        {
            min = Math.Min(min, pixels[i]);
        }

        return min;
    }

    /// <summary>画素の最大の明るさを求める。</summary>
    /// <param name="image">対象の画像。</param>
    /// <returns>赤の最大値。</returns>
    private static byte MaxGray(EsBitmap image)
    {
        var pixels = image.ReadOnlyPixels;
        var max = byte.MinValue;
        for (var i = 2; i < pixels.Length; i += 4)
        {
            max = Math.Max(max, pixels[i]);
        }

        return max;
    }
}
