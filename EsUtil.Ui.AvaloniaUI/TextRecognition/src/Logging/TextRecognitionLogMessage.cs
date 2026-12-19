using Microsoft.Extensions.Logging;

namespace EsUtil.Ui.AvaloniaUI.TextRecognition.Logging;

/// <summary>文字認識コントロール（Avalonia UI 版）が出力する LoggerMessage 定義（ソース生成ログ）。</summary>
/// <remarks>
/// 本 UI 層が記録するのは、UI 層が所有するクリップボードへのコピーの失敗だけである<br/>
/// （認識の実行と結果の記録はコアの <c>TextRecognitionLogMessage</c> が単一所有する。 ログ規約 §6）。<br/>
/// ログ基盤（ファイル出力・レベル制御）はホストアプリケーションが所有する（本クラスは定義のみ）。<br/>
/// 各メソッドは <see cref="ILogger"/> の拡張メソッド（<c>this ILogger</c> 第一引数）として定義し、呼び出し側では logger 引数を省略する。
/// </remarks>
internal static partial class TextRecognitionLogMessage
{
    /// <summary>接頭辞の既定値（ホストが設定しない場合に使う）。</summary>
    internal const string DefaultPrefix = "[TextRecognition]";

    /// <summary>適用する接頭辞（ホストが <c>LogPrefix</c> で設定する。 コアのログ定義と同じ値を使う）。</summary>
    internal static string Prefix { get; set; } = DefaultPrefix;

    /// <summary>クリップボードを利用できない理由（例外を伴わないコピー失敗）。</summary>
    internal const string ClipboardUnavailableReason = "クリップボードを利用できません";

    /// <summary>クリップボードが書き込みを受け付けなかった理由（例外を伴わないコピー失敗）。</summary>
    internal const string ClipboardRejectedReason = "クリップボードが書き込みを受け付けませんでした";

    /// <summary>選択文字のコピーで例外が発生したことを記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Warning<br/>出力書式: <c>[TextRecognition] 選択文字をコピーできませんでした</c>（例外スタックトレース付き）</remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <see cref="Prefix"/> を渡す）。</param>
    /// <param name="exception">発生した例外。</param>
    [LoggerMessage(LogLevel.Warning, "{Prefix:l} 選択文字をコピーできませんでした")]
    private static partial void LogCopyFailedCore(this ILogger logger, string prefix, Exception exception);

    /// <summary>選択文字のコピーで例外が発生したことを記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="exception">発生した例外。</param>
    internal static void LogCopyFailed(this ILogger logger, Exception exception)
        => logger.LogCopyFailedCore(Prefix, exception);

    /// <summary>選択文字のコピーがクリップボードに受け付けられなかったことを記録する（生成メソッド。 例外を伴わない失敗）。</summary>
    /// <remarks>LogLevel: Warning<br/>出力書式: <c>[TextRecognition] 選択文字をコピーできませんでした: 理由=…</c></remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <see cref="Prefix"/> を渡す）。</param>
    /// <param name="reason">コピーできなかった理由。</param>
    [LoggerMessage(LogLevel.Warning, "{Prefix:l} 選択文字をコピーできませんでした: 理由={Reason:l}")]
    private static partial void LogCopyRejectedCore(this ILogger logger, string prefix, string reason);

    /// <summary>選択文字のコピーがクリップボードに受け付けられなかったことを記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="reason">コピーできなかった理由。</param>
    internal static void LogCopyRejected(this ILogger logger, string reason)
        => logger.LogCopyRejectedCore(Prefix, reason);
}
