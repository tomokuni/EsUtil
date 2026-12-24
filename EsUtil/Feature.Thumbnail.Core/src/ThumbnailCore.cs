using EsUtil.Feature.Thumbnail.Core.Internal;

namespace EsUtil.Feature.Thumbnail;

/// <summary>サムネイル一覧の配置・表示名・文字列の整形を解決するファサード。</summary>
/// <remarks>
/// 補助型（<see cref="ThumbnailLayout"/> / <see cref="ThumbnailLabelText"/> / <see cref="ThumbnailToolTipText"/>）を
/// 利用側へ個別に露出せず、共通の操作入口へ集約する。
/// </remarks>
public static class ThumbnailCore
{
    /// <summary>サムネイル一覧の配置を解決する。</summary>
    public static ThumbnailLayoutResult ResolveLayout(
        double availableWidth,
        double imageWidth,
        ReadOnlySpan<double> imageHeights,
        ThumbnailOptions? options = null,
        ThumbnailMetrics metrics = default)
        => ThumbnailLayout.Resolve(availableWidth, imageWidth, imageHeights, options, metrics);

    /// <summary>幅を固定した画像の表示高さを解決する。</summary>
    public static double ResolveImageHeight(double width, int pixelWidth, int pixelHeight)
        => ThumbnailLayout.ResolveImageHeight(width, pixelWidth, pixelHeight);

    /// <summary>名前行へ収まる文言を解決する。</summary>
    public static string FitLabelText(
        string? text,
        double width,
        double height,
        double fontSize,
        bool isBold = false,
        ThumbnailTextMeasure? measure = null)
        => ThumbnailLabelText.Fit(text, width, height, fontSize, isBold, measure);

    /// <summary>ツールチップの文言を解決する。</summary>
    public static string ResolveToolTipText(string caption, string? toolTip)
        => ThumbnailToolTipText.Resolve(caption, toolTip);
}
