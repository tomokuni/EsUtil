using EsUtil.Platform.Core.Palette;
using Xunit;
using EsUtil.Feature.ColorSelector.Core.Tabs;

namespace EsUtil.Feature.ColorSelector.Tests;

/// <summary><see cref="ColorSelectorTabKeys"/> の単体テスト（タブ定義の識別子との一致）。</summary>
public class ColorSelectorTabKeysTests
{
    [Fact]
    internal void CreateCustom_接頭辞と題名からカスタムタブの識別子を作る()
    {
        Assert.Equal("custom:", ColorSelectorTabKeys.CustomPrefix);
        Assert.Equal("custom:枠線", ColorSelectorTabKeys.CreateCustom("枠線"));
    }

    [Fact]
    internal void 識別子はタブ定義のKeyと一致する()
    {
        var tabs = ColorSelectorPresenter.CreateTabs(
            showCustomTabs: true,
            showThemeColorTab: true,
            showNamedColorTab: true,
            showPickerTab: true,
            [new ColorSelectorItem("背景", "#FFF7F8FA", ColorSelectorCategory.Theme, "背景")],
            [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])],
            showRepresentativeTab: true,
            representativeViewMode: ColorSelectorViewMode.SwatchGrid,
            namedViewMode: ColorSelectorViewMode.List);

        Assert.Equal(
            [
                ColorSelectorTabKeys.CreateCustom("枠線"),
                ColorSelectorTabKeys.Representative,
                ColorSelectorTabKeys.Named,
                ColorSelectorTabKeys.Theme,
                ColorSelectorTabKeys.Picker,
            ],
            tabs.Select(tab => tab.Key));
    }
}
