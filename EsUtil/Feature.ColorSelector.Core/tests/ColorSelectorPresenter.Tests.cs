using EsUtil.Platform.Core.Palette;
using Xunit;

namespace EsUtil.Feature.ColorSelector.Tests;

/// <summary><see cref="ColorSelectorPresenter"/> の単体テスト（タブ構成・表示テキスト・適用計画）。</summary>
public class ColorSelectorPresenterTests
{
    private static ColorSelectorItem[] ThemeItems() =>
    [
        new("テーマ: 背景", "#FFF7F8FA", ColorSelectorCategory.Theme, "背景"),
    ];

    private static ColorSelectorCustomTab[] CustomTabs() =>
    [
        new("枠線", [new ColorSelectorCustomColor("枠線の赤", "#FFDC2626")], 6),
    ];

    [Fact]
    internal void CreateTabs_標準タブはカスタムの後ろに並ぶ()
    {
        var tabs = ColorSelectorPresenter.CreateTabs(
            showCustomTabs: true,
            showThemeColorTab: true,
            showNamedColorTab: true,
            showPickerTab: true,
            ThemeItems(),
            CustomTabs(),
            showRepresentativeTab: true,
            representativeViewMode: ColorSelectorViewMode.SwatchGrid,
            namedViewMode: ColorSelectorViewMode.List);

        Assert.Equal(["枠線", "代表", "色名", "テーマ", "Picker"], tabs.Select(tab => tab.Title));
        Assert.Single(tabs, tab => tab.IsPicker);
    }

    [Fact]
    internal void CreateTabs_項目の無いタブは作らない()
    {
        var tabs = ColorSelectorPresenter.CreateTabs(
            showCustomTabs: true,
            showThemeColorTab: true,
            showNamedColorTab: false,
            showPickerTab: false,
            [],
            [],
            showRepresentativeTab: false,
            representativeViewMode: ColorSelectorViewMode.List,
            namedViewMode: ColorSelectorViewMode.List);

        Assert.Empty(tabs);
    }

    [Fact]
    internal void CreateTabs_空のカスタムタブは表示しない()
    {
        var tabs = ColorSelectorPresenter.CreateTabs(
            showCustomTabs: true,
            showThemeColorTab: false,
            showNamedColorTab: false,
            showPickerTab: false,
            [],
            [new ColorSelectorCustomTab("空", [new ColorSelectorCustomColor("値なし", " ")])],
            showRepresentativeTab: false,
            representativeViewMode: ColorSelectorViewMode.List,
            namedViewMode: ColorSelectorViewMode.List);

        Assert.Empty(tabs);
    }

    [Fact]
    internal void CreateTabs_行ごとのカスタムタブは空の行を除く()
    {
        var custom = new ColorSelectorCustomTab(
            "行",
            rows:
            [
                [new ColorSelectorCustomColor("赤", "#FFDC2626")],
                [],
            ]);

        var tabs = ColorSelectorPresenter.CreateTabs(
            showCustomTabs: true,
            showThemeColorTab: false,
            showNamedColorTab: false,
            showPickerTab: false,
            [],
            [custom],
            showRepresentativeTab: false,
            representativeViewMode: ColorSelectorViewMode.List,
            namedViewMode: ColorSelectorViewMode.List);

        var tab = Assert.Single(tabs);
        Assert.True(tab.HasRows);
        Assert.Equal(1, tab.GridColumns);
    }

    [Fact]
    internal void CreateTabs_標準タブの項目は呼び出し間で共有する()
    {
        var first = ColorSelectorPresenter.CreateTabs(false, false, true, true, [], []);
        var second = ColorSelectorPresenter.CreateTabs(false, false, true, true, [], []);

        Assert.Same(
            Assert.Single(first, tab => tab.Key == "named").Items,
            Assert.Single(second, tab => tab.Key == "named").Items);
        Assert.Same(
            Assert.Single(first, tab => tab.IsPicker),
            Assert.Single(second, tab => tab.IsPicker));
    }

    [Fact]
    internal void ResolveTabForViewMode_格子への切替は列数を反映する()
    {
        var custom = new ColorSelectorTabSpec("枠線", "custom:枠線", 0, []);

        Assert.Equal(0, ColorSelectorPresenter.ResolveTabForViewMode(custom, ColorSelectorViewMode.List).Columns);
        Assert.Equal(ColorSelectorMetrics.TileSwatchColumns, ColorSelectorPresenter.ResolveTabForViewMode(custom, ColorSelectorViewMode.SwatchGrid).Columns);
    }

    [Fact]
    internal void FormatDisplayText_カスタムの色名には不透明度を足す()
    {
        Assert.Equal("枠線の赤+50%", ColorSelectorPresenter.FormatDisplayText("#80DC2626", ColorTextFormat.NameWithAlpha, CustomTabs()));
        Assert.Equal("#FFDC2626", ColorSelectorPresenter.FormatDisplayText("#FFDC2626", ColorTextFormat.HexCode, CustomTabs()));
    }

    [Fact]
    internal void ResolveCustomName_値は色として比べる()
    {
        var customTabs = (ColorSelectorCustomTab[])[new("枠線", [new ColorSelectorCustomColor("赤", "Red")])];

        Assert.Equal("赤", ColorSelectorPresenter.ResolveCustomName("#FFFF0000", customTabs));
    }

    [Fact]
    internal void ResolveCustomNameValue_名前の照合は大文字小文字を無視する()
    {
        var customTabs = (ColorSelectorCustomTab[])[new("枠線", [new ColorSelectorCustomColor("Border", "#FFDC2626")])];

        Assert.Equal("#FFDC2626", ColorSelectorPresenter.ResolveCustomNameValue(" border ", customTabs));
        Assert.Null(ColorSelectorPresenter.ResolveCustomNameValue("Other", customTabs));
    }

    [Fact]
    internal void PlanItemSelection_テーマの識別子を写して確定を通知する()
    {
        var plan = ColorSelectorPresenter.PlanItemSelection(
            new ColorSelectorItem("テーマ: 背景", "#FFF7F8FA", ColorSelectorCategory.Theme, "背景"));

        Assert.Equal("#FFF7F8FA", plan.Value);
        Assert.Equal("背景", plan.ThemeKey);
        Assert.True(plan.RaiseApplied);
    }

    [Fact]
    internal void PlanPickerRealtimeSelection_リアルタイム変更は確定を通知しない()
    {
        var plan = ColorSelectorPresenter.PlanPickerRealtimeSelection("#FF0000");

        Assert.Null(plan.ThemeKey);
        Assert.False(plan.RaiseApplied);
    }
}
