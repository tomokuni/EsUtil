using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Platform.Core.Imaging;

/// <summary>画像の配置と切り出しの矩形計算（拡大・縮小の倍率を 1 箇所で決める）。</summary>
/// <remarks>
/// <b>UI 非依存</b>: 戻り値は <see cref="EsRect"/> であり、各 UI 版が自 UI の矩形型へ変換する。
/// 画像を描く処理は UI ごとに異なるため、本クラスは矩形の計算だけを担う。<br/>
/// <b>配置方法</b>: <see cref="EsImageDrawMode.Uniform"/>（縦横比を保って中央）/
/// <see cref="EsImageDrawMode.Fill"/>（領域全体へ引き伸ばし）。<br/>
/// <b>空の入力</b>: 元画像・描画先のいずれかが 0 以下なら空の矩形を返す（描画しない）。<br/>
/// <b>純粋関数</b>: UI ホストを必要としないため、倍率・中央寄せ・空の扱いをヘッドレスで検証できる。
/// </remarks>
public static class EsImageDrawMath
{
    /// <summary>縦横比を保つ均一な描画スケールを計算する。</summary>
    /// <param name="sourceWidth">元画像の幅。</param>
    /// <param name="sourceHeight">元画像の高さ。</param>
    /// <param name="targetWidth">描画先の幅。</param>
    /// <param name="targetHeight">描画先の高さ。</param>
    /// <returns>幅・高さのスケールの小さい方。 入力が無効な場合は 1。</returns>
    public static double ComputeUniformScale(
        double sourceWidth, double sourceHeight, double targetWidth, double targetHeight)
    {
        if (sourceWidth <= 0 || sourceHeight <= 0 || targetWidth <= 0 || targetHeight <= 0)
        {
            return 1;
        }

        var scale = Math.Min(targetWidth / sourceWidth, targetHeight / sourceHeight);
        return scale > 0 ? scale : 1;
    }

    /// <summary>縦横比を保つ均一な描画スケールを計算する。</summary>
    /// <param name="sourceSize">元画像の寸法。</param>
    /// <param name="targetSize">描画先の寸法。</param>
    /// <returns>幅・高さのスケールの小さい方。 入力が無効な場合は 1。</returns>
    public static double ComputeUniformScale(EsSize sourceSize, EsSize targetSize)
        => ComputeUniformScale(sourceSize.Width, sourceSize.Height, targetSize.Width, targetSize.Height);

    /// <summary>元画像を描画先の領域へ配置する矩形を計算する。</summary>
    /// <param name="sourceWidth">元画像の幅（ピクセル）。</param>
    /// <param name="sourceHeight">元画像の高さ（ピクセル）。</param>
    /// <param name="targetWidth">描画先の幅。</param>
    /// <param name="targetHeight">描画先の高さ。</param>
    /// <param name="mode">配置方法（縦横比を保つ / 領域全体へ引き伸ばす）。</param>
    /// <returns>描画先の矩形。 元画像または描画先が空の場合は空の矩形（<see cref="EsRect.IsEmpty"/> が真）。</returns>
    /// <remarks>
    /// 1. 元画像・描画先のいずれかが 0 以下なら空の矩形を返す。<br/>
    /// 2. <see cref="EsImageDrawMode.Fill"/> は描画先の全域（左上を原点）を返す。<br/>
    /// 3. <see cref="EsImageDrawMode.Uniform"/> は幅・高さそれぞれの倍率の小さい方を採用し、中央へ寄せる。
    /// </remarks>
    public static EsRect ComputeDestination(
        int sourceWidth, int sourceHeight, int targetWidth, int targetHeight, EsImageDrawMode mode)
    {
        if (sourceWidth <= 0 || sourceHeight <= 0 || targetWidth <= 0 || targetHeight <= 0)
        {
            return default;
        }

        if (mode == EsImageDrawMode.Fill)
        {
            return new EsRect(0, 0, targetWidth, targetHeight);
        }

        // 縦横比を保つため、幅・高さそれぞれの倍率の小さい方（Uniform）を採用する
        var scale = ComputeUniformScale(sourceWidth, sourceHeight, targetWidth, targetHeight);
        var width = sourceWidth * scale;
        var height = sourceHeight * scale;

        return new EsRect((targetWidth - width) / 2, (targetHeight - height) / 2, width, height);
    }

    /// <summary>切り出し矩形を画像の内側へ切り詰め、対応する描画先の矩形を求める。</summary>
    /// <param name="sourceSize">拡大元の寸法（画素）。</param>
    /// <param name="cropRect">切り出す矩形（画像の外へ出てよい）。</param>
    /// <param name="drawRect">描画の全体矩形（切り出し矩形の全体を描く場合の矩形）。</param>
    /// <returns>画像の内側の切り出し矩形と、それに対応する描画先の矩形。 交差しない場合は切り出し矩形の幅が 0。</returns>
    /// <remarks>
    /// <b>外側を切り落とすだけである</b>: 切り出し矩形から描画先の矩形への写像は一様な拡大であり、
    /// <b>画像の内側の部分は同じ倍率で同じ位置へ写る</b>。<br/>
    /// 描画先の矩形は<b>同じ倍率で切り詰める</b>（比例で求める）。
    /// </remarks>
    public static (EsRectInt Crop, EsRect Draw) ClipToImage(EsSizeInt sourceSize, EsRectInt cropRect, EsRect drawRect)
    {
        // 画像の内側と交差する部分（交差しない場合は幅 0 を返し、呼び出し側が描かない）
        var crop = cropRect.Intersect(new EsRectInt(0, 0, sourceSize.Width, sourceSize.Height));
        if (crop.IsEmpty)
        {
            return (new EsRectInt(0, 0, 0, 0), default);
        }

        // 切り出し画像（左上が原点）から描画先への倍率
        var scaleX = drawRect.Width / cropRect.Width;
        var scaleY = drawRect.Height / cropRect.Height;
        var draw = new EsRect(
            drawRect.X + ((crop.X - cropRect.X) * scaleX),
            drawRect.Y + ((crop.Y - cropRect.Y) * scaleY),
            crop.Width * scaleX,
            crop.Height * scaleY);
        return (crop, draw);
    }

    /// <summary>2 つの寸法が一致するかどうかを判定する。</summary>
    /// <param name="left">比較する寸法。</param>
    /// <param name="right">比較する寸法。</param>
    /// <returns>幅と高さが両方一致する場合は true。</returns>
    public static bool IsSameSize(EsSizeInt left, EsSizeInt right)
        => left.Width == right.Width && left.Height == right.Height;
}
