namespace EsUtil.Feature.CropView.Logging;

/// <summary>CropView 複合コントロールのログ定義（接頭辞の単一所有）。</summary>
/// <remarks>
/// 内部手順（UI 層の公開操作の例外）は各 UI のログ定義が記録する（接頭辞だけを揃える）。<br/>
/// ログ基盤（ファイル出力・レベル制御）はホストアプリケーションが所有する（本クラスは定義のみ）。
/// </remarks>
internal static class CropViewLogMessage
{
    /// <summary>接頭辞の既定値（ホストが設定しない場合に使う）。</summary>
    internal const string DefaultPrefix = "[CropView]";

    /// <summary>適用する接頭辞（ホストが <c>LogPrefix</c> で設定する）。</summary>
    internal static string Prefix { get; set; } = DefaultPrefix;

    /// <summary>接頭辞を設定する（null または空白の場合は既定値へ戻す）。</summary>
    /// <param name="value">設定する接頭辞。</param>
    /// <remarks>空白の扱いを単一所有する（UI ごとに同じ三項演算を書くと規則がずれる）。</remarks>
    internal static void SetPrefix(string? value)
        => Prefix = string.IsNullOrWhiteSpace(value) ? DefaultPrefix : value;
}