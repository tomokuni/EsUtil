using EsUtil.Platform.Core.Palette;

namespace EsUtil.Feature.ColorSelector;

/// <summary>タブの表示モード切替の計画（更新後のタブと、更新後の代表・色名タブの表示モード）。</summary>
/// <param name="TabIndex">対象のタブの位置。</param>
/// <param name="Tab">表示モードを反映したタブ定義。</param>
/// <param name="RepresentativeViewMode">切替後の「代表」タブの表示モード。</param>
/// <param name="NamedViewMode">切替後の「色名」タブの表示モード。</param>
public readonly record struct ColorSelectorViewModeChange(
    int TabIndex,
    ColorSelectorTabSpec Tab,
    ColorSelectorViewMode RepresentativeViewMode,
    ColorSelectorViewMode NamedViewMode);
