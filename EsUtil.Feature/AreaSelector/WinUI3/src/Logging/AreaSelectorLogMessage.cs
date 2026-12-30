using EsUtil.Platform.Core.Common;
using Microsoft.Extensions.Logging;

namespace EsUtil.Feature.AreaSelector.WinUI3.Logging;

/// <summary>領域選択の複合コントロール（WinUI3 版）が出力する LoggerMessage 定義（ソース生成ログ）。</summary>
/// <remarks>
/// 公開操作の例外は呼び出し側のコントロールを所有する UI 層が記録する。<br/>
/// 他の UI 版は別アセンブリのため定義を共有できない（接頭辞だけを揃える）。<br/>
/// ログ基盤（ファイル出力・レベル制御）はホストアプリケーションが所有する（本クラスは定義のみ）。
/// </remarks>
internal static partial class AreaSelectorLogMessage
{
    /// <summary>接頭辞の既定値（ホストが設定しない場合に使う）。</summary>
    internal const string DefaultPrefix = "[AreaSelector]";

    private static string ResolvePrefix(string? prefix)
        => string.IsNullOrWhiteSpace(prefix) ? DefaultPrefix : prefix;


    /// <summary>公開操作で例外が発生したことを記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Error<br/>出力書式: <c>[AreaSelector] {Operation:l} で例外が発生</c>（例外スタックトレース付き）</remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="exception">発生した例外。</param>
    /// <param name="operation">操作名（<c>nameof(操作)</c>）。</param>
    [LoggerMessage(LogLevel.Error, "{Prefix:l} {Operation:l} で例外が発生")]
    private static partial void LogOperationErrorCore(this ILogger logger, string prefix, Exception exception, string operation);

    /// <summary>公開操作で例外が発生したことを記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="exception">発生した例外。</param>
    /// <param name="operation">操作名（<c>nameof(操作)</c>）。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogOperationError(this ILogger logger, Exception exception, string operation, string? prefix = null)
        => logger.LogOperationErrorCore(ResolvePrefix(prefix), exception, operation);

    /// <summary>描画 1 フレーム分の処理時間の集計を記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Debug<br/>出力書式: <c>[AreaSelector] 描画時間 ({Kind:l}): 平均={Average} ms / 最大={Max} ms / {Frames} フレーム</c></remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="kind">描画の種類（マーキー / ルーペ）。</param>
    /// <param name="average">平均の処理時間（ミリ秒。 整形済み）。</param>
    /// <param name="max">最大の処理時間（ミリ秒。 整形済み）。</param>
    /// <param name="frames">集計したフレーム数。</param>
    [LoggerMessage(LogLevel.Debug, "{Prefix:l} 描画時間 ({Kind:l}): 平均={Average:l} ms / 最大={Max:l} ms / {Frames} フレーム")]
    private static partial void LogRenderTimeCore(
        this ILogger logger, string prefix, string kind, string average, string max, int frames);

    /// <summary>描画 1 フレーム分の処理時間の集計を記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="kind">描画の種類（マーキー / ルーペ）。</param>
    /// <param name="average">平均の処理時間（ミリ秒）。</param>
    /// <param name="max">最大の処理時間（ミリ秒）。</param>
    /// <param name="frames">集計したフレーム数。</param>
    /// <remarks>30 フレームごとの集計を 1 行で出す（1 フレームごとに出すとログが埋まり、肝心の値が読めない）。<br/>
    /// 丸めと整形（<see cref="NumberText.Format(double)"/>）は本メソッドが単一所有する。 数値が無効なログ レベルの場合は整形しない。</remarks>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogRenderTime(this ILogger logger, string kind, double average, double max, int frames, string? prefix = null)
    {
        if (!logger.IsEnabled(LogLevel.Debug))
        {
            return;
        }

        logger.LogRenderTimeCore(ResolvePrefix(prefix), kind, NumberText.Format(average), NumberText.Format(max), frames);
    }
}
