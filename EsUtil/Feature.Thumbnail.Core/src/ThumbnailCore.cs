using EsUtil.Feature.Thumbnail.Core.Internal;
using EsUtil.Platform.Core.Imaging;
using Microsoft.Extensions.Logging;

namespace EsUtil.Feature.Thumbnail;

/// <summary>サムネイル一覧の配置・表示名・文字列の整形を解決するファサード。</summary>
/// <remarks>
/// 補助型（<see cref="ThumbnailLayout"/> / <see cref="ThumbnailLabelText"/> / <see cref="ThumbnailToolTipText"/>）を
/// 利用側へ個別に露出せず、共通の操作入口へ集約する。
/// </remarks>
public static class ThumbnailCore
{
    /// <summary>サムネイル生成のスケジューラを生成する。</summary>
    /// <param name="onError">生成処理の例外を受け取る処理。</param>
    /// <param name="maxParallelism">表示中の同時実行数の上限。0以下はCPU数。</param>
    /// <param name="idleInterval">非表示のときに1件ごとに入れる待機。</param>
    /// <returns>サムネイル生成のスケジューラ。</returns>
    public static IThumbnailGenerationScheduler CreateScheduler(
        Action<Exception> onError,
        int maxParallelism = 0,
        TimeSpan? idleInterval = null)
        => new ThumbnailScheduler(onError, maxParallelism, idleInterval);

    /// <summary>指定寸法の代替画像を取得する。</summary>
    /// <param name="size">サムネイルの一辺。</param>
    /// <returns>代替画像。破棄しない共有の読み取り専用画像。</returns>
    public static EsReadOnlyBitmap GetPlaceholder(int size)
        => ThumbnailPlaceholder.Get(size);

    /// <summary>画像ファイルからサムネイルを読み込む。</summary>
    /// <param name="filePath">対象のファイルパス。</param>
    /// <param name="maxSize">サムネイルの長辺の上限。</param>
    /// <param name="capacity">キャッシュの最大保持数。</param>
    /// <param name="logger">失敗時に記録するロガー。</param>
    /// <param name="logPrefix">ログの接頭辞。</param>
    /// <returns>サムネイル画像。読み込めない場合はnull。</returns>
    public static EsReadOnlyBitmap? Load(
        string filePath,
        int maxSize,
        int capacity,
        ILogger? logger = null,
        string? logPrefix = null)
        => ThumbnailImageLoader.Load(filePath, maxSize, capacity, logger, logPrefix);

    /// <summary>キャッシュ済みのサムネイルだけを取得する。</summary>
    /// <param name="filePath">対象のファイルパス。</param>
    /// <param name="maxSize">サムネイルの長辺の上限。</param>
    /// <param name="capacity">キャッシュの最大保持数。</param>
    /// <param name="bitmap">キャッシュにあるサムネイル。</param>
    /// <param name="logger">失敗時に記録するロガー。</param>
    /// <param name="logPrefix">ログの接頭辞。</param>
    /// <returns>キャッシュにある場合はtrue。</returns>
    public static bool TryGetCached(
        string filePath,
        int maxSize,
        int capacity,
        out EsReadOnlyBitmap? bitmap,
        ILogger? logger = null,
        string? logPrefix = null)
        => ThumbnailImageLoader.TryGetCached(filePath, maxSize, capacity, out bitmap, logger, logPrefix);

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
