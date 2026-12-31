using Microsoft.Extensions.Logging;

namespace EsUtil.Feature.ZoomView.AvaloniaUI.Logging;

/// <summary>ズームビュー（AvaloniaUI 版）が出力する LoggerMessage 定義（ソース生成ログ）。</summary>
/// <remarks>
/// 公開操作の例外は呼び出し側のコントロールを所有する UI 層が記録する。<br/>
/// 他の UI 版は別アセンブリのため定義を共有できない（接頭辞だけを揃える）。<br/>
/// ログ基盤（ファイル出力・レベル制御）はホストアプリケーションが所有する（本クラスは定義のみ）。<br/>
/// 各メソッドは <see cref="ILogger"/> の拡張メソッド（	his ILogger 第一引数）として定義し、呼び出し側では logger 引数を省略する。
/// </remarks>
internal static partial class ZoomViewLogMessage
{
    /// <summary>接頭辞の既定値（ホストが設定しない場合に使う）。</summary>
    internal const string DefaultPrefix = "[ZoomView]";

    private static string ResolvePrefix(string? prefix)
        => string.IsNullOrWhiteSpace(prefix) ? DefaultPrefix : prefix;


    /// <summary>公開操作で例外が発生したことを記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Error<br/>出力書式: <c>[ZoomView] {Operation:l} で例外が発生</c>（例外スタックトレース付き）</remarks>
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
}
