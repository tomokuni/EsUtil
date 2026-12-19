namespace EsUtil.Feature.ColorSelector.Core.Tabs;

/// <summary>タブ設定の変更結果（適用後の生の設定と、ログに出す変更前後の表示）。</summary>
/// <param name="Settings">適用後の生の設定。</param>
/// <param name="BeforeText">変更前の正規化した設定の文字列。 ログへ出さない変更の場合は <see langword="null"/>。</param>
/// <param name="AfterText">変更後の正規化した設定の文字列。 ログへ出さない変更の場合は <see langword="null"/>。</param>
/// <remarks>
/// <b>生の設定と表示を分ける</b>: 共有ストアは正規化せずに生の設定を持つため、ログへ出す文字列は
/// 各コントロールの利用可能なタブへ当てはめた結果から作る。 変更が実効値へ現れない場合は
/// <see cref="ShouldLog"/> が <see langword="false"/> になる。
/// </remarks>
public readonly record struct ColorSelectorTabSettingsChange(
    ColorSelectorTabSettings Settings,
    string? BeforeText,
    string? AfterText)
{
    /// <summary>変更前後の表示をログへ出すかどうかを取得する。</summary>
    /// <value>変更前後の表示がある場合は <see langword="true"/>。</value>
    public bool ShouldLog => BeforeText is not null && AfterText is not null;
}
