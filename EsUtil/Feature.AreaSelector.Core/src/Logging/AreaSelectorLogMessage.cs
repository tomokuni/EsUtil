using Microsoft.Extensions.Logging;

namespace EsUtil.Feature.AreaSelector.Logging;

/// <summary>領域選択の複合コントロールのログ定義（LoggerMessage ソース生成・<c>this ILogger</c> 拡張メソッド）。</summary>
/// <remarks>
/// モードの変更は利用者の低頻度な設定変更であるため <see cref="LogLevel.Information"/> で記録する。<br/>
/// 内部手順（UI 層の公開操作の例外）は各 UI のログ定義が記録する（接頭辞だけを揃える）。<br/>
/// ログ基盤（ファイル出力・レベル制御）はホストアプリケーションが所有する（本クラスは定義のみ）。
/// </remarks>
internal static partial class AreaSelectorLogMessage
{
    /// <summary>接頭辞の既定値（ホストが設定しない場合に使う）。</summary>
    internal const string DefaultPrefix = "[AreaSelector]";

    private static string ResolvePrefix(string? prefix)
        => string.IsNullOrWhiteSpace(prefix) ? DefaultPrefix : prefix;


    /// <summary>動作モードの変更を記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Information<br/>出力書式: <c>[AreaSelector] 動作モード: {Mode:l}</c></remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="mode">変更後の動作モード。</param>
    [LoggerMessage(LogLevel.Information, "{Prefix:l} 動作モード: {Mode:l}")]
    private static partial void LogModeChangedCore(this ILogger logger, string prefix, string mode);

    /// <summary>動作モードの変更を記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="mode">変更後の動作モード。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogModeChanged(this ILogger logger, string mode, string? prefix = null)
        => logger.LogModeChangedCore(ResolvePrefix(prefix), mode);
}
