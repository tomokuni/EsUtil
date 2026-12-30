using Microsoft.Extensions.Logging;

// 本コントロールだけが使う複製（独立パッケージのため。 .github/依存関係.md §4.1）
namespace EsUtil.Feature.Marquee.WinUI3.Logging;

/// <summary>選択矩形コントロール（WinUI 3 版）が出力する LoggerMessage 定義（ソース生成ログ）。</summary>
/// <remarks>
/// 本コントロールは公開操作を提示層へ委譲するため、記録するのは<b>委譲した操作の例外</b>・<b>描画の更新の例外</b>・<b>文字の実寸を測れず近似へ切り替えたこと</b>だけである<br/>
/// （設定・入力の記録はコア・提示層が単一所有する。 ログ規約 §6）。<br/>
/// ログ基盤（ファイル出力・レベル制御）はホストアプリケーションが所有する（本クラスは定義のみ）。<br/>
/// 各メソッドは <see cref="ILogger"/> の拡張メソッド（<c>this ILogger</c> 第一引数）として定義し、呼び出し側では logger 引数を省略する。
/// </remarks>
internal static partial class MarqueeLogMessage
{
    /// <summary>接頭辞の既定値（ホストが設定しない場合に使う）。</summary>
    internal const string DefaultPrefix = "[Marquee]";

    private static string ResolvePrefix(string? prefix)
        => string.IsNullOrWhiteSpace(prefix) ? DefaultPrefix : prefix;


    /// <summary>公開ファサードの操作で例外が発生したことを記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Error<br/>出力書式: <c>[Marquee] {Operation:l} で例外が発生</c>（例外スタックトレース付き）</remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="exception">発生した例外。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="operation">操作名（<c>nameof(操作)</c>）。</param>
    [LoggerMessage(LogLevel.Error, "{Prefix:l} {Operation:l} で例外が発生")]
    private static partial void LogOperationErrorCore(this ILogger logger, string prefix, Exception exception, string operation);

    /// <summary>公開ファサードの操作で例外が発生したことを記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="exception">発生した例外。</param>
    /// <param name="operation">操作名（<c>nameof(操作)</c>）。</param>
    /// <remarks>公開ファサードが例外を集約して記録し、上位へ伝搬するために使う（[`例外処理規約.md`] §4）。</remarks>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogOperationError(this ILogger logger, Exception exception, string operation, string? prefix = null)
        => logger.LogOperationErrorCore(ResolvePrefix(prefix), exception, operation);

    /// <summary>マーキーの描画の更新で例外が発生したことを記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Warning<br/>出力書式: <c>[Marquee] 描画の更新で例外が発生</c>（例外スタックトレース付き）</remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="exception">発生した例外。</param>
    [LoggerMessage(LogLevel.Warning, "{Prefix:l} 描画の更新で例外が発生")]
    private static partial void LogUpdateErrorCore(this ILogger logger, string prefix, Exception exception);

    /// <summary>マーキーの描画の更新で例外が発生したことを記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="exception">発生した例外。</param>
    /// <remarks>描画の例外はアプリを落とさず記録し、そのフレームの描画を打ち切る（描画を実行する UI 層が記録する）。</remarks>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogUpdateError(this ILogger logger, Exception exception, string? prefix = null)
        => logger.LogUpdateErrorCore(ResolvePrefix(prefix), exception);

    /// <summary>文字の実寸をテキストエンジンで測れず、近似値へ切り替えたことを記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Warning<br/>出力書式: <c>[Marquee] 文字の実寸を測れませんでした: 文字数=… 近似値を使います</c>（例外スタックトレース付き）</remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="exception">発生した例外。</param>
    /// <param name="length">測ろうとした文字数。</param>
    [LoggerMessage(LogLevel.Warning, "{Prefix:l} 文字の実寸を測れませんでした: 文字数={Length} 近似値を使います")]
    private static partial void LogMeasureFallbackCore(this ILogger logger, string prefix, Exception exception, int length);

    /// <summary>文字の実寸をテキストエンジンで測れず、近似値へ切り替えたことを記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="exception">発生した例外。</param>
    /// <param name="length">測ろうとした文字数。</param>
    /// <remarks>近似への切り替えは最初の 1 回だけ通知される（呼び出し側は通知されたときだけ記録する）。</remarks>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogMeasureFallback(this ILogger logger, Exception exception, int length, string? prefix = null)
        => logger.LogMeasureFallbackCore(ResolvePrefix(prefix), exception, length);
}
