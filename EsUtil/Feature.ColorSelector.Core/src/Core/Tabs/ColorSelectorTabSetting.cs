namespace EsUtil.Feature.ColorSelector.Core.Tabs;

/// <summary>一覧のタブ 1 つの表示と並び順の設定。</summary>
/// <param name="Key">タブの識別子（<see cref="ColorSelectorTabSpec.Key"/>）。</param>
/// <param name="IsVisible">一覧に表示するかどうか。</param>
public sealed record ColorSelectorTabSetting(string Key, bool IsVisible);
