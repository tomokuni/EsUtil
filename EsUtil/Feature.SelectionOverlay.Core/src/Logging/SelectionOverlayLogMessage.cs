using Microsoft.Extensions.Logging;

namespace EsUtil.Feature.SelectionOverlay.Logging;

/// <summary>領域選択の複合コントロールのログ定義（LoggerMessage ソース生成・<c>this ILogger</c> 拡張メソッド）。</summary>
/// <remarks>
/// モードの変更は低頻度の状態変化であるため <see cref="LogLevel.Debug"/> で記録する。<br/>
/// 内部手順（UI 層の公開操作の例外）は各 UI のログ定義が記録する（接頭辞だけを揃える）。<br/>
/// ログ基盤（ファイル出力・レベル制御）はホストアプリケーションが所有する（本クラスは定義のみ）。
/// </remarks>
internal static partial class SelectionOverlayLogMessage
{
    /// <summary>接頭辞の既定値（ホストが設定しない場合に使う）。</summary>
    internal const string DefaultPrefix = "[SelectionOverlay]";

    /// <summary>適用する接頭辞（ホストが <c>LogPrefix</c> で設定する）。</summary>
    internal static string Prefix { get; set; } = DefaultPrefix;

    /// <summary>接頭辞を設定する（null または空白の場合は既定値へ戻す）。</summary>
    /// <param name="value">設定する接頭辞。</param>
    /// <remarks>空白の扱いを単一所有する（UI ごとに同じ三項演算を書くと規則がずれる）。</remarks>
    internal static void SetPrefix(string? value)
        => Prefix = string.IsNullOrWhiteSpace(value) ? DefaultPrefix : value;

    /// <summary>動作モードの変更を記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Debug<br/>出力書式: <c>[SelectionOverlay] Mode: {Mode:l}</c></remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <see cref="Prefix"/> を渡す）。</param>
    /// <param name="mode">変更後の動作モード。</param>
    [LoggerMessage(LogLevel.Debug, "{Prefix:l} Mode: {Mode:l}")]
    private static partial void LogModeChangedCore(this ILogger logger, string prefix, string mode);

    /// <summary>動作モードの変更を記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="mode">変更後の動作モード。</param>
    internal static void LogModeChanged(this ILogger logger, string mode)
        => logger.LogModeChangedCore(Prefix, mode);
}
