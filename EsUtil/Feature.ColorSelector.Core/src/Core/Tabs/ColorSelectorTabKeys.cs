namespace EsUtil.Feature.ColorSelector.Core.Tabs;

/// <summary>一覧のタブの識別子（<see cref="ColorSelectorTabSpec.Key"/> の値）。</summary>
/// <remarks>タブの並び順（<c>TabOrder</c>）やタブの表示・非表示の設定で使う識別子を単一所有する。</remarks>
public static class ColorSelectorTabKeys
{
    /// <summary>カスタム タブの識別子の接頭辞。</summary>
    public const string CustomPrefix = "custom:";

    /// <summary>「代表」タブの識別子。</summary>
    public const string Representative = "representative";

    /// <summary>「色名」タブの識別子。</summary>
    public const string Named = "named";

    /// <summary>「テーマ」タブの識別子。</summary>
    public const string Theme = "theme";

    /// <summary>「Picker」タブの識別子。</summary>
    public const string Picker = "picker";

    /// <summary>カスタム タブの識別子を作る。</summary>
    /// <param name="title">カスタム タブの題名。</param>
    /// <returns>識別子（<c>custom:&lt;題名&gt;</c>）。</returns>
    public static string CreateCustom(string title) => CustomPrefix + title;
}
