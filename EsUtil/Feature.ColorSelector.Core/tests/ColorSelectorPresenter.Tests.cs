using EsUtil.Platform.Core.Palette;
using Xunit;
using EsUtil.Feature.ColorSelector.Core.Layout;

namespace EsUtil.Feature.ColorSelector.Tests;

/// <summary><see cref="ColorSelectorPresenter"/> の単体テスト（タブ構成・表示テキスト・適用計画）。</summary>
public class ColorSelectorPresenterTests
{
    private static ColorSelectorItem[] ThemeItems() =>
    [
        new("背景", "#FFF7F8FA", ColorSelectorCategory.Theme, "背景"),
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
    internal void CreateTabs_題名が重複するカスタムタブはArgumentExceptionを送出する()
    {
        var customTabs = new ColorSelectorCustomTab[]
        {
            new("枠線", [new ColorSelectorCustomColor("枠線の赤", "#FFDC2626")]),
            new("枠線", [new ColorSelectorCustomColor("枠線の青", "#FF2563EB")]),
        };

        var exception = Assert.Throws<ArgumentException>(() => ColorSelectorPresenter.CreateTabs(
            showCustomTabs: true,
            showThemeColorTab: false,
            showNamedColorTab: false,
            showPickerTab: false,
            items: [],
            customTabs,
            showRepresentativeTab: false,
            representativeViewMode: ColorSelectorViewMode.List,
            namedViewMode: ColorSelectorViewMode.List));

        Assert.Equal("customTabs", exception.ParamName);
    }

    [Fact]
    internal void CreateTabs_空のカスタムタブが先にあっても重複する題名はArgumentExceptionを送出する()
    {
        var customTabs = new ColorSelectorCustomTab[]
        {
            new("枠線", []),
            new("枠線", [new ColorSelectorCustomColor("枠線の赤", "#FFDC2626")]),
        };

        var exception = Assert.Throws<ArgumentException>(() => ColorSelectorPresenter.CreateTabs(
            showCustomTabs: true,
            showThemeColorTab: false,
            showNamedColorTab: false,
            showPickerTab: false,
            items: [],
            customTabs,
            showRepresentativeTab: false,
            representativeViewMode: ColorSelectorViewMode.List,
            namedViewMode: ColorSelectorViewMode.List));

        Assert.Equal("customTabs", exception.ParamName);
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
            new ColorSelectorItem("背景", "#FFF7F8FA", ColorSelectorCategory.Theme, "背景"));

        Assert.Equal("#FFF7F8FA", plan.Value);
        Assert.Equal("背景", plan.ThemeKey);
        Assert.True(plan.ShouldRaiseApplied);
    }

    [Fact]
    internal void PlanPickerRealtimeSelection_リアルタイム変更は確定を通知しない()
    {
        var plan = ColorSelectorPresenter.PlanPickerRealtimeSelection("#FF0000");

        Assert.Null(plan.ThemeKey);
        Assert.False(plan.ShouldRaiseApplied);
    }

    [Fact]
    internal void PlanPickerSelection_確定は通知するがテーマの識別子を持たない()
    {
        var plan = ColorSelectorPresenter.PlanPickerSelection("#FF0000");

        Assert.Equal("#FF0000", plan.Value);
        Assert.Null(plan.ThemeKey);
        Assert.True(plan.ShouldRaiseApplied);
        Assert.Null(ColorSelectorPresenter.PlanPickerSelection(null).Value);
        Assert.Null(ColorSelectorPresenter.PlanPickerRealtimeSelection(null).Value);
    }

    [Fact]
    internal void PlanItemSelection_テーマでない項目は識別子を持たない()
    {
        var plan = ColorSelectorPresenter.PlanItemSelection(
            new ColorSelectorItem("Red", "Red", ColorSelectorCategory.Named));

        Assert.Equal("Red", plan.Value);
        Assert.Null(plan.ThemeKey);
        Assert.True(plan.ShouldRaiseApplied);
    }

    [Fact]
    internal void CreateItems_テーマの色を先頭に置き色名を後ろへ並べる()
    {
        var themeItems = ThemeItems();
        var items = ColorSelectorPresenter.CreateItems(themeItems, ColorSortMode.ByHue);
        var named = ColorEntry.GetSorted(ColorSortMode.ByHue);

        Assert.Equal(themeItems.Length + named.Count, items.Count);
        Assert.Same(themeItems[0], items[0]);
        Assert.All(items.Skip(themeItems.Length), item => Assert.Equal(ColorSelectorCategory.Named, item.Category));
        Assert.Equal(named.Select(static entry => entry.Name), items.Skip(themeItems.Length).Select(static item => item.Label));
    }

    [Fact]
    internal void CreateItems_並び順に応じて色名の並びを切り替える()
    {
        var byHue = ColorSelectorPresenter.CreateItems([], ColorSortMode.ByHue);
        var byName = ColorSelectorPresenter.CreateItems([], ColorSortMode.ByName);

        var firstByHue = ColorEntry.GetSorted(ColorSortMode.ByHue)[0].Name;
        var firstByName = ColorEntry.GetSorted(ColorSortMode.ByName)[0].Name;
        Assert.Equal(firstByHue, byHue[0].Label);
        Assert.Equal(firstByName, byName[0].Label);
    }

    [Fact]
    internal void CreateItems_nullのテーマ項目は例外を送出する()
        => Assert.Throws<ArgumentNullException>(() => ColorSelectorPresenter.CreateItems(null!, ColorSortMode.ByHue));

    [Fact]
    internal void CreateTabs_テーマタブは分類がThemeの項目だけを持つ()
    {
        var items = (ColorSelectorItem[])
        [
            new("背景", "#FFF7F8FA", ColorSelectorCategory.Theme, "背景"),
            new("Red", "Red", ColorSelectorCategory.Named),
            new("赤", "#FFDC2626", ColorSelectorCategory.Custom),
        ];

        var tab = Assert.Single(ColorSelectorPresenter.CreateTabs(false, true, false, false, items, []));

        Assert.Equal("テーマ", tab.Title);
        Assert.Equal("theme", tab.Key);
        Assert.Equal(0, tab.Columns);
        Assert.Equal("背景", Assert.Single(tab.Items).ThemeKey);
    }

    [Fact]
    internal void CreateTabs_表示の設定に応じて標準タブを隠す()
    {
        var tabs = ColorSelectorPresenter.CreateTabs(
            showCustomTabs: false,
            showThemeColorTab: false,
            showNamedColorTab: false,
            showPickerTab: false,
            ThemeItems(),
            CustomTabs(),
            showRepresentativeTab: false,
            representativeViewMode: ColorSelectorViewMode.SwatchGrid,
            namedViewMode: ColorSelectorViewMode.List);

        Assert.Empty(tabs);
    }

    [Fact]
    internal void CreateTabs_代表と色名の表示モードをタブの列数へ反映する()
    {
        var tabs = ColorSelectorPresenter.CreateTabs(
            showCustomTabs: false,
            showThemeColorTab: false,
            showNamedColorTab: true,
            showPickerTab: false,
            [],
            [],
            showRepresentativeTab: true,
            representativeViewMode: ColorSelectorViewMode.List,
            namedViewMode: ColorSelectorViewMode.SwatchGrid);

        var representative = Assert.Single(tabs, tab => tab.Key == "representative");
        var named = Assert.Single(tabs, tab => tab.Key == "named");
        Assert.Equal(0, representative.Columns);
        Assert.True(representative.HasRows);
        Assert.Equal(ColorSelectorMetrics.TileSwatchColumns, named.Columns);
    }

    [Fact]
    internal void CreateTabs_色名の並び順を指定できる()
    {
        var byHue = ColorSelectorPresenter.CreateTabs(
            false, false, true, false, [], [],
            showRepresentativeTab: false,
            representativeViewMode: ColorSelectorViewMode.List,
            namedViewMode: ColorSelectorViewMode.List,
            namedSortMode: ColorSortMode.ByHue);
        var byName = ColorSelectorPresenter.CreateTabs(
            false, false, true, false, [], [],
            showRepresentativeTab: false,
            representativeViewMode: ColorSelectorViewMode.List,
            namedViewMode: ColorSelectorViewMode.List,
            namedSortMode: ColorSortMode.ByName);

        Assert.Equal(
            ColorEntry.GetSorted(ColorSortMode.ByHue)[0].Name,
            Assert.Single(byHue).Items[0].Label);
        Assert.Equal(
            ColorEntry.GetSorted(ColorSortMode.ByName)[0].Name,
            Assert.Single(byName).Items[0].Label);
    }

    [Fact]
    internal void CreateTabs_並び順のないカスタムタブを飛ばす()
    {
        var tabs = ColorSelectorPresenter.CreateTabs(
            showCustomTabs: true,
            showThemeColorTab: false,
            showNamedColorTab: false,
            showPickerTab: false,
            [],
            [
                new ColorSelectorCustomTab("empty", []),
                new ColorSelectorCustomTab("ok", [new ColorSelectorCustomColor("赤", "#FF0000")], 4),
            ]);

        var tab = Assert.Single(tabs);
        Assert.Equal("ok", tab.Title);
        Assert.Equal("custom:ok", tab.Key);
        Assert.Equal(4, tab.Columns);
    }

    [Fact]
    internal void CreateTabs_行ごとのカスタムタブは行を平坦化して項目を持つ()
    {
        var custom = new ColorSelectorCustomTab(
            "行",
            rows:
            [
                [new ColorSelectorCustomColor("赤", "#FF0000"), new ColorSelectorCustomColor("緑", "#00FF00")],
                [new ColorSelectorCustomColor("青", "#0000FF")],
            ]);

        var tab = Assert.Single(ColorSelectorPresenter.CreateTabs(true, false, false, false, [], [custom]));

        Assert.Equal(2, tab.GridColumns);
        Assert.Equal("赤", tab.Items[0].Label);
        Assert.Equal("緑", tab.Items[1].Label);
        Assert.Equal("青", tab.Items[2].Label);
        Assert.Equal(2, tab.Rows!.Count);
    }

    [Fact]
    internal void CreateTabs_nullの項目やタブ一覧は例外を送出する()
    {
        Assert.Throws<ArgumentNullException>(() => ColorSelectorPresenter.CreateTabs(false, false, false, false, null!, []));
        Assert.Throws<ArgumentNullException>(() => ColorSelectorPresenter.CreateTabs(false, false, false, false, [], null!));
        Assert.Throws<ArgumentNullException>(() => ColorSelectorPresenter.CreateTabs(false, false, false, false, null!, [], false, ColorSelectorViewMode.List, ColorSelectorViewMode.List));
        Assert.Throws<ArgumentNullException>(() => ColorSelectorPresenter.CreateTabs(false, false, false, false, [], null!, false, ColorSelectorViewMode.List, ColorSelectorViewMode.List));
    }

    [Fact]
    internal void ResolveTabForViewMode_nullのタブは例外を送出する()
        => Assert.Throws<ArgumentNullException>(() => ColorSelectorPresenter.ResolveTabForViewMode(null!, ColorSelectorViewMode.List));

    [Fact]
    internal void ResolveTabForViewMode_表示モードごとに列数を決める()
    {
        var representative = new ColorSelectorTabSpec(
            "代表",
            "representative",
            0,
            [],
            Rows: [new ColorSelectorItem[2], new ColorSelectorItem[5]]);
        var named = new ColorSelectorTabSpec("色名", "named", 0, []);
        var customGrid = new ColorSelectorTabSpec("格子", "custom:格子", 6, []);

        Assert.Equal(0, ColorSelectorPresenter.ResolveTabForViewMode(representative, ColorSelectorViewMode.List).Columns);
        Assert.Equal(5, ColorSelectorPresenter.ResolveTabForViewMode(representative, ColorSelectorViewMode.SwatchGrid).Columns);
        Assert.Equal(0, ColorSelectorPresenter.ResolveTabForViewMode(named, ColorSelectorViewMode.List).Columns);
        Assert.Equal(ColorSelectorMetrics.TileSwatchColumns, ColorSelectorPresenter.ResolveTabForViewMode(named, ColorSelectorViewMode.SwatchGrid).Columns);
        Assert.Equal(6, ColorSelectorPresenter.ResolveTabForViewMode(customGrid, ColorSelectorViewMode.SwatchGrid).Columns);
        Assert.Equal(0, ColorSelectorPresenter.ResolveTabForViewMode(customGrid, ColorSelectorViewMode.List).Columns);
    }

    [Fact]
    internal void FormatDisplayText_一致する色名がなければ色名の表記に従う()
    {
        var customTabs = (ColorSelectorCustomTab[])[new("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])];
        var normalized = "#FF0000FF";

        Assert.Equal(
            ColorString.ToText(normalized, ColorTextFormat.NameWithAlpha),
            ColorSelectorPresenter.FormatDisplayText(normalized, ColorTextFormat.NameWithAlpha, customTabs));
    }

    [Fact]
    internal void FormatDisplayText_カスタム名にはアルファの不透明度も足す()
    {
        var customTabs = (ColorSelectorCustomTab[])[new("枠線", [new ColorSelectorCustomColor("枠線の赤", "#FFDC2626")])];

        Assert.Equal("枠線の赤", ColorSelectorPresenter.FormatDisplayText("#FFDC2626", ColorTextFormat.NameWithAlpha, customTabs));
        Assert.Equal("枠線の赤+50%", ColorSelectorPresenter.FormatDisplayText("#80DC2626", ColorTextFormat.NameWithAlpha, customTabs));
        Assert.Equal("枠線の赤+80%", ColorSelectorPresenter.FormatDisplayText("#CCDC2626", ColorTextFormat.NameWithAlpha, customTabs));
    }

    [Fact]
    internal void FormatDisplayText_nullのカスタムタブ一覧は例外を送出する()
        => Assert.Throws<ArgumentNullException>(() => ColorSelectorPresenter.FormatDisplayText("#FF0000", ColorTextFormat.NameWithAlpha, null!));

    [Fact]
    internal void FormatDisplayText_標準の代表色は日本語名と不透明度で表示する()
    {
        Assert.Equal("赤", ColorSelectorPresenter.FormatDisplayText("#FFDC2626", ColorTextFormat.NameWithAlpha, []));
        Assert.Equal("赤+50%", ColorSelectorPresenter.FormatDisplayText("#80DC2626", ColorTextFormat.NameWithAlpha, []));
    }

    [Fact]
    internal void CreateTabs_代表色の格子は系統ごとの行で並べる()
    {
        var tab = Assert.Single(ColorSelectorPresenter.CreateTabs(
            showCustomTabs: false,
            showThemeColorTab: false,
            showNamedColorTab: false,
            showPickerTab: false,
            ThemeItems(),
            [],
            showRepresentativeTab: true,
            representativeViewMode: ColorSelectorViewMode.SwatchGrid,
            namedViewMode: ColorSelectorViewMode.List));

        Assert.True(tab.HasRows);
        Assert.Equal(14, tab.GridRows.Count);
        Assert.Equal(8, tab.GridColumns);
        Assert.Equal(112, tab.Items.Count);
        Assert.All(tab.GridRows, row => Assert.Equal(8, row.Count));
        Assert.All(tab.Items, item => Assert.Equal(ColorSelectorCategory.Representative, item.Category));
    }

    [Fact]
    internal void CreateTabs_カスタムタブは指定した列数を保つ()
    {
        var tabs = ColorSelectorPresenter.CreateTabs(
            showCustomTabs: true,
            showThemeColorTab: true,
            showNamedColorTab: false,
            showPickerTab: false,
            ThemeItems(),
            [
                new ColorSelectorCustomTab("代表", [new ColorSelectorCustomColor("赤", "#FFDC2626")], 6),
                new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("青", "#FF2563EB")]),
            ]);

        Assert.Equal(3, tabs.Count);
        Assert.Equal("代表", tabs[0].Title);
        Assert.Equal(6, tabs[0].Columns);
        Assert.False(tabs[0].IsList);
        Assert.True(tabs[1].IsList);
        Assert.True(tabs[2].IsList);
        Assert.Equal(0, tabs[2].Columns);
        Assert.Equal(ColorSelectorCategory.Theme, Assert.Single(tabs[2].Items).Category);
    }

    [Fact]
    internal void ResolveCustomName_空や未一致やnullのタブはnullを返す()
    {
        var customTabs = (ColorSelectorCustomTab[])[new("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])];

        Assert.Null(ColorSelectorPresenter.ResolveCustomName("", customTabs));
        Assert.Null(ColorSelectorPresenter.ResolveCustomName("NotAColor", customTabs));
        Assert.Null(ColorSelectorPresenter.ResolveCustomName("#FF0000FF", customTabs));
        Assert.Equal("赤", ColorSelectorPresenter.ResolveCustomName("#FFDC2626", [null!, customTabs[0]]));
        Assert.Null(ColorSelectorPresenter.ResolveCustomName("#FFDC2626", [new("空", [null!, new ColorSelectorCustomColor("値なし", " ")])]));
    }

    [Fact]
    internal void ResolveCustomName_nullのカスタムタブ一覧は例外を送出する()
        => Assert.Throws<ArgumentNullException>(() => ColorSelectorPresenter.ResolveCustomName("#FF0000", null!));

    [Fact]
    internal void ResolveCustomNameValue_空や空白や未一致はnullを返す()
    {
        var customTabs = (ColorSelectorCustomTab[])[new("枠線", [new ColorSelectorCustomColor("Red", "#FFDC2626")])];

        Assert.Null(ColorSelectorPresenter.ResolveCustomNameValue(null, customTabs));
        Assert.Null(ColorSelectorPresenter.ResolveCustomNameValue("", customTabs));
        Assert.Null(ColorSelectorPresenter.ResolveCustomNameValue("   ", customTabs));
        Assert.Null(ColorSelectorPresenter.ResolveCustomNameValue("Blue", customTabs));
        Assert.Null(ColorSelectorPresenter.ResolveCustomNameValue("Red", []));
    }

    [Fact]
    internal void ResolveCustomNameValue_nullのタブや空の項目を飛ばす()
    {
        var customTabs = (ColorSelectorCustomTab[])
        [
            null!,
            new("空", [null!, new ColorSelectorCustomColor("値なし", " ")]),
            new("枠線", [new ColorSelectorCustomColor("Border", "Red")]),
        ];

        Assert.Equal("Red", ColorSelectorPresenter.ResolveCustomNameValue("border", customTabs));
    }

    [Fact]
    internal void ResolveCustomNameValue_nullのカスタムタブ一覧は例外を送出する()
        => Assert.Throws<ArgumentNullException>(() => ColorSelectorPresenter.ResolveCustomNameValue("Red", null!));

    [Fact]
    internal void PlanItemSelection_nullの項目は例外を送出する()
        => Assert.Throws<ArgumentNullException>(() => ColorSelectorPresenter.PlanItemSelection(null!));

    [Theory]
    [InlineData("Red", "#FFFF0000", true)]
    [InlineData("Red+50%", "#80FF0000", true)]
    [InlineData("#80FF0000", "#80FF0000", true)]
    [InlineData("#80FF0000", "#FFFF0000", false)]
    [InlineData("NotAColor", "NotAColor", false)]
    [InlineData(null, "#FFFF0000", false)]
    [InlineData("Red", null, false)]
    internal void IsSameColor_不透明度を含むARGBで一致を判定する(string? left, string? right, bool expected)
        => Assert.Equal(expected, ColorSelectorPresenter.IsSameColor(left, right));

    [Fact]
    internal void FormatColorToolTip_一致する色を定義するタブの色名を列挙する()
    {
        var tabs = (ColorSelectorTabSpec[])
        [
            new("枠線", "custom:枠線", 0,
            [
                new ColorSelectorItem("枠線の赤", "#FFDC2626", ColorSelectorCategory.Custom),
                new ColorSelectorItem("枠線の半透明赤", "#80DC2626", ColorSelectorCategory.Custom),
            ]),
            new("代表", "representative", 0,
            [
                new ColorSelectorItem("赤", "#FFDC2626", ColorSelectorCategory.Representative),
            ]),
            new("色名", "named", 0,
            [
                new ColorSelectorItem("Red", "Red", ColorSelectorCategory.Named),
            ]),
        ];

        Assert.Equal("#FFDC2626 （枠線の赤, 赤）", ColorSelectorPresenter.FormatColorToolTip("#FFDC2626", tabs));
        Assert.Equal("#80DC2626 （枠線の半透明赤+50%）", ColorSelectorPresenter.FormatColorToolTip("#80DC2626", tabs));
    }

    [Fact]
    internal void FormatColorToolTip_同じ表示色名は重複して列挙しない()
    {
        var tabs = (ColorSelectorTabSpec[])
        [
            new("枠線", "custom:枠線", 0,
            [
                new ColorSelectorItem("赤", "#FFFF0000", ColorSelectorCategory.Custom),
            ]),
            new("内側", "custom:内側", 0,
            [
                new ColorSelectorItem("赤", "Red", ColorSelectorCategory.Custom),
            ]),
        ];

        Assert.Equal("#FFFF0000 （赤）", ColorSelectorPresenter.FormatColorToolTip("#FFFF0000", tabs));
    }

    [Fact]
    internal void FormatColorToolTip_どのタブにも無い色は色名の表記に従う()
    {
        var tabs = (ColorSelectorTabSpec[])[new("枠線", "custom:枠線", 0, [])];

        Assert.Equal("#FF123456", ColorSelectorPresenter.FormatColorToolTip("#FF123456", tabs));
        Assert.Equal("#80FF0000 （Red+50%）", ColorSelectorPresenter.FormatColorToolTip("#80FF0000", tabs));
    }

    [Fact]
    internal void FormatColorToolTip_nullのタブ一覧は例外を送出する()
        => Assert.Throws<ArgumentNullException>(() => ColorSelectorPresenter.FormatColorToolTip("#FF0000", null!));

    [Theory]
    [InlineData("Red", "#FFFF0000", true, false)]
    [InlineData("Red+50%", "#80FF0000", true, false)]
    [InlineData("枠線の赤", "#FFDC2626", true, false)]
    [InlineData("#80DC2626", "#80DC2626", true, false)]
    [InlineData("", "", false, false)]
    [InlineData("NotAColor", "NotAColor", false, true)]
    [InlineData(null, "", false, false)]
    internal void EvaluateInput_入力を正規化し検証状態を返す(string? text, string expectedNormalized, bool expectedValid, bool expectedError)
    {
        var result = ColorSelectorPresenter.EvaluateInput(text, CustomTabs());

        Assert.Equal(expectedNormalized, result.Normalized);
        Assert.Equal(expectedValid, result.IsValid);
        Assert.Equal(expectedError, result.Validation.HasError);
        Assert.Equal(expectedError ? ColorValidation.InvalidColorMessage : null, result.Validation.Message);
    }

    [Fact]
    internal void EvaluateInput_nullのカスタムタブ一覧は例外を送出する()
        => Assert.Throws<ArgumentNullException>(() => ColorSelectorPresenter.EvaluateInput("Red", null!));

    [Fact]
    internal void TryResolveThemeColor_項目から識別子に一致する色を返す()
    {
        var items = (ColorSelectorItem[])
        [
            new("背景", "#FFF7F8FA", ColorSelectorCategory.Theme, "背景"),
            new("文字", "#FF000000", ColorSelectorCategory.Theme, "文字"),
            new("Red", "Red", ColorSelectorCategory.Named),
        ];

        Assert.True(ColorSelectorPresenter.TryResolveThemeColor(items, "文字", out var hex));
        Assert.Equal("#FF000000", hex);
        Assert.False(ColorSelectorPresenter.TryResolveThemeColor(items, "存在しない", out hex));
        Assert.Equal(string.Empty, hex);
        Assert.False(ColorSelectorPresenter.TryResolveThemeColor(items, null, out _));
    }

    [Fact]
    internal void TryResolveThemeColor_nullの項目は例外を送出する()
        => Assert.Throws<ArgumentNullException>(() => ColorSelectorPresenter.TryResolveThemeColor(null!, "背景", out _));

    [Fact]
    internal void StandardTabTitles_標準タブの題名を並び順で持つ()
        => Assert.Equal(["代表", "色名", "テーマ", "Picker"], ColorSelectorPresenter.StandardTabTitles);

    [Fact]
    internal void CreateTabs_オプション指定で表示の設定をまとめて渡せる()
    {
        var tabs = ColorSelectorPresenter.CreateTabs(
            ThemeItems(),
            CustomTabs(),
            new ColorSelectorTabOptions
            {
                ShowThemeColorTab = false,
                ShowNamedColorTab = false,
                ShowPickerTab = false,
                ShowRepresentativeTab = false,
                ShowCustomTabs = true,
            });

        var only = Assert.Single(tabs);
        Assert.Equal("枠線", only.Title);
    }

    [Fact]
    internal void CreateTabs_オプションのnullは例外を送出する()
        => Assert.Throws<ArgumentNullException>(() => ColorSelectorPresenter.CreateTabs([], [], null!));

    [Fact]
    internal void FindTabIndex_識別子に一致する位置を返す()
    {
        var tabs = (ColorSelectorTabSpec[])
        [
            new("代表", "representative", 0, []),
            new("色名", "named", 0, []),
        ];

        Assert.Equal(1, ColorSelectorPresenter.FindTabIndex(tabs, "named"));
        Assert.Equal(-1, ColorSelectorPresenter.FindTabIndex(tabs, "picker"));
        Assert.Equal(-1, ColorSelectorPresenter.FindTabIndex(tabs, null));
        Assert.Throws<ArgumentNullException>(() => ColorSelectorPresenter.FindTabIndex(null!, "named"));
    }

    [Fact]
    internal void FindColorTabIndex_Picker以外の先頭を返す()
    {
        var tabs = (ColorSelectorTabSpec[])
        [
            new("Picker", "picker", 0, [], IsPicker: true),
            new("代表", "representative", 0, []),
        ];

        Assert.Equal(1, ColorSelectorPresenter.FindColorTabIndex(tabs));
        Assert.Equal(-1, ColorSelectorPresenter.FindColorTabIndex([new("Picker", "picker", 0, [], IsPicker: true)]));
    }

    [Fact]
    internal void ResolveInitialTabIndex_前回のタブを優先しPickerは避ける()
    {
        var tabs = (ColorSelectorTabSpec[])
        [
            new("Picker", "picker", 0, [], IsPicker: true),
            new("代表", "representative", 0, []),
            new("色名", "named", 0, []),
        ];

        Assert.Equal(2, ColorSelectorPresenter.ResolveInitialTabIndex(tabs, "named"));
        Assert.Equal(1, ColorSelectorPresenter.ResolveInitialTabIndex(tabs, "picker"));
        Assert.Equal(1, ColorSelectorPresenter.ResolveInitialTabIndex(tabs, null));
        Assert.Equal(0, ColorSelectorPresenter.ResolveInitialTabIndex([new("Picker", "picker", 0, [], IsPicker: true)], null));
        Assert.Equal(-1, ColorSelectorPresenter.ResolveInitialTabIndex([], null));
    }

    [Fact]
    internal void PlanViewModeChange_対象のタブだけを更新し代表色名の表示モードを保つ()
    {
        var tabs = (ColorSelectorTabSpec[])
        [
            new("代表", "representative", 0, [], Rows: [[new("赤", "#FFDC2626", ColorSelectorCategory.Representative)]]),
            new("色名", "named", 0, []),
            new("枠線", "custom:枠線", 0, []),
        ];

        var custom = ColorSelectorPresenter.PlanViewModeChange(
            tabs, "custom:枠線", ColorSelectorViewMode.SwatchGrid, ColorSelectorViewMode.List, ColorSelectorViewMode.SwatchGrid);

        Assert.NotNull(custom);
        Assert.Equal(2, custom.Value.TabIndex);
        Assert.Equal(ColorSelectorMetrics.TileSwatchColumns, custom.Value.Tab.Columns);
        Assert.Equal(ColorSelectorViewMode.List, custom.Value.RepresentativeViewMode);
        Assert.Equal(ColorSelectorViewMode.SwatchGrid, custom.Value.NamedViewMode);

        var named = ColorSelectorPresenter.PlanViewModeChange(
            tabs, "named", ColorSelectorViewMode.List, ColorSelectorViewMode.List, ColorSelectorViewMode.SwatchGrid);

        Assert.NotNull(named);
        Assert.Equal(0, named.Value.Tab.Columns);
        Assert.Equal(ColorSelectorViewMode.List, named.Value.RepresentativeViewMode);
        Assert.Equal(ColorSelectorViewMode.List, named.Value.NamedViewMode);
        Assert.Null(ColorSelectorPresenter.PlanViewModeChange(tabs, "picker", ColorSelectorViewMode.List, ColorSelectorViewMode.List, ColorSelectorViewMode.List));
        Assert.Null(ColorSelectorPresenter.PlanViewModeChange(tabs, null, ColorSelectorViewMode.List, ColorSelectorViewMode.List, ColorSelectorViewMode.List));
    }

    [Fact]
    internal void FindItemIndex_同じカラーコードの項目の位置を返す()
    {
        var items = (ColorSelectorItem[])
        [
            new("赤", "#FFDC2626", ColorSelectorCategory.Custom),
            new("半透明の赤", "#80DC2626", ColorSelectorCategory.Custom),
        ];

        Assert.Equal(0, ColorSelectorPresenter.FindItemIndex(items, "#FFDC2626"));
        Assert.Equal(1, ColorSelectorPresenter.FindItemIndex(items, "#80DC2626"));
        Assert.Equal(-1, ColorSelectorPresenter.FindItemIndex(items, "#FFDC2625"));
        Assert.Equal(-1, ColorSelectorPresenter.FindItemIndex(items, null));
        Assert.Throws<ArgumentNullException>(() => ColorSelectorPresenter.FindItemIndex(null!, "#FFDC2626"));
    }

    [Fact]
    internal void ResolveDisplayName_表示中のタブの左から最初の一致だけを返す()
    {
        var tabs = (ColorSelectorTabSpec[])
        [
            new("代表", "representative", 0,
            [
                new("赤", "#FFDC2626", ColorSelectorCategory.Representative),
            ]),
            new("枠線", "custom:枠線", 0,
            [
                new("枠線の赤", "#FFDC2626", ColorSelectorCategory.Custom),
            ]),
        ];

        Assert.Equal("赤", ColorSelectorPresenter.ResolveDisplayName("#FFDC2626", tabs));
        Assert.Equal("赤+50%", ColorSelectorPresenter.ResolveDisplayName("#80DC2626", tabs));
        Assert.Equal("枠線の赤", ColorSelectorPresenter.ResolveDisplayName("#FFDC2626", [tabs[1]]));
        Assert.Null(ColorSelectorPresenter.ResolveDisplayName("#FF123456", tabs));
        Assert.Null(ColorSelectorPresenter.ResolveDisplayName("NotAColor", tabs));
        Assert.Throws<ArgumentNullException>(() => ColorSelectorPresenter.ResolveDisplayName("#FFDC2626", null!));
    }

    [Fact]
    internal void FormatTabDisplayText_タブの並びから左優先で色名を表示しカラーコード表記は変えない()
    {
        var tabs = (ColorSelectorTabSpec[])
        [
            new("Picker", "picker", 0, [], IsPicker: true),
            new("枠線", "custom:枠線", 0,
            [
                new("枠線の赤", "#FFDC2626", ColorSelectorCategory.Custom),
            ]),
            new("代表", "representative", 0,
            [
                new("赤", "#FFDC2626", ColorSelectorCategory.Representative),
            ]),
        ];

        Assert.Equal("枠線の赤+50%", ColorSelectorPresenter.FormatTabDisplayText("#80DC2626", ColorTextFormat.NameWithAlpha, tabs));
        Assert.Equal("#80DC2626", ColorSelectorPresenter.FormatTabDisplayText("#80DC2626", ColorTextFormat.HexCode, tabs));
        Assert.Equal("Red+50%", ColorSelectorPresenter.FormatTabDisplayText("#80FF0000", ColorTextFormat.NameWithAlpha, tabs));
        Assert.Throws<ArgumentNullException>(() => ColorSelectorPresenter.FormatTabDisplayText("#FFDC2626", ColorTextFormat.NameWithAlpha, null!));
    }
}
