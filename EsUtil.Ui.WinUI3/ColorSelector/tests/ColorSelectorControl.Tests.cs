using EsUtil.Platform.Core.Palette;
using EsUtil.Feature.ColorSelector;
using EsUtil.Ui.WinUI3.ColorSelector.Logging;
using Xunit;

namespace EsUtil.Ui.WinUI3.ColorSelector.Tests;

/// <summary>色選択コントロール（WinUI 3 版）のテスト。</summary>
/// <remarks>
/// WinUI のコントロールは XAML ランタイム（<c>Application</c>）を必要とするため、コントロールを生成せずに
/// 検証できる範囲（色文字列の規則がコアと一致すること・一覧のタブの決め方・格子の行数・入力欄の表示・
/// 一覧の幅の決め方・ログ定義）を対象にする。
/// タブ・格子・表示・幅はコントロールが内部で使う純粋関数（<c>internal static</c>）を直接呼ぶ。
/// 実際の入力と表示はサンプル アプリと利用側アプリで確認する。
/// </remarks>
[Collection(ColorSelectorLogPrefix.Name)]
public class ColorSelectorControlTests
{
    [Fact]
    internal void 保存値の形式は色名から作れる()
        => Assert.Equal("#FFFF0000", ColorString.ToArgbHex("Red"));

    [Fact]
    internal void 不透明度はアルファへ合成される()
        => Assert.Equal("#80FF0000", ColorString.ToArgbHex("Red+50%"));

    [Fact]
    internal void 並び順の指定はコアの列挙を使う()
    {
        Assert.NotEmpty(ColorEntry.GetSorted(ColorSortMode.ByName));
        Assert.NotEmpty(ColorEntry.GetSorted(ColorSortMode.ByHue));
    }

    [Fact]
    internal void 無効な入力は検証で検出できる()
    {
        Assert.True(ColorValidation.IsValid("Red"));
        Assert.False(ColorValidation.IsValid("NotAColor"));
        Assert.Equal(ColorValidation.InvalidColorMessage, ColorValidation.Determine("NotAColor", false).Message);
    }

    // ====================================================================
    // 一覧のタブ（コントロールを作らずに検証する範囲）
    // ====================================================================

    /// <summary>一覧がテーマカラーと色名のタブに分かれることを検証する。</summary>
    /// <remarks>
    /// テーマの色は数が多いため、色名と同じ一覧へ混ぜると目的の色を探しにくい。<br/>
    /// タブで分類を切り替え、一覧はその分類の項目だけを持つ。
    /// </remarks>
    [Fact]
    internal void 一覧はテーマカラーと色名のタブに分かれる()
    {
        var tabs = ColorSelectorPresenter.CreateTabs(
            showCustomTabs: false,
            showThemeColorTab: true,
            showNamedColorTab: true,
            showPickerTab: false,
            SampleItems(),
            customTabs: (ColorSelectorCustomTab[])[]);

        Assert.Equal((string[])["色名", "テーマ"], tabs.Select(tab => tab.Title));
        Assert.All(tabs, tab => Assert.True(tab.IsList));
        Assert.All(tabs[0].Items, item => Assert.Equal(ColorSelectorCategory.Named, item.Category));
        Assert.All(tabs[1].Items, item => Assert.Equal(ColorSelectorCategory.Theme, item.Category));
        Assert.Contains(tabs[0].Items, item => item.Value == "Red");
    }

    /// <summary>タブの並びが「カスタム → 代表 → 色名 → テーマ → Picker」であることを検証する。</summary>
    /// <remarks>カスタム タブは標準タブの左側へ置く。</remarks>
    [Fact]
    internal void タブの並びは標準タブの後ろにカスタムタブを置く()
    {
        var tabs = ColorSelectorPresenter.CreateTabs(
            showCustomTabs: true,
            showThemeColorTab: true,
            showNamedColorTab: true,
            showPickerTab: true,
            SampleItems(),
            (ColorSelectorCustomTab[])
            [
                new ColorSelectorCustomTab("枠線", (ColorSelectorCustomColor[])[new ColorSelectorCustomColor("赤", "#FFDC2626")]),
                new ColorSelectorCustomTab("内側", (ColorSelectorCustomColor[])[new ColorSelectorCustomColor("白", "#FFFFFFFF")]),
            ],
            showRepresentativeTab: true,
            representativeViewMode: ColorSelectorViewMode.SwatchGrid,
            namedViewMode: ColorSelectorViewMode.List);

        Assert.Equal((string[])["枠線", "内側", "代表", "色名", "テーマ", "Picker"], tabs.Select(tab => tab.Title));
        var picker = Assert.Single(tabs, tab => tab.IsPicker);
        Assert.Equal("Picker", picker.Title);
        Assert.Empty(picker.Items);
    }

    /// <summary>Picker タブだけなら一覧タブを作らず直接ピッカーへ進むことを検証する。</summary>
    [Fact]
    internal void Pickerだけなら一覧タブを作らない()
    {
        var tabs = ColorSelectorPresenter.CreateTabs(
            showCustomTabs: false,
            showThemeColorTab: false,
            showNamedColorTab: false,
            showPickerTab: true,
            SampleItems(),
            (ColorSelectorCustomTab[])[],
            showRepresentativeTab: false,
            representativeViewMode: ColorSelectorViewMode.SwatchGrid,
            namedViewMode: ColorSelectorViewMode.List);

        var tab = Assert.Single(tabs);

        Assert.True(tab.IsPicker);
        Assert.True(ColorSelectorLayoutMath.ShouldShowTabStrip(tabs.Count, showTabTitles: true));
    }

    [Fact]
    internal void 代表色と色名の表示モードを切り替えられる()
    {
        var tabs = ColorSelectorPresenter.CreateTabs(
            showCustomTabs: false,
            showThemeColorTab: false,
            showNamedColorTab: true,
            showPickerTab: true,
            SampleItems(),
            (ColorSelectorCustomTab[])[],
            showRepresentativeTab: true,
            representativeViewMode: ColorSelectorViewMode.List,
            namedViewMode: ColorSelectorViewMode.SwatchGrid);

        var representative = Assert.Single(tabs, tab => tab.Key == "representative");
        var named = Assert.Single(tabs, tab => tab.Key == "named");

        Assert.Equal(0, representative.Columns);
        Assert.True(named.Columns >= 1);
    }

    /// <summary>表示モードの切替でタブの列数を再構築できることを検証する。</summary>
    [Fact]
    internal void 表示モードの切替はタブの列数へ反映する()
    {
        var representative = new ColorSelectorTabSpec(
            "代表",
            "representative",
            8,
            (ColorSelectorItem[])[]);
        var named = new ColorSelectorTabSpec(
            "色名",
            "named",
            8,
            (ColorSelectorItem[])[]);
        var custom = new ColorSelectorTabSpec(
            "枠線",
            "custom:枠線",
            6,
            (ColorSelectorItem[])[]);

        Assert.Equal(0, ColorSelectorPresenter.ResolveTabForViewMode(representative, ColorSelectorViewMode.List).Columns);
        Assert.Equal(8, ColorSelectorPresenter.ResolveTabForViewMode(representative, ColorSelectorViewMode.SwatchGrid).Columns);
        Assert.Equal(0, ColorSelectorPresenter.ResolveTabForViewMode(named, ColorSelectorViewMode.List).Columns);
        Assert.Equal(8, ColorSelectorPresenter.ResolveTabForViewMode(named, ColorSelectorViewMode.SwatchGrid).Columns);
        Assert.Equal(0, ColorSelectorPresenter.ResolveTabForViewMode(custom, ColorSelectorViewMode.List).Columns);
        Assert.Equal(6, ColorSelectorPresenter.ResolveTabForViewMode(custom, ColorSelectorViewMode.SwatchGrid).Columns);
    }

    /// <summary>リスト表示の行が左側で詰まらない余白を持つことを検証する。</summary>
    [Fact]
    internal void リスト表示の行には左の余白を持つ()
        => Assert.Equal(8.0, ColorSelectorControl.ListRowLeftPadding);

    /// <summary>代表色・色名・Pickerの標準項目をコントロール間で共有することを検証する。</summary>
    [Fact]
    internal void 標準タブの項目はコントロール間で共有する()
    {
        var first = ColorSelectorPresenter.CreateTabs(
            showCustomTabs: false,
            showThemeColorTab: false,
            showNamedColorTab: true,
            showPickerTab: true,
            SampleItems(),
            (ColorSelectorCustomTab[])[],
            showRepresentativeTab: true,
            representativeViewMode: ColorSelectorViewMode.SwatchGrid,
            namedViewMode: ColorSelectorViewMode.List);

        var second = ColorSelectorPresenter.CreateTabs(
            showCustomTabs: false,
            showThemeColorTab: false,
            showNamedColorTab: true,
            showPickerTab: true,
            SampleItems(),
            (ColorSelectorCustomTab[])[],
            showRepresentativeTab: true,
            representativeViewMode: ColorSelectorViewMode.SwatchGrid,
            namedViewMode: ColorSelectorViewMode.List);

        Assert.Same(
            Assert.Single(first, tab => tab.Key == "representative").Items,
            Assert.Single(second, tab => tab.Key == "representative").Items);
        Assert.Same(
            Assert.Single(first, tab => tab.Key == "named").Items,
            Assert.Single(second, tab => tab.Key == "named").Items);
        Assert.Same(
            Assert.Single(first, tab => tab.Key == "picker"),
            Assert.Single(second, tab => tab.Key == "picker"));
    }

    /// <summary>カスタム タブと「Picker」タブを個別に隠せることを検証する。</summary>
    /// <remarks>色名の入力とテーマ・色名の一覧だけを使う場面では、余分なタブを出さない。</remarks>
    [Fact]
    internal void カスタムとPickerのタブは個別に隠せる()
    {
        ColorSelectorCustomTab[] customTabs =
        [
            new ColorSelectorCustomTab("代表", (ColorSelectorCustomColor[])[new ColorSelectorCustomColor("赤", "#FFDC2626")]),
        ];

        var withoutPicker = ColorSelectorPresenter.CreateTabs(
            showCustomTabs: true,
            showThemeColorTab: false,
            showNamedColorTab: false,
            showPickerTab: false,
            SampleItems(),
            customTabs);

        Assert.DoesNotContain(withoutPicker, tab => tab.IsPicker);
        Assert.Contains(withoutPicker, tab => tab.Title == "代表");

        var withoutCustom = ColorSelectorPresenter.CreateTabs(
            showCustomTabs: false,
            showThemeColorTab: false,
            showNamedColorTab: false,
            showPickerTab: true,
            SampleItems(),
            customTabs);

        Assert.DoesNotContain(withoutCustom, tab => tab.Title == "代表");
        Assert.Contains(withoutCustom, tab => tab.IsPicker);
    }

    /// <summary>テーマの色と色名のタブを隠すと、カスタム タブだけになることを検証する。</summary>
    [Fact]
    internal void 既存のタブは隠せる()
    {
        var tabs = ColorSelectorPresenter.CreateTabs(
            showCustomTabs: true,
            showThemeColorTab: false,
            showNamedColorTab: false,
            showPickerTab: false,
            SampleItems(),
            (ColorSelectorCustomTab[])
            [
                new ColorSelectorCustomTab("代表", (ColorSelectorCustomColor[])
                [
                    new ColorSelectorCustomColor("赤", "#FFDC2626"),
                    new ColorSelectorCustomColor("青", "#FF2563EB"),
                ]),
            ]);

        var only = Assert.Single(tabs);

        Assert.Equal("代表", only.Title);
        Assert.Equal((string[])["#FFDC2626", "#FF2563EB"], only.Items.Select(item => item.Value));
        Assert.All(only.Items, item => Assert.Equal(ColorSelectorCategory.Custom, item.Category));
    }

    /// <summary>中身の無いカスタム タブは表示しないことを検証する。</summary>
    /// <remarks>色の値が空文字のものだけのタブも、選んでも色が変わらないため表示しない。</remarks>
    [Fact]
    internal void 空のカスタムタブは表示しない()
    {
        var tabs = ColorSelectorPresenter.CreateTabs(
            showCustomTabs: true,
            showThemeColorTab: true,
            showNamedColorTab: true,
            showPickerTab: false,
            SampleItems(),
            (ColorSelectorCustomTab[])
            [
                new ColorSelectorCustomTab("空", (ColorSelectorCustomColor[])[]),
                new ColorSelectorCustomTab("値が空", (ColorSelectorCustomColor[])[new ColorSelectorCustomColor("未設定", " ")]),
            ]);

        Assert.DoesNotContain(tabs, tab => string.Equals(tab.Title, "空", StringComparison.Ordinal));
        Assert.DoesNotContain(tabs, tab => string.Equals(tab.Title, "値が空", StringComparison.Ordinal));
        Assert.Equal(2, tabs.Count);
    }

    /// <summary>タブが 1 つだけなら題名を隠せることを検証する。</summary>
    /// <remarks>切り替える相手が無いため、題名の行を出さずに一覧を狭くできる。</remarks>
    [Fact]
    internal void タブが1つなら題名を隠せる()
    {
        var tabs = ColorSelectorPresenter.CreateTabs(
            showCustomTabs: true,
            showThemeColorTab: false,
            showNamedColorTab: false,
            showPickerTab: false,
            SampleItems(),
            (ColorSelectorCustomTab[])
            [
                new ColorSelectorCustomTab("代表", (ColorSelectorCustomColor[])[new ColorSelectorCustomColor("赤", "#FFDC2626")]),
            ]);

        Assert.Single(tabs);
        Assert.True(ColorSelectorLayoutMath.ShouldShowTabStrip(tabs.Count, showTabTitles: true));
        Assert.False(ColorSelectorLayoutMath.ShouldShowTabStrip(tabs.Count, showTabTitles: false));
    }

    /// <summary>タブが 2 つ以上なら題名の設定に関わらずタブを出すことを検証する。</summary>
    /// <remarks>切り替える相手があるときはタブが要る（隠すと片方の一覧へ到達できない）。</remarks>
    [Fact]
    internal void タブが2つ以上なら題名を隠さない()
    {
        var tabs = ColorSelectorPresenter.CreateTabs(
            showCustomTabs: false,
            showThemeColorTab: true,
            showNamedColorTab: true,
            showPickerTab: false,
            SampleItems(),
            customTabs: (ColorSelectorCustomTab[])[]);

        Assert.Equal(2, tabs.Count);
        Assert.True(ColorSelectorLayoutMath.ShouldShowTabStrip(tabs.Count, showTabTitles: false));
    }

    /// <summary>表示できるタブが 1 つも無ければ一覧を開かないことを検証する。</summary>
    /// <remarks>タブが無い一覧は開いても選べる色が無いため、開く処理は <c>CreateTabs</c> の結果で止める。</remarks>
    [Fact]
    internal void タブが1つも無ければ一覧を開かない()
    {
        var tabs = ColorSelectorPresenter.CreateTabs(
            showCustomTabs: false,
            showThemeColorTab: false,
            showNamedColorTab: false,
            showPickerTab: false,
            SampleItems(),
            customTabs: (ColorSelectorCustomTab[])[]);

        Assert.Empty(tabs);
    }

    // ====================================================================
    // 格子（■ だけを指定した列数）
    // ====================================================================

    /// <summary>カスタム タブの列数が指定どおりに保たれることを検証する。</summary>
    /// <remarks>格子を選んだタブだけが列数 1 以上になり、0 のタブは一覧（<see cref="ColorSelectorTabSpec.IsList"/>）のまま。</remarks>
    [Fact]
    internal void カスタムタブは色の四角を指定した列数に並べられる()
    {
        var tabs = ColorSelectorPresenter.CreateTabs(
            showCustomTabs: true,
            showThemeColorTab: true,
            showNamedColorTab: false,
            showPickerTab: false,
            SampleItems(),
            (ColorSelectorCustomTab[])
            [
                new ColorSelectorCustomTab("代表", MakeColors(16), 6),
                new ColorSelectorCustomTab("枠線", (ColorSelectorCustomColor[])[new ColorSelectorCustomColor("赤", "#FFDC2626")]),
            ]);

        Assert.False(tabs[0].IsList);
        Assert.True(tabs[1].IsList);
        Assert.Equal(6, tabs[0].Columns);
        Assert.True(tabs[2].IsList);
        Assert.Equal(0, tabs[2].Columns);
        Assert.Equal(16, tabs[0].Items.Count);
    }

    /// <summary>■ の列数を指定できることを検証する（0 は一覧、1 以上はその列数の格子）。</summary>
    /// <remarks>
    /// 40 色を 8 列に並べると 5 行に収まり、スクロールせずに選べる。<br/>
    /// WinUI 3 のコントロールは XAML ランタイムを必要とするため、格子の幅と行数を決める純粋関数で確かめる
    /// （<see cref="ColorSelectorCustomTab.IsList"/> が一覧かどうかの規則を単一所有する）。
    /// </remarks>
    [Fact]
    internal void カスタムタブの列数を指定できる()
    {
        var gridTab = new ColorSelectorCustomTab("代表色パレット", MakeColors(40), 8);
        var listTab = new ColorSelectorCustomTab("代表", MakeColors(40));

        Assert.False(gridTab.IsList);
        Assert.Equal(8, ColorSelectorLayoutMath.CalculateSwatchGridWidth(gridTab.Columns) / ColorSelectorControl.SwatchCellSize);
        Assert.Equal(5, ColorSelectorLayoutMath.CalculateSwatchRows(gridTab.Colors.Count, gridTab.Columns));

        Assert.True(listTab.IsList);
        Assert.Equal(40, listTab.Colors.Count);
    }

    /// <summary>行ごとの指定（ジャグ配列）でカスタム タブを作れることを検証する。</summary>
    [Fact]
    internal void カスタムタブを行ごとに指定できる()
    {
        var tab = new ColorSelectorCustomTab(
            "枠線",
            new ColorSelectorCustomColor[][]
            {
                [new ColorSelectorCustomColor("赤", "#FFFF0000"), new ColorSelectorCustomColor("緑", "#FF00FF00")],
                [new ColorSelectorCustomColor("青", "#FF0000FF")],
            });

        Assert.False(tab.IsList);
        Assert.Equal(2, tab.Rows.Count);
        Assert.Equal(3, tab.Colors.Count);

        var tabs = ColorSelectorPresenter.CreateTabs(
            showCustomTabs: true,
            showThemeColorTab: false,
            showNamedColorTab: false,
            showPickerTab: false,
            SampleItems(),
            (ColorSelectorCustomTab[])[tab]);

        var spec = Assert.Single(tabs);
        Assert.True(spec.HasRows);
        Assert.Equal(2, spec.Columns);
        Assert.Equal(2, spec.GridColumns);
        Assert.Equal(2, spec.GridRows.Count);
        Assert.Equal(2, spec.GridRows[0].Count);
        Assert.Single(spec.GridRows[1]);
        Assert.Equal(3, spec.Items.Count);
    }

    /// <summary>代表色の格子は色相の系統ごとの行で並べることを検証する。</summary>
    [Fact]
    internal void 代表色の格子は系統ごとの行で並べる()
    {
        var tabs = ColorSelectorPresenter.CreateTabs(
            showCustomTabs: false,
            showThemeColorTab: false,
            showNamedColorTab: false,
            showPickerTab: false,
            SampleItems(),
            (ColorSelectorCustomTab[])[],
            showRepresentativeTab: true,
            representativeViewMode: ColorSelectorViewMode.SwatchGrid,
            namedViewMode: ColorSelectorViewMode.List);

        var representative = Assert.Single(tabs, tab => tab.Key == "representative");

        Assert.True(representative.HasRows);
        Assert.Equal(14, representative.GridRows.Count);
        Assert.Equal(8, representative.GridColumns);
        Assert.Equal(112, representative.Items.Count);
        Assert.Equal(8, representative.GridRows[0].Count);
        Assert.Equal(8, representative.GridRows[2].Count);
        Assert.Equal(8, representative.GridRows[3].Count);
        Assert.Equal(8, representative.GridRows[4].Count);
        Assert.Equal(8, representative.GridRows[1].Count);
    }

    /// <summary>格子が指定した列数で折り返し、16 色なら 6 列で 3 行に収まることを検証する。</summary>
    /// <remarks>
    /// スクロールせずに選べることを、必要な行数として確かめる。<br/>
    /// 列数 0 以下は格子にしない（1 列へ丸める）ため、1 件 1 行になる。
    /// </remarks>
    /// <param name="itemCount">並べる色の数。</param>
    /// <param name="columns">■ を並べる列数。</param>
    /// <param name="expected">必要な行数。</param>
    [Theory]
    [InlineData(0, 6, 0)]
    [InlineData(1, 6, 1)]
    [InlineData(6, 6, 1)]
    [InlineData(7, 6, 2)]
    [InlineData(16, 6, 3)]
    [InlineData(40, 8, 5)]
    [InlineData(6, 0, 6)]
    internal void 格子は指定した列数で折り返す(int itemCount, int columns, int expected)
        => Assert.Equal(expected, ColorSelectorLayoutMath.CalculateSwatchRows(itemCount, columns));

    // ====================================================================
    // 入力欄の外観（現在色の四角と文字の位置）
    // ====================================================================

    /// <summary>入力欄の左に現在色の四角を出し、文字をその右から始めることを検証する。</summary>
    /// <remarks>
    /// 標準のコンボボックスは文字しか出せないため、四角を重ねて「■ + 色名」に見せる。<br/>
    /// 文字が四角に重ならないよう、内側の入力欄の左の余白を空ける（AvaloniaUI 版と同じ 24 DIP）。
    /// </remarks>
    [Fact]
    internal void 入力欄の左に現在色の四角を出し文字を右へ寄せる()
    {
        Assert.True(
            ColorSelectorControl.TryResolveCurrentColorSwatch("#FFDC2626", out _),
            "有効な色なのに四角を出さない");

        // 左の余白 7 + 四角 12 + 間隔 5 = 24 で、文字は四角の右端（19）より後ろから始まる
        Assert.Equal(24.0, ColorSelectorControl.TextLeftIndent);
    }

    /// <summary>押下の位置が展開ボタンの範囲かどうかを検証する。</summary>
    /// <remarks>
    /// 標準のテンプレートの展開操作領域（幅 30 DIP・右の余白 4 DIP）を基準にする。
    /// 本文の押下は入力のための領域であり、展開の操作として扱わない。
    /// </remarks>
    [Fact]
    internal void 展開ボタンの範囲だけを開閉の操作として扱う()
    {
        const double width = 400;
        var toggleWidth = ColorSelectorLayoutMath.ResolveToggleWidth(30, 4, 34);

        Assert.Equal(34.0, toggleWidth);
        Assert.Equal(34.0, ColorSelectorLayoutMath.ResolveToggleWidth(0, 0, 34));

        Assert.False(ColorSelectorLayoutMath.IsInToggleArea(0, width, toggleWidth));
        Assert.False(ColorSelectorLayoutMath.IsInToggleArea(300, width, toggleWidth));
        Assert.True(ColorSelectorLayoutMath.IsInToggleArea(width - toggleWidth, width, toggleWidth));
        Assert.True(ColorSelectorLayoutMath.IsInToggleArea(width - 1, width, toggleWidth));
    }

    /// <summary>現在色の四角が選んだ色で塗られ、無効な入力の間は隠れることを検証する。</summary>
    /// <remarks>無効な入力の間も前の色を出すと、その色が選ばれていると誤解される。</remarks>
    [Fact]
    internal void 現在色の四角は選んだ色で塗る()
    {
        Assert.True(ColorSelectorControl.TryResolveCurrentColorSwatch("#FFDC2626", out var swatchColor));
        Assert.Equal(0xFF, swatchColor.A);
        Assert.Equal(0xDC, swatchColor.R);
        Assert.Equal(0x26, swatchColor.G);
        Assert.Equal(0x26, swatchColor.B);

        Assert.False(ColorSelectorControl.TryResolveCurrentColorSwatch("not-a-color", out _));
    }

    /// <summary>一覧で同じ色を選び直しても <see cref="ColorSelectorControl.ColorApplied"/> が発生することを検証する。</summary>
    /// <remarks>
    /// 文字単位で色が混ざった範囲を一律にそろえる用途では、値の変更（同じ値では通知されない）だけでは足りない。<br/>
    /// XAML ランタイムを持たないテストではコントロールを生成できないため、確定の扱いを決める純粋関数
    /// （<see cref="ColorSelectorPresenter.PlanItemSelection"/> / <see cref="ColorSelectorPresenter.PlanPickerSelection"/>）
    /// が「値が変わらなくても通知する」ことを確かめる。 実際の発火はサンプル アプリで確認する。
    /// </remarks>
    [Fact]
    internal void 同じ色を選び直しても適用の通知が来る()
    {
        var item = new ColorSelectorItem("赤", "#FFDC2626", ColorSelectorCategory.Custom);

        var fromList = ColorSelectorPresenter.PlanItemSelection(item);
        Assert.True(fromList.RaiseApplied, "一覧で同じ色を選び直すと通知が欠ける");
        Assert.Equal("#FFDC2626", fromList.Value);
        Assert.Null(fromList.ThemeKey);

        var fromPicker = ColorSelectorPresenter.PlanPickerSelection("#FFDC2626");
        Assert.True(fromPicker.RaiseApplied, "カラーピッカーで同じ色を確定すると通知が欠ける");
        Assert.Equal("#FFDC2626", fromPicker.Value);
        Assert.Null(fromPicker.ThemeKey);
    }

    // ====================================================================
    // 入力欄の表示（カスタム タブの色名）
    // ====================================================================

    /// <summary>カスタム タブの色名が入力欄の表示に使われることを検証する。</summary>
    /// <remarks>色コードだけを見比べなくても、意図した色かどうかが分かる。</remarks>
    [Fact]
    internal void カスタムの色名は入力欄に出る()
        => Assert.Equal(
            "枠線の赤",
            ColorSelectorPresenter.FormatDisplayText("#FFDC2626", ColorTextFormat.NameWithAlpha, CustomTabs()));

    /// <summary>不透明度があるときは色名へ <c>+{n}%</c> を足すことを検証する。</summary>
    /// <remarks>
    /// 不透明度は入力の <c>+{n}%</c> から取る（Avalonia 版と同じ規則）。
    /// 色名だけでは不透明度が伝わらない。
    /// </remarks>
    [Fact]
    internal void カスタムの色名には不透明度を足す()
        => Assert.Equal(
            "枠線の赤+50%",
            ColorSelectorPresenter.FormatDisplayText("#80DC2626+50%", ColorTextFormat.NameWithAlpha, CustomTabs()));

    /// <summary>アルファだけを持つ保存値でも色名へ不透明度を足すことを検証する。</summary>
    /// <remarks>
    /// 入力欄の値は <c>#AARRGGBB</c>（<c>+{n}%</c> を含まない）であるため、書かれた不透明度だけを見ると
    /// 不透明度が表示されない（100% 以外でも色名だけになる）。 不透明度はアルファからも求める。
    /// </remarks>
    [Fact]
    internal void カスタムの色名にはアルファの不透明度を足す()
        => Assert.Equal(
            "枠線の赤+50%",
            ColorSelectorPresenter.FormatDisplayText("#80DC2626", ColorTextFormat.NameWithAlpha, CustomTabs()));

    /// <summary>不透明度が 100% のときは <c>+{n}%</c> を足さないことを検証する。</summary>
    [Fact]
    internal void カスタムの色名は不透明度100パーセントなら足さない()
        => Assert.Equal(
            "枠線の赤",
            ColorSelectorPresenter.FormatDisplayText("#FFDC2626", ColorTextFormat.NameWithAlpha, CustomTabs()));

    /// <summary>カラーコードの表記では色名を使わないことを検証する。</summary>
    /// <remarks>表記の設定（<see cref="ColorTextFormat"/>）が優先される。</remarks>
    [Fact]
    internal void カラーコードの表記では色名を使わない()
        => Assert.Equal(
            "#FFDC2626",
            ColorSelectorPresenter.FormatDisplayText("#FFDC2626", ColorTextFormat.HexCode, CustomTabs()));

    /// <summary>標準の代表色は日本語名で入力欄へ表示されることを検証する。</summary>
    [Fact]
    internal void 標準の代表色は日本語名で表示する()
    {
        Assert.Equal(
            "赤",
            ColorSelectorPresenter.FormatDisplayText("#FFDC2626", ColorTextFormat.NameWithAlpha, []));
        Assert.Equal(
            "赤+50%",
            ColorSelectorPresenter.FormatDisplayText("#80DC2626", ColorTextFormat.NameWithAlpha, []));
    }

    /// <summary>色名は文字列ではなく色として比べることを検証する。</summary>
    /// <remarks>登録が色名（<c>Red</c>）でも、保存値（<c>#FFFF0000</c>）と同じ色なら一致させる。</remarks>
    [Fact]
    internal void カスタムの色名は色として一致させる()
    {
        ColorSelectorCustomTab[] tabs =
        [
            new ColorSelectorCustomTab("代表", (ColorSelectorCustomColor[])[new ColorSelectorCustomColor("赤", "Red")]),
        ];

        Assert.Equal("赤", ColorSelectorPresenter.ResolveCustomName("#FFFF0000", tabs));
        Assert.Null(ColorSelectorPresenter.ResolveCustomName("#FF0000FF", tabs));
    }

    // ====================================================================
    // 一覧の幅
    // ====================================================================

    /// <summary>一覧の幅にコントロールの幅を含めないことを検証する。</summary>
    /// <remarks>
    /// コントロールが広くても一覧はタイル表示の列数分と中身の実寸だけで決める。
    /// 一覧の幅の下限は格子 8 列分（8 × 32 DIP = 256 DIP）。
    /// </remarks>
    [Fact]
    internal void 一覧の幅はコントロールの幅を使わない()
        => Assert.Equal(
            ColorSelectorLayoutMath.CalculateSwatchGridWidth(8),
            ColorSelectorLayoutMath.ResolvePopupWidth(
                frameWidth: 320,
                showTabStrip: false,
                tabs: [],
                contentWidth: 0));

    /// <summary>枠より内容が広いときも、決めるのは一覧の幅だけであることを検証する。</summary>
    /// <remarks>
    /// 一覧を開くたびに枠が広がると、開閉のたびに周りのレイアウトが動く。 一覧だけを内容に合わせて広げる
    /// （コントロールの最小幅は変えない）。
    /// </remarks>
    [Fact]
    internal void 内容が広いときも枠の幅は変わらない()
    {
        const double frameWidth = 120;

        var width = ColorSelectorLayoutMath.ResolvePopupWidth(
            frameWidth, showTabStrip: false, tabs: [], contentWidth: 500 + 28); // 一覧の余白 28 を足す

        Assert.Equal(528, width);
        Assert.Equal(
            ColorSelectorLayoutMath.CalculateSwatchGridWidth(8),
            ColorSelectorLayoutMath.ResolvePopupWidth(
                frameWidth, showTabStrip: false, tabs: [], contentWidth: 0));
    }

    /// <summary>一覧の幅がタブの行の幅にそろうことを検証する。</summary>
    /// <remarks>
    /// タブの行だけが広いと、一覧（とスクロール バー）がポップアップの途中で切れる。<br/>
    /// 一覧はポップアップの幅いっぱいに置く。
    /// </remarks>
    [Fact]
    internal void 一覧の幅はタブの行の幅に合わせる()
    {
        var tabs = (ColorSelectorTabSpec[])
        [
            new ColorSelectorTabSpec("代表", "custom", 8, Array.Empty<ColorSelectorItem>()),
            new ColorSelectorTabSpec("色名", "named", 0, Array.Empty<ColorSelectorItem>()),
            new ColorSelectorTabSpec("Picker", "picker", 0, Array.Empty<ColorSelectorItem>(), true),
        ];

        var width = ColorSelectorLayoutMath.ResolvePopupWidth(
            frameWidth: 120,
            showTabStrip: true,
            tabs: tabs,
            contentWidth: 0);

        Assert.True(width > 120);
    }

    /// <summary>タブの列幅が標準タブの題名の最大幅を下回らないことを検証する。</summary>
    /// <remarks>
    /// 「代表」「色名」「テーマ」「Picker」の最大幅を最低幅にし、
    /// それを超えるカスタム題名は実寸へ広げる。 余りは表示中のタブへ均等に配る。
    /// 幅が足りないときは按分して詰める。
    /// </remarks>
    [Fact]
    internal void タブの列幅は標準タブの最大幅を最低幅にする()
    {
        var tabs = (ColorSelectorTabSpec[])
        [
            new ColorSelectorTabSpec("代表", "representative", 8, Array.Empty<ColorSelectorItem>()),
            new ColorSelectorTabSpec("色名", "named", 0, Array.Empty<ColorSelectorItem>()),
            new ColorSelectorTabSpec("Picker", "picker", 0, Array.Empty<ColorSelectorItem>(), true),
        ];

        const double width = 900;
        var widths = ColorSelectorLayoutMath.ResolveTabColumnWidths(tabs, width);

        Assert.Equal(3, widths.Count);
        Assert.All(widths, tabWidth => Assert.True(tabWidth >= 60));
        Assert.True(widths.Sum() <= width);

        var longTitle = (ColorSelectorTabSpec[])
        [
            new ColorSelectorTabSpec("とても長いカスタムタブの題名", "custom", 8, Array.Empty<ColorSelectorItem>()),
        ];
        // 幅 0 は余りも上限も無い状態（題名の実寸どうしを比べる）
        var longWidth = Assert.Single(ColorSelectorLayoutMath.ResolveTabColumnWidths(longTitle, 0));
        var standard = Assert.Single(ColorSelectorLayoutMath.ResolveTabColumnWidths(tabs[..1], 0));
        Assert.True(longWidth > standard, "長いカスタム題名が最低幅のままになっている");

        // 幅が足りないときは按分して詰める（はみ出すとタブが一覧の外へ描かれる）
        var squeezed = Assert.Single(ColorSelectorLayoutMath.ResolveTabColumnWidths(longTitle, 100));
        Assert.True(squeezed <= 100 + 1e-6, $"幅 {squeezed} が上限 100 を超えている");
    }

    /// <summary>タブの列を一覧の幅へ収めることを検証する。</summary>
    [Fact]
    internal void タブは題名幅を失わず一覧へ収まる()
    {
        var tabs = (ColorSelectorTabSpec[])
        [
            new ColorSelectorTabSpec("代表", "custom", 8, Array.Empty<ColorSelectorItem>()),
            new ColorSelectorTabSpec("色名", "named", 0, Array.Empty<ColorSelectorItem>()),
            new ColorSelectorTabSpec("Picker", "picker", 0, Array.Empty<ColorSelectorItem>(), true),
        ];
        foreach (var count in (int[])[2, 3, 4, 5, 6])
        {
            var repeated = Enumerable.Repeat(tabs, count).SelectMany(static list => list).Take(count).ToArray();
            var width320 = ColorSelectorLayoutMath.ResolvePopupWidth(
                frameWidth: 320,
                showTabStrip: true,
                tabs: repeated,
                contentWidth: 0);
            var width120 = ColorSelectorLayoutMath.ResolvePopupWidth(
                frameWidth: 120,
                showTabStrip: true,
                tabs: repeated,
                contentWidth: 0);

            Assert.Equal(width320, width120);
        }
    }

    /// <summary>題名の幅が広くても省略しないことを検証する。</summary>
    /// <remarks>固定上限で止めると題名の一部が省略されるため、題名行は実寸へ広げる。</remarks>
    [Fact]
    internal void 一覧の幅はポップアップの上限で止まらない()
    {
        var tabs = (ColorSelectorTabSpec[])
        [
            new ColorSelectorTabSpec("とても長いタブの題名 1", "custom1", 8, Array.Empty<ColorSelectorItem>()),
            new ColorSelectorTabSpec("とても長いタブの題名 2", "custom2", 8, Array.Empty<ColorSelectorItem>()),
            new ColorSelectorTabSpec("とても長いタブの題名 3", "custom3", 8, Array.Empty<ColorSelectorItem>()),
            new ColorSelectorTabSpec("とても長いタブの題名 4", "custom4", 8, Array.Empty<ColorSelectorItem>()),
            new ColorSelectorTabSpec("とても長いタブの題名 5", "custom5", 8, Array.Empty<ColorSelectorItem>()),
        ];
        var width = ColorSelectorLayoutMath.ResolvePopupWidth(
            frameWidth: 320,
            showTabStrip: true,
            tabs: (ColorSelectorTabSpec[])[.. Enumerable.Repeat(tabs[0], 5).Concat(tabs).Take(5)],
            contentWidth: 0);
        Assert.True(width > 440);

        // 中身（長い色名）は実寸へ広げる
        Assert.Equal(900, ColorSelectorLayoutMath.ResolvePopupWidth(
            frameWidth: 320, showTabStrip: false, tabs: [], contentWidth: 900));
    }

    /// <summary>色名一覧はスクロール位置から表示範囲だけを生成することを検証する。</summary>
    [Fact]
    internal void 色名一覧は表示範囲だけを生成する()
    {
        var range = ColorSelectorLayoutMath.ResolveVisibleRowRange(
            itemCount: 149,
            verticalOffset: 500,
            rowHeight: 50,
            visibleHeight: 360);

        Assert.Equal(8, range.First);
        Assert.Equal(20, range.Last);
        Assert.True(range.Last - range.First + 1 < 149);
    }



    /// <summary>ログの書式が共通であることを検証する。</summary>
    [Fact]
    internal void ログの書式は共通である()
    {
        var logger = new RecordingLogger();
        ColorSelectorLogMessage.Prefix = ColorSelectorLogMessage.DefaultPrefix;

        logger.LogSettingChanged("SelectedColor", "#FFFFFFFF", "#80FF0000");

        Assert.Contains(logger.Messages, message => message.StartsWith("[ColorSelector]", StringComparison.Ordinal));
    }

    /// <summary>タブの決定を検証するための項目を作る（テーマの色 1 件 + 色名 2 件）。</summary>
    /// <returns>一覧に並べる項目。</returns>
    private static IReadOnlyList<ColorSelectorItem> SampleItems() =>
        (ColorSelectorItem[])
        [
            new ColorSelectorItem("テーマ: 背景", "#FFFFFFFF", ColorSelectorCategory.Theme, "背景"),
            new ColorSelectorItem("Red", "Red", ColorSelectorCategory.Named),
            new ColorSelectorItem("Blue", "Blue", ColorSelectorCategory.Named),
        ];

    /// <summary>色名の表示を検証するためのカスタム タブを作る。</summary>
    /// <returns>「枠線の赤」だけを持つタブ。</returns>
    private static IReadOnlyList<ColorSelectorCustomTab> CustomTabs() =>
        (ColorSelectorCustomTab[])
        [
            new ColorSelectorCustomTab("枠線", (ColorSelectorCustomColor[])[new ColorSelectorCustomColor("枠線の赤", "#FFDC2626")]),
        ];

    /// <summary>格子の列数と行数を検証するための色を作る。</summary>
    /// <param name="count">作る色の数。</param>
    /// <returns>指定した数の色（16 進の下 2 桁を 00 から順に変えた色）。</returns>
    private static ColorSelectorCustomColor[] MakeColors(int count)
    {
        var colors = new ColorSelectorCustomColor[count];
        for (var i = 0; i < colors.Length; i++)
        {
            colors[i] = new ColorSelectorCustomColor(
                "色" + i.ToString(System.Globalization.CultureInfo.InvariantCulture),
                "#FF0000" + i.ToString("X2", System.Globalization.CultureInfo.InvariantCulture));
        }

        return colors;
    }
}
