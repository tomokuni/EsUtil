using Microsoft.Extensions.Logging;
using EsUtil.Feature.ZoomView.Core.Internal;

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

    /// <summary>適用する接頭辞（ホストが <c>LogPrefix</c> で設定する）。</summary>
    internal static string Prefix { get; set; } = DefaultPrefix;

    /// <summary>ズーム率（%）をログ用の整数へ丸める。</summary>
    /// <param name="zoomPercent">ズーム率（%）。</param>
    /// <returns>四捨五入した整数（%）。</returns>
    /// <remarks>ログは人が読む値のため、小数を持つズーム率（Fit 実効倍率・ホイール倍率の結果）は整数へ丸める。</remarks>
    internal static int Percent(double zoomPercent) => (int)Math.Round(zoomPercent);

    /// <summary>ズームイン（⊖⊕ ボタン）の実行前後を記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Information<br/>出力書式: <c>[ZoomView] ZoomIn: {Current}% -&gt; {Target}%</c></remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <see cref="Prefix"/> を渡す）。</param>
    /// <param name="current">変更前の実効ズーム率（%。 丸め済み）。</param>
    /// <param name="target">変更後のズーム率（%。 丸め済み）。</param>
    [LoggerMessage(LogLevel.Information, "{Prefix:l} ZoomIn: {Current}% -> {Target}%")]
    private static partial void LogZoomInCore(this ILogger logger, string prefix, int current, int target);

    /// <summary>ズームイン（⊖⊕ ボタン）の実行前後を記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="current">変更前の実効ズーム率（%）。</param>
    /// <param name="target">変更後のズーム率（%）。</param>
    /// <remarks>丸め（四捨五入）は本メソッドが単一所有する（呼び出し側は生値を渡す）。</remarks>
    internal static void LogZoomIn(this ILogger logger, double current, double target)
    {
        if (!logger.IsEnabled(LogLevel.Information))
        {
            return;
        }

        logger.LogZoomInCore(Prefix, Percent(current), Percent(target));
    }

    /// <summary>ズームアウト（⊖⊕ ボタン）の実行前後を記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Information<br/>出力書式: <c>[ZoomView] ZoomOut: {Current}% -&gt; {Target}%</c></remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <see cref="Prefix"/> を渡す）。</param>
    /// <param name="current">変更前の実効ズーム率（%。 丸め済み）。</param>
    /// <param name="target">変更後のズーム率（%。 丸め済み）。</param>
    [LoggerMessage(LogLevel.Information, "{Prefix:l} ZoomOut: {Current}% -> {Target}%")]
    private static partial void LogZoomOutCore(this ILogger logger, string prefix, int current, int target);

    /// <summary>ズームアウト（⊖⊕ ボタン）の実行前後を記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="current">変更前の実効ズーム率（%）。</param>
    /// <param name="target">変更後のズーム率（%）。</param>
    internal static void LogZoomOut(this ILogger logger, double current, double target)
    {
        if (!logger.IsEnabled(LogLevel.Information))
        {
            return;
        }

        logger.LogZoomOutCore(Prefix, Percent(current), Percent(target));
    }

    /// <summary>Ctrl+ホイールのズームインの実行前後を記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Information<br/>出力書式: <c>[ZoomView] ZoomInWheel: {Current}% -&gt; {Target}%</c></remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <see cref="Prefix"/> を渡す）。</param>
    /// <param name="current">変更前の実効ズーム率（%。 丸め済み）。</param>
    /// <param name="target">変更後のズーム率（%。 丸め済み）。</param>
    [LoggerMessage(LogLevel.Information, "{Prefix:l} ZoomInWheel: {Current}% -> {Target}%")]
    private static partial void LogZoomInWheelCore(this ILogger logger, string prefix, int current, int target);

    /// <summary>Ctrl+ホイールのズームインの実行前後を記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="current">変更前の実効ズーム率（%）。</param>
    /// <param name="target">変更後のズーム率（%）。</param>
    internal static void LogZoomInWheel(this ILogger logger, double current, double target)
    {
        if (!logger.IsEnabled(LogLevel.Information))
        {
            return;
        }

        logger.LogZoomInWheelCore(Prefix, Percent(current), Percent(target));
    }

    /// <summary>Ctrl+ホイールのズームアウトの実行前後を記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Information<br/>出力書式: <c>[ZoomView] ZoomOutWheel: {Current}% -&gt; {Target}%</c></remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <see cref="Prefix"/> を渡す）。</param>
    /// <param name="current">変更前の実効ズーム率（%。 丸め済み）。</param>
    /// <param name="target">変更後のズーム率（%。 丸め済み）。</param>
    [LoggerMessage(LogLevel.Information, "{Prefix:l} ZoomOutWheel: {Current}% -> {Target}%")]
    private static partial void LogZoomOutWheelCore(this ILogger logger, string prefix, int current, int target);

    /// <summary>Ctrl+ホイールのズームアウトの実行前後を記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="current">変更前の実効ズーム率（%）。</param>
    /// <param name="target">変更後のズーム率（%）。</param>
    internal static void LogZoomOutWheel(this ILogger logger, double current, double target)
    {
        if (!logger.IsEnabled(LogLevel.Information))
        {
            return;
        }

        logger.LogZoomOutWheelCore(Prefix, Percent(current), Percent(target));
    }
}
