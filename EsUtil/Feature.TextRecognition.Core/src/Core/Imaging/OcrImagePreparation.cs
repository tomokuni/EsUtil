using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Feature.TextRecognition.Core.Imaging;

/// <summary>認識へ渡す画像の倍率・寸法・余白を決め、前処理した画像を作る（純粋な計算 + 1 枚の生成）。</summary>
/// <remarks>
/// <b>PowerToys（Text Extractor）と同じ方針</b>: 長辺の上限に収まるなら <c>1.5</c> 倍へ拡大してから認識する
/// （画面上の小さいフォントの認識率が上がる）。 収まらなければ等倍、それでも収まらなければ縮小する。
/// 最小の辺が 64 ピクセル未満の場合は余白で埋める（極端に小さい画像はエンジンの精度が落ちる）。<br/>
/// <b>倍率とずれを返す</b>: 認識結果の位置は前処理後の画像のピクセルであるため、呼び出し側は
/// <see cref="OcrPreparedImage.ToSource(EsRectInt)"/> で元画像の座標へ戻す。
/// </remarks>
internal static class OcrImagePreparation
{
    /// <summary>認識へ渡す画像を準備する。</summary>
    /// <param name="image">元の画像（読み取り専用）。 破棄はしない。</param>
    /// <param name="mode">取り出し方（<see cref="TextRecognitionMode.Word"/> 以外は拡大する）。</param>
    /// <param name="options">調整値。</param>
    /// <param name="maxDimension">エンジンが認識できる長辺の上限（0 は上限なし）。</param>
    /// <param name="sharpenAmount">拡大したあとの輪郭の強調の強さ（0 は強調しない）。</param>
    /// <returns>前処理した画像と、座標を戻すための倍率・ずれ。 <see cref="OcrPreparedImage.Image"/> の破棄は呼び出し側。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="image"/> が null の場合。</exception>
    /// <exception cref="InvalidOperationException">長辺の上限へ収められない場合。</exception>
    internal static OcrPreparedImage Prepare(
        EsReadOnlyBitmap image,
        TextRecognitionMode mode,
        TextRecognitionOptions options,
        int maxDimension,
        double sharpenAmount = 0)
    {
        ArgumentNullException.ThrowIfNull(image);
        var normalized = options.Normalize();

        var scale = SelectScale(image.Width, image.Height, mode, normalized, maxDimension);
        var (width, height, offsetX, offsetY) = ResolveOutputSize(
            image.Width, image.Height, scale, normalized.MinimumDimension, normalized.Padding);

        if (maxDimension > 0 && (width > maxDimension || height > maxDimension))
        {
            throw new InvalidOperationException(
                $"認識できる画像の上限（{maxDimension} ピクセル）に収められませんでした（{width}x{height}）。");
        }

        var background = image.Width > 0 && image.Height > 0 ? GetTopLeftColor(image) : DrawingColor.White;
        var prepared = OcrImageScaler.Create(
            image, width, height, scale, scale, offsetX, offsetY, background, sharpenAmount);

        return new OcrPreparedImage(prepared, scale, scale, offsetX, offsetY, image.Width, image.Height);
    }

    /// <summary>認識に使う倍率を選ぶ。</summary>
    /// <param name="width">元画像の幅（ピクセル）。</param>
    /// <param name="height">元画像の高さ（ピクセル）。</param>
    /// <param name="mode">取り出し方。</param>
    /// <param name="options">調整値（補正済み）。</param>
    /// <param name="maxDimension">長辺の上限（0 は上限なし）。</param>
    /// <returns>倍率（1 より大きいと拡大）。</returns>
    internal static double SelectScale(
        int width, int height, TextRecognitionMode mode, TextRecognitionOptions options, int maxDimension)
    {
        if (width <= 0 || height <= 0)
        {
            return 1;
        }

        var enhanced = options.EnhancedScale;
        if (mode != TextRecognitionMode.Word
            && enhanced > 1
            && Fits(width, height, enhanced, options, maxDimension))
        {
            return enhanced;
        }

        if (Fits(width, height, 1, options, maxDimension))
        {
            return 1;
        }

        if (maxDimension <= 0)
        {
            return 1;
        }

        // 長辺を上限へ収める倍率（余白を含めても収まること）
        var scale = Math.Min(maxDimension / (double)width, maxDimension / (double)height);
        if (!Fits(width, height, scale, options, maxDimension))
        {
            throw new InvalidOperationException(
                $"認識できる画像の上限（{maxDimension} ピクセル）に収められませんでした（{width}x{height}）。");
        }

        return scale;
    }

    /// <summary>指定の倍率で前処理したときに長辺の上限へ収まるかを返す。</summary>
    /// <param name="width">元画像の幅。</param>
    /// <param name="height">元画像の高さ。</param>
    /// <param name="scale">倍率。</param>
    /// <param name="options">調整値。</param>
    /// <param name="maxDimension">長辺の上限（0 は上限なし）。</param>
    /// <returns>収まる場合は <see langword="true"/>。</returns>
    private static bool Fits(int width, int height, double scale, TextRecognitionOptions options, int maxDimension)
    {
        if (maxDimension <= 0)
        {
            return true;
        }

        var (outputWidth, outputHeight, _, _) = ResolveOutputSize(
            width, height, scale, options.MinimumDimension, options.Padding);

        return outputWidth <= maxDimension && outputHeight <= maxDimension;
    }

    /// <summary>前処理した画像の寸法と、元画像を置く位置を求める。</summary>
    /// <param name="width">元画像の幅。</param>
    /// <param name="height">元画像の高さ。</param>
    /// <param name="scale">倍率。</param>
    /// <param name="minimumDimension">最小の辺の長さ。</param>
    /// <param name="padding">余白の幅。</param>
    /// <returns>出力の幅・高さと、元画像を置く左端・上端。</returns>
    internal static (int Width, int Height, int OffsetX, int OffsetY) ResolveOutputSize(
        int width, int height, double scale, int minimumDimension, int padding)
    {
        var scaledWidth = Math.Max(1, (int)Math.Round(width * scale));
        var scaledHeight = Math.Max(1, (int)Math.Round(height * scale));

        var padX = minimumDimension > 0 && scaledWidth < minimumDimension;
        var padY = minimumDimension > 0 && scaledHeight < minimumDimension;

        var outputWidth = padX
            ? Math.Max(scaledWidth + (padding * 2), minimumDimension + (padding * 2))
            : scaledWidth;
        var outputHeight = padY
            ? Math.Max(scaledHeight + (padding * 2), minimumDimension + (padding * 2))
            : scaledHeight;

        var offsetX = padX ? padding : 0;
        var offsetY = padY ? padding : 0;

        return (outputWidth, outputHeight, offsetX, offsetY);
    }

    /// <summary>元画像の左上の画素の色を読む（余白の色に使う）。</summary>
    /// <param name="image">元画像。</param>
    /// <returns>左上の画素の色。</returns>
    private static DrawingColor GetTopLeftColor(EsReadOnlyBitmap image)
    {
        var pixel = image.GetPixel(0, 0);
        return DrawingColor.FromArgb(pixel.A, pixel.R, pixel.G, pixel.B);
    }
}