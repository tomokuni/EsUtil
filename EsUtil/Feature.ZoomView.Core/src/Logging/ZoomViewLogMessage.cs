using Microsoft.Extensions.Logging;
using EsUtil.Feature.ZoomView.Core.Internal;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Common;

namespace EsUtil.Feature.ZoomView.Logging;

/// <summary>ズームビューのログ定義（LoggerMessage ソース生成・<c>this ILogger</c> 拡張メソッド）。</summary>
/// <remarks>
/// ズーム操作（⊖⊕ ボタン・Ctrl+ホイール）の遷移は<b>全 UI で同じ事象</b>であるため、書式とレベルを本クラスが単一所有する。<br/>
/// 遷移の判断は <see cref="ZoomTransition"/> が行い、本クラスは変更前後の実効ズーム率（%）を整数へ丸めて記録する。<br/>
/// 呼び出し側でゲートしない（引数の評価は軽価であるため、生成コードの <c>IsEnabled</c> に任せる）。<br/>
/// ログ基盤（ファイル出力・レベル制御）はホストアプリケーションが所有する（本クラスは定義のみ）。
/// </remarks>
internal static partial class ZoomViewLogMessage
{
    /// <summary>接頭辞の既定値（ホストが設定しない場合に使う）。</summary>
    internal const string DefaultPrefix = "[ZoomView]";

    private static string ResolvePrefix(string? prefix)
        => string.IsNullOrWhiteSpace(prefix) ? DefaultPrefix : prefix;


    /// <summary>ズーム率（%）をログ用の整数へ丸める。</summary>
    /// <param name="zoomPercent">ズーム率（%）。</param>
    /// <returns>四捨五入した整数（%）。</returns>
    /// <remarks>ログは人が読む値のため、小数を持つズーム率（Fit 実効倍率・ホイール倍率の結果）は整数へ丸める。</remarks>
    internal static int Percent(double zoomPercent) => (int)Math.Round(zoomPercent);

    /// <summary>元画像のサイズをログ用の文字列へ整形する。</summary>
    /// <param name="size">元画像のサイズ（コンテンツ座標）。</param>
    /// <returns>幅と高さの文字列。 未設定は <c>0x0</c>。</returns>
    private static string FormatSize(EsSize size)
        => $"{NumberText.Format(size.Width)}x{NumberText.Format(size.Height)}";

    /// <summary>パン位置をログ用の文字列へ整形する。</summary>
    /// <param name="offset">パン位置（コンテンツ座標）。</param>
    /// <returns>パン位置の文字列。</returns>
    private static string FormatOffset(EsVector offset)
        => $"({NumberText.Format(offset.X)}, {NumberText.Format(offset.Y)})";

    /// <summary>元画像のサイズが変わったことを記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Information<br/>出力書式: <c>[ZoomView] 設定: Source {OldSize} → {NewSize}</c></remarks>
    [LoggerMessage(LogLevel.Information, "{Prefix:l} 設定: Source {OldSize:l} → {NewSize:l}")]
    private static partial void LogSourceChangedCore(
        this ILogger logger, string prefix, string oldSize, string newSize);

    /// <summary>元画像のサイズが変わったことを記録する。</summary>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    /// <param name="logger">ロガー。</param>
    /// <param name="oldSize">パラメーター。</param>
    /// <param name="newSize">パラメーター。</param>
    internal static void LogSourceChanged(this ILogger logger, EsSize oldSize, EsSize newSize, string? prefix = null)
    {
        if (oldSize == newSize || !logger.IsEnabled(LogLevel.Information))
        {
            return;
        }

        logger.LogSourceChangedCore(ResolvePrefix(prefix), FormatSize(oldSize), FormatSize(newSize));
    }

    /// <summary>ビューポートのサイズが変わったことを記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Debug<br/>出力書式: <c>[ZoomView] ビューポート: {OldSize} → {NewSize}</c></remarks>
    [LoggerMessage(LogLevel.Debug, "{Prefix:l} ビューポート: {OldSize:l} → {NewSize:l}")]
    private static partial void LogViewportChangedCore(
        this ILogger logger, string prefix, string oldSize, string newSize);

    /// <summary>ビューポートのサイズが変わったことを記録する。</summary>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    /// <param name="logger">ロガー。</param>
    /// <param name="oldSize">パラメーター。</param>
    /// <param name="newSize">パラメーター。</param>
    internal static void LogViewportChanged(this ILogger logger, EsSize oldSize, EsSize newSize, string? prefix = null)
    {
        if (oldSize == newSize || !logger.IsEnabled(LogLevel.Debug))
        {
            return;
        }

        logger.LogViewportChangedCore(ResolvePrefix(prefix), FormatSize(oldSize), FormatSize(newSize));
    }

    /// <summary>中央寄せの設定が変わったことを記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Information<br/>出力書式: <c>[ZoomView] 設定: IsCenterAlign {OldValue} → {NewValue}</c></remarks>
    [LoggerMessage(LogLevel.Information, "{Prefix:l} 設定: IsCenterAlign {OldValue} → {NewValue}")]
    private static partial void LogCenterAlignChangedCore(
        this ILogger logger, string prefix, bool oldValue, bool newValue);

    /// <summary>中央寄せの設定が変わったことを記録する。</summary>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    /// <param name="logger">ロガー。</param>
    /// <param name="oldValue">パラメーター。</param>
    /// <param name="newValue">パラメーター。</param>
    internal static void LogCenterAlignChanged(this ILogger logger, bool oldValue, bool newValue, string? prefix = null)
    {
        if (oldValue == newValue || !logger.IsEnabled(LogLevel.Information))
        {
            return;
        }

        logger.LogCenterAlignChangedCore(ResolvePrefix(prefix), oldValue, newValue);
    }

    /// <summary>パン位置が変わったことを記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Trace<br/>出力書式: <c>[ZoomView] パン: {OldOffset} → {NewOffset}</c></remarks>
    [LoggerMessage(LogLevel.Trace, "{Prefix:l} パン: {OldOffset:l} → {NewOffset:l}")]
    private static partial void LogOffsetChangedCore(
        this ILogger logger, string prefix, string oldOffset, string newOffset);

    /// <summary>パン位置が変わったことを記録する。</summary>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    /// <param name="logger">ロガー。</param>
    /// <param name="oldOffset">パラメーター。</param>
    /// <param name="newOffset">パラメーター。</param>
    internal static void LogOffsetChanged(this ILogger logger, EsVector oldOffset, EsVector newOffset, string? prefix = null)
    {
        if (oldOffset == newOffset || !logger.IsEnabled(LogLevel.Trace))
        {
            return;
        }

        logger.LogOffsetChangedCore(ResolvePrefix(prefix), FormatOffset(oldOffset), FormatOffset(newOffset));
    }

    /// <summary>固定ズーム率の変更を記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Information<br/>出力書式: <c>[ZoomView] 設定: 固定ズーム率 {Current}% → {Target}%</c></remarks>
    [LoggerMessage(LogLevel.Information, "{Prefix:l} 設定: 固定ズーム率 {Current}% → {Target}%")]
    private static partial void LogFixedZoomChangedCore(this ILogger logger, string prefix, int current, int target);

    /// <summary>固定ズーム率の変更を記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="current">変更前のズーム率（%）。</param>
    /// <param name="target">変更後のズーム率（%）。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogFixedZoomChanged(this ILogger logger, double current, double target, string? prefix = null)
    {
        if (!logger.IsEnabled(LogLevel.Information))
        {
            return;
        }

        var currentPercent = Percent(current);
        var targetPercent = Percent(target);
        if (currentPercent == targetPercent)
        {
            return;
        }

        logger.LogFixedZoomChangedCore(ResolvePrefix(prefix), currentPercent, targetPercent);
    }

    /// <summary>Fit表示へ戻したことを記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Information<br/>出力書式: <c>[ZoomView] Fit表示: {Current}% → {Target}%</c></remarks>
    [LoggerMessage(LogLevel.Information, "{Prefix:l} Fit表示: {Current}% → {Target}%")]
    private static partial void LogZoomFitCore(this ILogger logger, string prefix, int current, int target);

    /// <summary>Fit表示へ戻したことを記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="current">変更前のズーム率（%）。</param>
    /// <param name="target">Fitの実効ズーム率（%）。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogZoomFit(this ILogger logger, double current, double target, string? prefix = null)
    {
        if (!logger.IsEnabled(LogLevel.Information))
        {
            return;
        }

        var currentPercent = Percent(current);
        var targetPercent = Percent(target);
        if (currentPercent == targetPercent)
        {
            return;
        }

        logger.LogZoomFitCore(ResolvePrefix(prefix), currentPercent, targetPercent);
    }

    /// <summary>ズームイン（⊖⊕ ボタン）の実行前後を記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Information<br/>出力書式: <c>[ZoomView] ズームイン: {Current}% → {Target}%</c></remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="current">変更前の実効ズーム率（%。 丸め済み）。</param>
    /// <param name="target">変更後のズーム率（%。 丸め済み）。</param>
    [LoggerMessage(LogLevel.Information, "{Prefix:l} ズームイン: {Current}% → {Target}%")]
    private static partial void LogZoomInCore(this ILogger logger, string prefix, int current, int target);

    /// <summary>ズームイン（⊖⊕ ボタン）の実行前後を記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="current">変更前の実効ズーム率（%）。</param>
    /// <param name="target">変更後のズーム率（%）。</param>
    /// <remarks>丸め（四捨五入）は本メソッドが単一所有する（呼び出し側は生値を渡す）。</remarks>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogZoomIn(this ILogger logger, double current, double target, string? prefix = null)
    {
        if (!logger.IsEnabled(LogLevel.Information))
        {
            return;
        }

        logger.LogZoomInCore(ResolvePrefix(prefix), Percent(current), Percent(target));
    }

    /// <summary>ズームアウト（⊖⊕ ボタン）の実行前後を記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Information<br/>出力書式: <c>[ZoomView] ズームアウト: {Current}% → {Target}%</c></remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="current">変更前の実効ズーム率（%。 丸め済み）。</param>
    /// <param name="target">変更後のズーム率（%。 丸め済み）。</param>
    [LoggerMessage(LogLevel.Information, "{Prefix:l} ズームアウト: {Current}% → {Target}%")]
    private static partial void LogZoomOutCore(this ILogger logger, string prefix, int current, int target);

    /// <summary>ズームアウト（⊖⊕ ボタン）の実行前後を記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="current">変更前の実効ズーム率（%）。</param>
    /// <param name="target">変更後のズーム率（%）。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogZoomOut(this ILogger logger, double current, double target, string? prefix = null)
    {
        if (!logger.IsEnabled(LogLevel.Information))
        {
            return;
        }

        logger.LogZoomOutCore(ResolvePrefix(prefix), Percent(current), Percent(target));
    }

    /// <summary>Ctrl+ホイールのズームインの実行前後を記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Information<br/>出力書式: <c>[ZoomView] ホイールズームイン: {Current}% → {Target}%</c></remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="current">変更前の実効ズーム率（%。 丸め済み）。</param>
    /// <param name="target">変更後のズーム率（%。 丸め済み）。</param>
    [LoggerMessage(LogLevel.Information, "{Prefix:l} ホイールズームイン: {Current}% → {Target}%")]
    private static partial void LogZoomInWheelCore(this ILogger logger, string prefix, int current, int target);

    /// <summary>Ctrl+ホイールのズームインの実行前後を記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="current">変更前の実効ズーム率（%）。</param>
    /// <param name="target">変更後のズーム率（%）。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogZoomInWheel(this ILogger logger, double current, double target, string? prefix = null)
    {
        if (!logger.IsEnabled(LogLevel.Information))
        {
            return;
        }

        logger.LogZoomInWheelCore(ResolvePrefix(prefix), Percent(current), Percent(target));
    }

    /// <summary>Ctrl+ホイールのズームアウトの実行前後を記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Information<br/>出力書式: <c>[ZoomView] ホイールズームアウト: {Current}% → {Target}%</c></remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="current">変更前の実効ズーム率（%。 丸め済み）。</param>
    /// <param name="target">変更後のズーム率（%。 丸め済み）。</param>
    [LoggerMessage(LogLevel.Information, "{Prefix:l} ホイールズームアウト: {Current}% → {Target}%")]
    private static partial void LogZoomOutWheelCore(this ILogger logger, string prefix, int current, int target);

    /// <summary>Ctrl+ホイールのズームアウトの実行前後を記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="current">変更前の実効ズーム率（%）。</param>
    /// <param name="target">変更後のズーム率（%）。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogZoomOutWheel(this ILogger logger, double current, double target, string? prefix = null)
    {
        if (!logger.IsEnabled(LogLevel.Information))
        {
            return;
        }

        logger.LogZoomOutWheelCore(ResolvePrefix(prefix), Percent(current), Percent(target));
    }
}
