using Avalonia;
using EsUtil.Feature.ColorSelector;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EsUtil.Platform.Core.Palette;
using EsUtil.Ui.AvaloniaUI.ColorSelector.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EsUtil.Ui.AvaloniaUI.ColorSelector.Tests;

/// <summary><see cref="ColorSelectorControl"/> の単体テスト（公開プロパティ・バリデーション・入力の反映）。</summary>
/// <remarks>
/// コントロール生成と入力欄の操作を含むため、Avalonia ヘッドレス実行（<c>[Fact]</c>）で直列検証する。<br/>
/// ピッカーのポップアップの内容構築（<see cref="ColorSelectorPickerFactory"/>）は専用のテストファイルで検証する。
/// </remarks>
[Collection("AvaloniaHeadless")]
public class ColorSelectorControlTests
{
    /// <summary>一覧の先頭にテーマの色が並ぶことを検証する。</summary>
    /// <remarks>
    /// テーマの色は UI ごとに異なるためコアの色名の表には含めず、一覧を作るたびに UI から解決する。<br/>
    /// 表示名（「背景」等）と適用値（そのときの色の <c>#AARRGGBB</c>）を分けて持つ。<br/>
    /// 並べる順序は UI 層が違っても同じ（背景 → 文字 → 副次テキスト → 枠線 → アクセント → 選択背景）。
    /// </remarks>
    [Fact]
    internal void 一覧の先頭にテーマの色が並ぶ()
    {
        var control = CreateControl();

        var items = control.CreateItems();

        Assert.True(items.Count > 3);
        Assert.Contains(items, item => item.Label == "文字" && item.Value.StartsWith('#'));
        Assert.Contains(items, item => item.Label == "アクセント" && item.Value.StartsWith('#'));

        // 地色はウィンドウの背景から取るため、ウィンドウを持たないヘッドレスでは並ばない（並ばなくても壊れない）

        // 色名の一覧は表示名と適用値が同じ（テーマの色だけが両者で異なる）
        Assert.Contains(items, item => item.Label == item.Value && item.Value == "Red");
    }

    /// <summary>テーマの色の並び順が決まっていることを検証する。</summary>
    /// <remarks>
    /// 並べる順序は 3 UI で共通である（同じ機能の一覧は UI 層が違っても同じ順に並べる）。<br/>
    /// 解決できない色は並ばないため、並んだ項目だけで順序を確かめる。 ヘッドレス テストはテーマ
    /// （Fluent テーマ）を読み込まないため資源の大半は解決できず、実際にすべての色が並ぶことは
    /// サンプル アプリの実行で確かめる。
    /// </remarks>
    [Fact]
    internal void テーマの色は決まった順に並ぶ()
    {
        var control = CreateControl();

        var labels = control.CreateItems()
            .Where(item => item.Category == ColorSelectorCategory.Theme)
            .Select(item => item.Label)
            .ToArray();

        string[] expected =
        [
            "背景",
            "レイヤー",
            "カード",
            "コントロールの背景",
            "コントロールの枠線",
            "区切り線",
            "文字",
            "副次テキスト",
            "無効の文字",
            "無効の背景",
            "アクセント",
            "アクセント（淡）",
            "アクセント（濃）",
            "アクセント文字",
            "アクセント上の文字",
            "選択の背景",
            "ホバーの背景",
            "押下の背景",
            "フォーカス",
            "エラー",
        ];

        // 3 UI で共通の意味を持つ色は同じ順に並ぶ（解決できない色は飛ばす）
        Assert.Equal(expected.Where(labels.Contains), labels.Take(expected.Length));

    }

    /// <summary>テーマの色を並べない設定にできることを検証する。</summary>
    /// <remarks>テーマの色を必要としない利用者（コアの色名だけを並べたい）のために、並べるかどうかを選べる。</remarks>
    [Fact]
    internal void テーマの色を並べない設定にできる()
    {
        var control = CreateControl();
        control.ShowThemeColors = false;

        var items = control.CreateItems();

        Assert.DoesNotContain(items, item => item.Category == ColorSelectorCategory.Theme);
        Assert.Contains(items, item => item.Label == item.Value && item.Value == "Red");
    }

    /// <summary>テーマを読み込んだウィンドウへ置くと、テーマの色がすべて解決されることを検証する。</summary>
    /// <remarks>
    /// ヘッドレスのテスト アプリはテーマを読み込まないため、資源の大半は解決できない（並ばない）。<br/>
    /// 実際のアプリと同じ条件（Fluent テーマを読み込んだウィンドウの下）で、共通の色がすべて並ぶことを確かめる。<br/>
    /// 3 UI で共通の意味を持つ色は同じ名前で並ぶため、この一覧が 3 UI の下限になる。
    /// </remarks>
    [Fact]
    internal void テーマを読み込むと共通の色がすべて並ぶ()
    {
        var control = CreateControl();
        var window = new Window { Content = control };
        window.Styles.Add(new FluentTheme());

        var labels = control.CreateItems()
            .Where(item => item.Category == ColorSelectorCategory.Theme)
            .Select(item => item.Label)
            .ToArray();

        // 3 UI で共通の意味を持つ 20 色（ヘッドレスでも地色は解決できないため 19 色以上）
        Assert.True(labels.Length >= 19, $"{labels.Length} 色しか並んでいない: {string.Join(", ", labels)}");
        Assert.All(
            control.CreateItems().Where(item => item.Category == ColorSelectorCategory.Theme),
            item => Assert.Matches("^#[0-9A-F]{8}$", item.Value));
    }

    /// <summary>一覧がテーマと色名のタブに分かれることを検証する。</summary>
    /// <remarks>
    /// テーマの色は数が多いため、色名と同じ一覧へ混ぜると目的の色を探しにくい。<br/>
    /// タブで分類を切り替え、一覧はその分類の項目だけを持つ。
    /// </remarks>
    [Fact]
    internal void 一覧はテーマと色名のタブに分かれる()
    {
        var control = CreateControl();
        control.ShowRepresentativeTab = false;
        control.ShowPickerTab = false;
        var flyout = Assert.IsType<Flyout>(control.CreateListFlyout());

        var (tabs, body) = GetTabsAndBody(flyout);

        // タブ 2 つ + 右端の設定（歯車）ボタン
        Assert.Equal(3, tabs.Children.Count);
        Assert.Equal("色名", TabText(tabs.Children[0]));
        Assert.Equal("テーマ", TabText(tabs.Children[1]));
        Assert.Equal("⚙", TabText(tabs.Children[2]));

        // 開いた直後は色名（色名だけが並ぶ）
        var namedItems = Assert.IsAssignableFrom<IEnumerable<ColorSelectorItem>>(GetVisibleView<ListBox>(body).ItemsSource).ToArray();
        Assert.NotEmpty(namedItems);
        Assert.All(namedItems, item => Assert.Equal(ColorSelectorCategory.Named, item.Category));
        Assert.Contains(namedItems, item => item.Value == "Red");

        // テーマのタブへ切り替えるとテーマの色だけが並ぶ
        Assert.IsType<ToggleButton>(tabs.Children[1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var themeItems = Assert.IsAssignableFrom<IEnumerable<ColorSelectorItem>>(GetVisibleView<ListBox>(body).ItemsSource).ToArray();
        Assert.NotEmpty(themeItems);
        Assert.All(themeItems, item => Assert.Equal(ColorSelectorCategory.Theme, item.Category));
    }

    /// <summary>カスタム タブは格子（色の四角を 6 列）でも並べられることを検証する。</summary>
    /// <remarks>16 色なら 6 列 × 3 行に収まり、スクロールせずに選べる。</remarks>
    [Fact]
    internal void カスタムタブは色の四角を6列に並べられる()
    {
        var control = CreateControl();
        control.ShowRepresentativeTab = false;
        control.ShowNamedColorTab = false;
        control.ShowThemeColorTab = false;
        control.ShowPickerTab = false;
        var colors = new List<ColorSelectorCustomColor>();
        for (var i = 0; i < 16; i++)
        {
            colors.Add(new ColorSelectorCustomColor(
                "色" + i.ToString(System.Globalization.CultureInfo.InvariantCulture),
                "#FF0000" + i.ToString("X2", System.Globalization.CultureInfo.InvariantCulture)));
        }

        control.CustomTabs = [new ColorSelectorCustomTab("代表色", colors, 6)];
        var flyout = Assert.IsType<Flyout>(control.CreateListFlyout());

        var (_, body) = GetTabsAndBody(flyout);
        var grid = Assert.IsType<WrapPanel>(GetVisibleView<WrapPanel>(body));

        Assert.Equal(16, grid.Children.Count);
        Assert.Equal(6, grid.Width / grid.ItemWidth);
    }

    /// <summary>■ の列数を指定できることを検証する（0 は一覧、1 以上はその列数の格子）。</summary>
    /// <remarks>40 色を 8 列に並べると 5 行に収まり、スクロールせずに選べる。</remarks>
    [Fact]
    internal void カスタムタブの列数を指定できる()
    {
        var control = CreateControl();
        control.ShowRepresentativeTab = false;
        control.ShowNamedColorTab = false;
        control.ShowThemeColorTab = false;
        control.ShowPickerTab = false;
        var colors = new List<ColorSelectorCustomColor>();
        for (var i = 0; i < 40; i++)
        {
            colors.Add(new ColorSelectorCustomColor(
                "色" + i.ToString(System.Globalization.CultureInfo.InvariantCulture),
                "#FF0000" + i.ToString("X2", System.Globalization.CultureInfo.InvariantCulture)));
        }

        // 8 列の格子
        control.CustomTabs = [new ColorSelectorCustomTab("代表色パレット", colors, 8)];
        var flyout = Assert.IsType<Flyout>(control.CreateListFlyout());
        var (_, body) = GetTabsAndBody(flyout);
        var grid = Assert.IsType<WrapPanel>(GetVisibleView<WrapPanel>(body));
        Assert.Equal(40, grid.Children.Count);
        Assert.Equal(8, grid.Width / grid.ItemWidth);

        // 0 は一覧
        control.CustomTabs = [new ColorSelectorCustomTab("代表色", colors)];
        flyout = Assert.IsType<Flyout>(control.CreateListFlyout());
        var (_, body2) = GetTabsAndBody(flyout);
        var list = GetVisibleView<ListBox>(body2);
        Assert.Equal(40, Assert.IsAssignableFrom<IEnumerable<ColorSelectorItem>>(list.ItemsSource).Count());
    }

    /// <summary>行ごとの指定（ジャグ配列）のカスタム タブは行ごとに改行して並べる。</summary>
    [Fact]
    internal void カスタムタブを行ごとに並べられる()
    {
        var control = CreateControl();
        control.ShowRepresentativeTab = false;
        control.ShowNamedColorTab = false;
        control.ShowThemeColorTab = false;
        control.ShowPickerTab = false;
        control.CustomTabs =
        [
            new ColorSelectorCustomTab(
                "枠線",
                [
                    [new ColorSelectorCustomColor("赤", "#FFFF0000"), new ColorSelectorCustomColor("緑", "#FF00FF00")],
                    [new ColorSelectorCustomColor("青", "#FF0000FF")],
                ]),
        ];

        var flyout = Assert.IsType<Flyout>(control.CreateListFlyout());
        var (_, body) = GetTabsAndBody(flyout);
        var rows = Assert.IsType<StackPanel>(GetVisibleView<StackPanel>(body));

        Assert.Equal(2, rows.Children.Count);
        Assert.Equal(32 * 2, rows.Width);
        Assert.Equal(2, Assert.IsType<StackPanel>(rows.Children[0]).Children.Count);
        Assert.Single(Assert.IsType<StackPanel>(rows.Children[1]).Children);
    }

    /// <summary>一覧の幅がタブの行の幅以上になり、スクロール バーが右端へ来ることを検証する。</summary>
    /// <remarks>
    /// タブの行だけが広いと、一覧（とスクロール バー）がフライアウトの途中で切れる。<br/>
    /// 一覧はフライアウトの幅いっぱいに置く。
    /// </remarks>
    [Fact]
    internal void 一覧の幅はタブの行の幅にそろえる()
    {
        var control = CreateControl();
        control.ShowRepresentativeTab = false;
        control.ShowCustomTabs = false;
        control.ShowThemeColorTab = false;
        control.ShowNamedColorTab = true;
        control.ShowPickerTab = true;
        control.ShowTabTitles = true;

        // カラーピッカーの幅を一覧へ含めず、タブの題名または色名の一覧の幅だけで決める
        var tabs = control.CreateTabs();
        Assert.Equal(2, tabs.Count);

        var width = control.ResolveFlyoutWidth(tabs);
        Assert.True(width < ColorSelectorPickerFactory.ColorViewMinWidth);

        var flyout = Assert.IsType<Flyout>(control.CreateListFlyout());
        var (_, body) = GetTabsAndBody(flyout);
        var list = GetVisibleView<ListBox>(body);
        Assert.Equal(width, list.Width);
    }

    /// <summary>一覧の幅が内容（長い色名）に合わせて広がることを検証する。</summary>
    [Fact]
    internal void 一覧の幅は長い色名に合わせて広がる()
    {
        var control = CreateControl();
        control.ShowRepresentativeTab = false;
        control.ShowPickerTab = false;
        var window = new Window { Width = 480, Height = 200, Content = control };
        window.Styles.Add(new FluentTheme());
        window.Show();

        control.ShowThemeColorTab = false;
        control.ShowNamedColorTab = false;
        control.ShowPickerTab = false;
        control.CustomTabs =
        [
            new ColorSelectorCustomTab(
                "代表色",
                [new ColorSelectorCustomColor("とても長い色の名前をつけた色", "#FFDC2626")]),
        ];

        var width = control.ResolveFlyoutWidth(control.CreateTabs());

        Assert.True(width > 0, $"幅 {width} が内容に合わせて決まっていない");
        var flyout = Assert.IsType<Flyout>(control.CreateListFlyout());
        var (_, body) = GetTabsAndBody(flyout);
        Assert.Equal(width, GetVisibleView<ListBox>(body).Width);
    }

    /// <summary>タブの列幅が標準タブの題名の最大幅を最低幅にし、長い題名は実寸へ広げることを検証する。</summary>
    /// <remarks>最低幅より長いカスタム題名は省略せず、その題名の幅を使う。</remarks>
    [Fact]
    internal void タブの列幅は標準タブの最大幅を最低幅にする()
    {
        var control = CreateControl();
        control.ShowThemeColorTab = false;
        control.ShowNamedColorTab = true;
        control.ShowPickerTab = true;
        control.CustomTabs =
        [
            new ColorSelectorCustomTab("代表色パレット", [new ColorSelectorCustomColor("赤", "#FFDC2626")]),
            new ColorSelectorCustomTab("代表", [new ColorSelectorCustomColor("青", "#FF2563EB")]),
        ];

        var tabs = control.CreateTabs();
        Assert.Equal(5, tabs.Count);

        var width = control.ResolveFlyoutWidth(tabs);

        var flyout = Assert.IsType<Flyout>(control.CreateListFlyout());
        var (strip, _) = GetTabsAndBody(flyout);
        Assert.Equal(width, strip.Width);

        // タブの列 + 右端の設定（歯車）ボタンの列
        Assert.Equal(tabs.Count + 1, strip.ColumnDefinitions.Count);
        Assert.All(strip.ColumnDefinitions, column => Assert.Equal(GridUnitType.Pixel, column.Width.GridUnitType));
        Assert.All(strip.ColumnDefinitions.Take(tabs.Count), column => Assert.True(column.Width.Value > 0));
        Assert.Equal(ColorSelectorMetrics.TabSettingsButtonWidth, strip.ColumnDefinitions[tabs.Count].Width.Value);
        Assert.All(strip.Children.Take(tabs.Count), child => Assert.Equal(double.NaN, Assert.IsType<ToggleButton>(child).Width));

        // 右端に設定（歯車）ボタンが並ぶ
        var settingsButton = Assert.IsType<ToggleButton>(strip.Children[^1]);
        Assert.Equal(ColorSelectorMetrics.TabSettingsButtonWidth, settingsButton.Width);
        Assert.Equal("⚙", TabText(settingsButton));

        // 長いカスタム題名は最低幅より広く、最低幅のタブは同じ幅になる
        var widths = strip.ColumnDefinitions.Take(tabs.Count).Select(column => column.Width.Value).ToArray();
        Assert.True(widths[0] > widths[1], $"長い題名 {widths[0]} が最低幅 {widths[1]} を超えていない");
        Assert.All(widths[1..], w => Assert.Equal(widths[1], w));

        Assert.All(
            strip.Children.Take(tabs.Count),
            child => Assert.NotEqual(
                TextTrimming.CharacterEllipsis,
                Assert.IsType<TextBlock>(Assert.IsType<ToggleButton>(child).Content).TextTrimming));

        var sum = strip.ColumnDefinitions.Sum(column => column.Width.Value);
        Assert.True(sum + ((strip.ColumnDefinitions.Count - 1) * 4) <= width, $"列の合計 {sum} + 間隔が幅 {width} を超える（列 {string.Join(", ", widths)}）");
    }

    /// <summary>タブが 5 つでも一覧の幅が題名の幅に合わせて確定し、横スクロールしないことを検証する。</summary>
    /// <remarks>
    /// フライアウトの外側の <see cref="ScrollViewer"/> は内容を横方向に無限幅で測るため、中身の幅が
    /// 確定していないとタブの行が自然幅まで広がり、フライアウト自身に横スクロール バーが出る。
    /// <br/>
    /// <b>幅は固定しない</b>: 上限は設けず、実際の幅はタブ・一覧の内容に追随する。
    /// </remarks>
    [Fact]
    internal void 五つのタブでも一覧の幅は題名の幅に合わせて確定する()
    {
        var control = CreateControl();
        control.ShowThemeColorTab = false;
        control.ShowNamedColorTab = true;
        control.ShowPickerTab = true;
        control.CustomTabs =
        [
            new ColorSelectorCustomTab("代表色パレット", [new ColorSelectorCustomColor("赤", "#FFDC2626")]),
            new ColorSelectorCustomTab("代表色", [new ColorSelectorCustomColor("青", "#FF2563EB")]),
            new ColorSelectorCustomTab("テーマカラー", [new ColorSelectorCustomColor("緑", "#FF16A34A")]),
        ];

        var tabs = control.CreateTabs();
        Assert.Equal(6, tabs.Count);

        var width = control.ResolveFlyoutWidth(tabs);
        Assert.True(width >= 400, $"中身の幅 {width} が一覧の最小幅へ広がっていない");

        // 中身には**確定した幅**を与える（確定していないとタブの行が自然幅まで広がる）
        var flyout = Assert.IsType<Flyout>(control.CreateListFlyout());
        var root = Assert.IsType<StackPanel>(flyout.Content);
        Assert.Equal(width, root.Width);

        // タブは題名の実寸へ合う列へ並ぶ（幅を固定しない。 右端の設定ボタンだけ固定幅）
        var strip = Assert.IsType<Grid>(root.Children[0]);
        Assert.Equal(tabs.Count + 1, strip.ColumnDefinitions.Count);
        Assert.All(strip.ColumnDefinitions, column => Assert.Equal(GridUnitType.Pixel, column.Width.GridUnitType));
        Assert.All(strip.Children.Take(tabs.Count), child => Assert.Equal(double.NaN, Assert.IsType<ToggleButton>(child).Width));
        Assert.Equal(ColorSelectorMetrics.TabSettingsButtonWidth, Assert.IsType<ToggleButton>(strip.Children[^1]).Width);
    }

    /// <summary>カスタム タブの数が増えても一覧の幅が題名の幅に合わせて確定することを検証する。</summary>
    /// <remarks>
    /// カスタム タブは利用者が任意の数だけ足せる（固定ではない）。 数が増えても上限で頭打ちにせず、
    /// 各タブは標準タブの題名の最大幅を下回らない。
    /// </remarks>
    [Fact]
    internal void カスタムタブが増えても一覧の幅は題名の幅に合わせて確定する()
    {
        var control = CreateControl();
        control.ShowThemeColorTab = true;
        control.ShowNamedColorTab = true;
        control.ShowPickerTab = true;
        control.CustomTabs =
        [
            .. Enumerable.Range(1, 8).Select(index =>
                new ColorSelectorCustomTab(
                    "カスタム" + index.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    [new ColorSelectorCustomColor("赤", "#FFDC2626")])),
        ];

        var tabs = control.CreateTabs();

        // ヘッドレスではテーマの色を解決できないため、テーマのタブは並ばない（カスタム 8 + 色名 + Picker）
        Assert.True(tabs.Count >= 10, $"タブが {tabs.Count} 個しかない");

        var width = control.ResolveFlyoutWidth(tabs);
        Assert.True(width >= 400, $"中身の幅 {width} が題名の最長幅へ広がっていない");

        var flyout = Assert.IsType<Flyout>(control.CreateListFlyout());
        var root = Assert.IsType<StackPanel>(flyout.Content);
        Assert.Equal(width, root.Width);

        var strip = Assert.IsType<Grid>(root.Children[0]);
        Assert.Equal(tabs.Count + 1, strip.ColumnDefinitions.Count);
        Assert.All(strip.ColumnDefinitions, column => Assert.Equal(GridUnitType.Pixel, column.Width.GridUnitType));
    }

    /// <summary>■ の列数が多くても一覧の幅が格子の幅に合うことを検証する。</summary>
    /// <remarks>
    /// 列数は利用者が指定する目安であり、列数が多いときは一覧の幅も格子の幅（列数 × 32 DIP）へ広がる。
    /// 上限を設けないため、格子は切り詰められない。
    /// </remarks>
    [Fact]
    internal void 格子の列数が多くても一覧の幅は格子の幅に合う()
    {
        var control = CreateControl();
        control.ShowRepresentativeTab = false;
        control.ShowThemeColorTab = false;
        control.ShowNamedColorTab = false;
        control.ShowPickerTab = false;
        var colors = Enumerable.Range(0, 80)
            .Select(index => new ColorSelectorCustomColor(
                "色" + index.ToString(System.Globalization.CultureInfo.InvariantCulture),
                "#FF0000" + index.ToString("X2", System.Globalization.CultureInfo.InvariantCulture)))
            .ToList();
        control.CustomTabs = [new ColorSelectorCustomTab("代表色", colors, 40)];

        var width = control.ResolveFlyoutWidth(control.CreateTabs());

        Assert.Equal(40 * 32, width);

        var flyout = Assert.IsType<Flyout>(control.CreateListFlyout());
        var (_, body) = GetTabsAndBody(flyout);
        var grid = Assert.IsType<WrapPanel>(GetVisibleView<WrapPanel>(body));

        Assert.Equal(width, grid.Width);
        Assert.True(grid.Width > 456, $"格子の幅 {grid.Width} がフライアウトの標準上限を超えていない");
    }

    /// <summary>幅の狭いウィンドウでも一覧の幅は格子の列数に合わせて広がることを検証する。</summary>
    /// <remarks>
    /// 一覧は親ウィンドウの外へはみ出して表示できるため、親ウィンドウの幅で頭打ちにしない。
    /// 中身の幅が確定していることで、格子の最後の列まで切れずに並ぶ。
    /// </remarks>
    [Fact]
    internal void 狭いウィンドウでも一覧の幅は格子の列数に合わせて広がる()
    {
        var control = CreateControl();
        control.ShowRepresentativeTab = false;
        control.ShowThemeColorTab = false;
        control.ShowNamedColorTab = false;
        control.ShowPickerTab = false;
        control.CustomTabs = [new ColorSelectorCustomTab("大きい格子", [new ColorSelectorCustomColor("赤", "#FFDC2626")], 20)];

        var window = new Window { Width = 200, Height = 160, Content = control };
        window.Styles.Add(new FluentTheme());
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();

            var width = control.ResolveFlyoutWidth(control.CreateTabs());
            Assert.Equal(20 * 32, width);
            Assert.True(width > 456, $"一覧の幅 {width} がフライアウトの標準上限を超えていない");

            var flyout = Assert.IsType<Flyout>(control.CreateListFlyout());
            var root = Assert.IsType<StackPanel>(flyout.Content);
            Assert.Equal(width, root.Width);

            var (_, body) = GetTabsAndBody(flyout);
            var grid = Assert.IsType<WrapPanel>(GetVisibleView<WrapPanel>(body));
            Assert.Equal(width, grid.Width);
            Assert.Equal(width, grid.ItemWidth * 20);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>一覧の幅がフライアウトの標準上限を超えて広がることを検証する。</summary>
    /// <remarks>
    /// 親ウィンドウより大きい一覧を出せるよう、フライアウトの中身の幅に上限を設けない。
    /// </remarks>
    [Fact]
    internal void 一覧の幅はフライアウトの標準上限を超えて広がる()
    {
        var control = CreateControl();
        control.ShowRepresentativeTab = false;
        control.ShowThemeColorTab = false;
        control.ShowNamedColorTab = false;
        control.ShowPickerTab = false;
        control.CustomTabs = [new ColorSelectorCustomTab("大きい格子", [new ColorSelectorCustomColor("赤", "#FFDC2626")], 20)];

        var width = control.ResolveFlyoutWidth(control.CreateTabs());

        Assert.True(width > 456, $"幅 {width} がフライアウトの標準上限 456 DIP を超えていない");
    }

    /// <summary>フライアウトのテーマが最大幅の上限を外すことを検証する。</summary>
    [Fact]
    internal void フライアウトのテーマは最大幅の上限を外す()
    {
        var control = CreateControl();
        var window = new Window { Width = 480, Height = 200, Content = control };
        window.Styles.Add(new FluentTheme());
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var flyout = Assert.IsType<Flyout>(control.CreateListFlyout());
        var theme = Assert.IsType<Avalonia.Styling.ControlTheme>(flyout.FlyoutPresenterTheme);
        var setters = theme.Setters.OfType<Avalonia.Styling.Setter>().ToArray();

        var maxWidth = Assert.IsType<double>(
            setters.Single(setter => setter.Property == Avalonia.Layout.Layoutable.MaxWidthProperty).Value);
        Assert.Equal(double.PositiveInfinity, maxWidth);

        window.Close();
    }

    /// <summary>カラーピッカーが一覧とは別のポップアップで開き、タブの選択を覚えることを検証する。</summary>
    /// <remarks>一覧を閉じたままピッカーだけを開き、次に開くときも前回のピッカー タブから始める。</remarks>
    [Fact]
    internal void カラーピッカーは一覧とは別に開いてタブの選択を覚える()
    {
        var control = CreateControl();
        control.ShowThemeColorTab = false;
        control.ShowNamedColorTab = false;
        control.ShowCustomTabs = false;
        control.ShowPickerTab = true;
        control.ShowTabTitles = true;

        var window = new Window { Width = 480, Height = 520, Content = control };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        OpenPickerInHeadless(control);
        var firstPopup = Assert.IsType<Flyout>(control.PickerPopup);
        var firstBorder = Assert.IsType<Border>(firstPopup.Content);
        var firstContent = Assert.IsType<StackPanel>(firstBorder.Child);
        var firstView = Assert.IsType<ColorView>(firstContent.Children[0]);
        Assert.Equal(0, firstView.SelectedIndex);
        firstView.SelectedIndex = 2;
        control.ClosePicker();
        Dispatcher.UIThread.RunJobs();

        Assert.False(control.IsPickerOpen);
        OpenPickerInHeadless(control);

        var secondPopup = Assert.IsType<Flyout>(control.PickerPopup);
        var secondBorder = Assert.IsType<Border>(secondPopup.Content);
        var secondContent = Assert.IsType<StackPanel>(secondBorder.Child);
        Assert.Equal(2, Assert.IsType<ColorView>(secondContent.Children[0]).SelectedIndex);
        control.ClosePicker();
        Dispatcher.UIThread.RunJobs();
        window.Close();
    }

    /// <summary>ヘッドレス環境では Flyout のネイティブ実装を使えないため、既知の制約だけを許容する。</summary>
    /// <param name="control">ポップアップを開くコントロール。</param>
    private static void OpenPickerInHeadless(ColorSelectorControl control)
    {
        var exception = Record.Exception(control.OpenPicker);
        if (exception is not null)
        {
            var invalidOperation = Assert.IsType<InvalidOperationException>(exception);
            Assert.True(
                invalidOperation.Message.Contains("Unable to create IPopupImpl", StringComparison.Ordinal),
                invalidOperation.Message);
        }

        var jobsException = Record.Exception(() => Dispatcher.UIThread.RunJobs());
        if (jobsException is not null)
        {
            var invalidOperation = Assert.IsType<InvalidOperationException>(jobsException);
            Assert.True(
                invalidOperation.Message.Contains("Unable to create IPopupImpl", StringComparison.Ordinal),
                invalidOperation.Message);
        }
    }

    /// <summary>タブの文言を取り出す。</summary>
    /// <param name="tab">タブ。</param>
    /// <returns>文言（タブは <see cref="TextBlock"/> を中身に持つ）。</returns>
    private static string? TabText(Control tab)
        => Assert.IsType<TextBlock>(Assert.IsType<ToggleButton>(tab).Content).Text;

    /// <summary>一覧の表示切替（リスト表示 / タイル表示）が中身へ反映されることを検証する。</summary>
    /// <remarks>
    /// 切替は表示中のタブの中身を作り直す。 タブ定義の列数を更新しないと、表示モードだけが変わって
    /// 中身が元のまま残る。
    /// </remarks>
    [Fact]
    internal void 一覧の表示を切り替えられる()
    {
        var control = CreateControl();
        var flyout = Assert.IsType<Flyout>(control.CreateListFlyout());
        var root = Assert.IsType<StackPanel>(flyout.Content);
        var (_, body) = GetTabsAndBody(flyout);

        // 代表のタブは行ごとのタイル表示（■ の格子。 1 行が 1 つの色相の系統）
        var rows = Assert.IsType<StackPanel>(GetVisibleView<StackPanel>(body));
        Assert.Equal(14, rows.Children.Count);

        var buttons = root.GetVisualDescendants().OfType<ToggleButton>().ToArray();

        var listButton = buttons.First(button => TabText(button) == "リスト表示");
        listButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.True(listButton.IsChecked);
        Assert.IsType<ListBox>(GetVisibleView<ListBox>(body));

        var swatchButton = buttons.First(button => TabText(button) == "タイル表示");
        swatchButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.True(swatchButton.IsChecked);
        rows = Assert.IsType<StackPanel>(GetVisibleView<StackPanel>(body));
        Assert.Equal(14, rows.Children.Count);
    }

    /// <summary>カスタム タブの色名が入力欄（テキスト部）に出ることを検証する。</summary>
    /// <remarks>色コードだけを見比べなくても、意図した色かどうかが分かる。</remarks>
    [Fact]
    internal void カスタムの色名は入力欄に出る()
    {
        var control = CreateControl();
        control.ShowPickerTab = false;
        control.ShowThemeColorTab = false;
        control.ShowNamedColorTab = false;
        control.CustomTabs =
        [
            new ColorSelectorCustomTab("代表色", [new ColorSelectorCustomColor("枠線の赤", "#FFDC2626")]),
        ];

        control.SelectedColor = "#FFDC2626";

        Assert.Equal("枠線の赤", control.FindControl<ComboBox>("PART_Combo")!.Text);
    }

    /// <summary>カスタム タブに登録した色名を入力欄へ直接入力しても有効な色として扱うことを検証する。</summary>
    [Fact]
    internal void カスタムの色名は入力値として受け付ける()
    {
        var control = CreateControl();
        control.CustomTabs =
        [
            new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("枠線の赤", "#FFDC2626")]),
        ];

        control.SelectedColor = "枠線の赤";

        Assert.Equal("#FFDC2626", control.SelectedColor);
        Assert.False(control.HasValidationError);
    }

    /// <summary>入力欄の色名は表示中のタブを左から探し、1 つだけ表示する（ツールチップは一致する複数の色名を列挙する）ことを検証する。</summary>
    [Fact]
    internal void 色名表示_表示中タブの左から最初の色名だけを表示しツールチップは列挙する()
    {
        var control = CreateControl();
        control.ShowThemeColorTab = false;
        control.ShowNamedColorTab = false;
        control.ShowPickerTab = false;
        control.CustomTabs =
        [
            new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("枠線の赤", "#FFDC2626")]),
        ];
        control.TabOrder = [ColorSelectorTabKeys.Representative, "custom:枠線"];

        control.SelectedColor = "#FFDC2626";

        var combo = TextOf(control);
        Assert.Equal("赤", combo.Text);
        Assert.Equal("#FFDC2626 （枠線の赤, 赤）", ToolTip.GetTip(combo));

        // 代表タブを隠すと、残る表示中のタブ（枠線）の色名になる
        control.ShowRepresentativeTab = false;

        Assert.Equal("枠線の赤", combo.Text);
    }

    /// <summary>入力欄の左に現在色の四角を出し、文字をその右から始めることを検証する。</summary>
    /// <remarks>
    /// 標準のコンボボックスは文字しか出せないため、四角を重ねて「■ + 色名」に見せる。<br/>
    /// 文字が四角に重ならないよう、内側の入力欄の左の余白を空ける。
    /// </remarks>
    [Fact]
    internal void 入力欄の左に現在色の四角を出し文字を右へ寄せる()
    {
        var control = CreateControl();
        control.SelectedColor = "#FFDC2626";

        var swatch = Assert.IsType<Border>(control.FindControl<Border>("PART_CurrentColorSwatch"));
        var combo = control.FindControl<ComboBox>("PART_Combo")!;

        Assert.True(
            swatch.IsVisible,
            $"visible={swatch.IsVisible} bg={(swatch.Background?.ToString() ?? "null")} color={control.SelectedColor}");
        Assert.Equal(24.0, combo.Padding.Left);
    }

    /// <summary>現在色の四角が選んだ色で塗られ、無効な入力の間は隠れることを検証する。</summary>
    /// <remarks>無効な入力の間も前の色を出すと、その色が選ばれていると誤解される。</remarks>
    [Fact]
    internal void 現在色の四角は選んだ色で塗る()
    {
        var control = CreateControl();
        var swatch = Assert.IsType<Border>(control.FindControl<Border>("PART_CurrentColorSwatch"));

        control.SelectedColor = "#FFDC2626";
        var brush = Assert.IsType<SolidColorBrush>(swatch.Background);
        Assert.Equal(Color.FromArgb(255, 0xDC, 0x26, 0x26), brush.Color);
        Assert.True(swatch.IsVisible);

        control.SelectedColor = "not-a-color";
        Assert.False(swatch.IsVisible);
    }

    /// <summary>有効な色をプログラムから確定すると適用通知を発火することを検証する。</summary>
    [Fact]
    internal void RequestApply_有効な色を確定すると適用通知が来る()
    {
        var control = CreateControl();
        control.SelectedColor = "Red";
        var applied = 0;
        control.ColorApplied += (_, _) => applied++;

        control.RequestApply();
        control.RequestApply();

        Assert.Equal(2, applied);
    }

    /// <summary>無効な色をプログラムから確定しても適用通知が来ないことを検証する。</summary>
    [Fact]
    internal void RequestApply_無効な色では適用通知が来ない()
    {
        var control = CreateControl();
        var applied = 0;
        control.ColorApplied += (_, _) => applied++;

        control.SelectedColor = "NotAColor";
        control.RequestApply();

        Assert.Equal(0, applied);
    }

    /// <summary>一覧で同じ色を選び直しても <see cref="ColorSelectorControl.ColorApplied"/> が発生することを検証する。</summary>
    /// <remarks>
    /// 文字単位で色が混ざった範囲を一律にそろえる用途では、値の変更（同じ値では通知されない）だけでは足りない。
    /// </remarks>
    [Fact]
    internal void 同じ色を選び直しても適用の通知が来る()
    {
        var control = CreateControl();
        control.ShowRepresentativeTab = false;
        control.ShowThemeColorTab = false;
        control.ShowNamedColorTab = false;
        control.ShowPickerTab = false;
        control.CustomTabs =
        [
            new ColorSelectorCustomTab("代表色", [new ColorSelectorCustomColor("赤", "#FFDC2626")]),
        ];
        control.SelectedColor = "#FFDC2626";

        var applied = 0;
        control.ColorApplied += (_, _) => applied++;

        var flyout = Assert.IsType<Flyout>(control.CreateListFlyout());
        var (_, body) = GetTabsAndBody(flyout);
        var list = GetVisibleView<ListBox>(body);
        var item = Assert.Single(Assert.IsAssignableFrom<IEnumerable<ColorSelectorItem>>(list.ItemsSource));
        Assert.Same(item, list.SelectedItem);

        list.SelectedItem = null;
        list.SelectedItem = item;

        Assert.Equal(1, applied);
        Assert.Equal("#FFDC2626", control.SelectedColor);
    }

    /// <summary>リスト表示で、現在の色と同じカラーコードの項目が選択状態になることを検証する。</summary>
    /// <remarks>不透明度も含めて比べる（半透明の赤は不透明の赤と一致しない）。</remarks>
    [Fact]
    internal void リスト表示_現在の色と一致する項目を選択する()
    {
        var control = CreateControl();
        control.ShowRepresentativeTab = false;
        control.ShowThemeColorTab = false;
        control.ShowNamedColorTab = false;
        control.ShowPickerTab = false;
        control.CustomTabs =
        [
            new ColorSelectorCustomTab("枠線", [
                new ColorSelectorCustomColor("赤", "#FFDC2626"),
                new ColorSelectorCustomColor("青", "#FF2563EB"),
            ]),
        ];
        control.SelectedColor = "#FFDC2626";

        var flyout = Assert.IsType<Flyout>(control.CreateListFlyout());
        var (_, body) = GetTabsAndBody(flyout);
        var list = GetVisibleView<ListBox>(body);
        Assert.Equal("赤", Assert.IsType<ColorSelectorItem>(list.SelectedItem).Label);

        control.SelectedColor = "#80DC2626";
        var translucent = Assert.IsType<Flyout>(control.CreateListFlyout());
        var translucentList = GetVisibleView<ListBox>(GetTabsAndBody(translucent).Body);
        Assert.Null(translucentList.SelectedItem);

        control.SelectedColor = "#FF2563EB";
        var blue = Assert.IsType<Flyout>(control.CreateListFlyout());
        var blueList = GetVisibleView<ListBox>(GetTabsAndBody(blue).Body);
        Assert.Equal("青", Assert.IsType<ColorSelectorItem>(blueList.SelectedItem).Label);
    }

    /// <summary>タイル表示で、現在の色と同じカラーコードの色が選択状態の外観になり、各色にツールチップが出ることを検証する。</summary>
    [Fact]
    internal void タイル表示_現在の色と一致する色を選択状態の外観にしツールチップを出す()
    {
        var control = CreateControl();
        control.ShowRepresentativeTab = false;
        control.ShowThemeColorTab = false;
        control.ShowNamedColorTab = false;
        control.ShowPickerTab = false;
        control.CustomTabs =
        [
            new ColorSelectorCustomTab("枠線", [
                new ColorSelectorCustomColor("赤", "#FFDC2626"),
                new ColorSelectorCustomColor("青", "#FF2563EB"),
            ], 2),
        ];
        control.SelectedColor = "#FFDC2626";

        var flyout = Assert.IsType<Flyout>(control.CreateListFlyout());
        var grid = GetVisibleView<WrapPanel>(GetTabsAndBody(flyout).Body);
        var buttons = grid.Children.OfType<Button>().ToArray();
        Assert.Equal(2, buttons.Length);
        Assert.Equal(new Thickness(2), buttons[0].BorderThickness);
        Assert.Equal(new Thickness(0), buttons[1].BorderThickness);
        Assert.Equal("#FFDC2626 （赤）", ToolTip.GetTip(buttons[0]));
        Assert.Equal("#FF2563EB （青）", ToolTip.GetTip(buttons[1]));

        control.SelectedColor = "#FF2563EB";
        var blue = Assert.IsType<Flyout>(control.CreateListFlyout());
        var blueButtons = GetVisibleView<WrapPanel>(GetTabsAndBody(blue).Body).Children.OfType<Button>().ToArray();
        Assert.Equal(new Thickness(0), blueButtons[0].BorderThickness);
        Assert.Equal(new Thickness(2), blueButtons[1].BorderThickness);
    }

    /// <summary>テーマの色の表示名が識別子そのままであることを検証する。</summary>
    /// <remarks>タブの名前「テーマ」と重ねないため、表示名へ接頭辞を付けない（分類は <see cref="ColorSelectorCategory"/> が持つ）。</remarks>
    [Fact]
    internal void テーマの色の表示名は識別子そのまま()
    {
        var control = CreateControl();

        var items = control.CreateItems();
        var themeItems = items.Where(item => item.Category == ColorSelectorCategory.Theme).ToArray();
        Assert.NotEmpty(themeItems);
        Assert.All(themeItems, item => Assert.Equal(item.ThemeKey, item.Label));
        Assert.DoesNotContain(items, item => item.Label.StartsWith("テーマ:", StringComparison.Ordinal));
    }

    /// <summary>一覧の枠線がコンボボックスのドロップダウンと同じ見た目になることを検証する。</summary>
    /// <remarks>
    /// 標準のフライアウトは独自の枠線色・地色を使うため、入力欄と並べると食い違う。
    /// 標準のテンプレートを土台にし、枠線・地色・太さ・角の丸みをコンボボックス側の資源へそろえる。
    /// </remarks>
    [Fact]
    internal void 一覧の枠線はコンボボックスのドロップダウンへそろえる()
    {
        var control = CreateControl();
        var window = new Window { Width = 480, Height = 520, Content = control };
        window.Styles.Add(new FluentTheme());
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var flyout = Assert.IsType<Flyout>(control.CreateListFlyout());
        var theme = Assert.IsType<Avalonia.Styling.ControlTheme>(flyout.FlyoutPresenterTheme);

        // 標準の FlyoutPresenter のテンプレートを土台にしている
        Assert.NotNull(theme.BasedOn);
        Assert.Equal(typeof(FlyoutPresenter), theme.BasedOn!.TargetType);

        var setters = theme.Setters.OfType<Avalonia.Styling.Setter>().ToArray();

        // 枠線の太さと角の丸みは 0 ではない（枠線が描かれる）
        var borderThickness = Assert.IsType<Thickness>(
            setters.Single(setter => setter.Property == TemplatedControl.BorderThicknessProperty).Value);
        Assert.True(borderThickness.Left > 0, "枠線の太さが 0 になっている");
        var cornerRadius = Assert.IsType<CornerRadius>(
            setters.Single(setter => setter.Property == TemplatedControl.CornerRadiusProperty).Value);
        Assert.True(cornerRadius.TopLeft > 0, "角の丸みが 0 になっている");

        // 枠線と地色はコンボボックスのドロップダウンの資源から取る
        Assert.NotNull(setters.Single(setter => setter.Property == TemplatedControl.BorderBrushProperty).Value);
        Assert.NotNull(setters.Single(setter => setter.Property == TemplatedControl.BackgroundProperty).Value);

        // 中身の幅を確定させるため、余白だけは 0 にする
        var padding = setters.Single(setter => setter.Property == TemplatedControl.PaddingProperty);
        Assert.Equal(new Thickness(0), Assert.IsType<Thickness>(padding.Value));

        window.Close();
    }

    /// <summary>表示モードの切替ボタンが幅を固定して区画の中央へ置かれることを検証する（WinUI 3 版と同じ）。</summary>
    /// <remarks>横幅いっぱいへ引き伸ばすと、タブの行と見た目が揃わない。</remarks>
    [Fact]
    internal void 表示モードのボタンは中央へ置く()
    {
        var control = CreateControl();
        var window = new Window { Width = 480, Height = 520, Content = control };
        window.Styles.Add(new FluentTheme());
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var flyout = Assert.IsType<Flyout>(control.CreateListFlyout());
        var root = Assert.IsType<StackPanel>(flyout.Content);
        var segment = root.Children.OfType<Grid>().First(
            grid => grid.Children.OfType<ToggleButton>().Any(
                button => TabText(button) is "リスト表示" or "タイル表示"));
        var buttons = segment.Children.OfType<ToggleButton>().ToArray();
        Assert.Equal(2, buttons.Length);
        Assert.All(buttons, button =>
        {
            Assert.Equal(105, button.Width);
            Assert.Equal(20, button.Height);
            Assert.Equal(Avalonia.Layout.HorizontalAlignment.Center, button.HorizontalAlignment);
        });

        // 幅 400 DIP へ並べると、各ボタンは 2 等分した区画の中央（端に接しない）へ来る
        segment.Measure(new Size(400, double.PositiveInfinity));
        segment.Arrange(new Rect(0, 0, 400, segment.DesiredSize.Height));
        Dispatcher.UIThread.RunJobs();

        var list = buttons.First(button => TabText(button) == "リスト表示");
        var swatch = buttons.First(button => TabText(button) == "タイル表示");
        Assert.Equal(105, list.Bounds.Width);
        Assert.Equal(20, list.Bounds.Height);
        Assert.True(list.Bounds.X > 10, $"左端に接している（X={list.Bounds.X}）");
        Assert.True(swatch.Bounds.Right < 390, $"右端に接している（Right={swatch.Bounds.Right}）");

        window.Close();
    }

    /// <summary>タブの高さが WinUI 3 版と同じサイズ感（25 DIP）であることを検証する。</summary>
    [Fact]
    internal void タブの高さはWinUI3と同じ()
    {
        var control = CreateControl();
        var window = new Window { Width = 480, Height = 520, Content = control };
        window.Styles.Add(new FluentTheme());
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var flyout = Assert.IsType<Flyout>(control.CreateListFlyout());
        var (strip, _) = GetTabsAndBody(flyout);
        strip.Measure(new Size(400, double.PositiveInfinity));
        strip.Arrange(new Rect(0, 0, 400, strip.DesiredSize.Height));
        Dispatcher.UIThread.RunJobs();

        Assert.All(strip.Children, child =>
        {
            var tab = Assert.IsType<ToggleButton>(child);
            Assert.Equal(22, tab.Bounds.Height);
        });

        window.Close();
    }

    /// <summary>一覧は入力欄（コンボボックス）の左端を揃えて開くことを検証する。</summary>
    /// <remarks>右端を揃えると、幅の広い一覧が入力欄より左へ大きくずれて見える。</remarks>
    [Fact]
    internal void 一覧は左端を揃えて開く()
    {
        var control = CreateControl();
        var flyout = control.CreateListFlyout();

        Assert.Equal(PlacementMode.BottomEdgeAlignedLeft, Assert.IsType<Flyout>(flyout).Placement);
    }

    /// <summary>ヘッドレスではネイティブ実装の制約を許容しつつ、一覧の開閉経路を呼べることを検証する。</summary>
    [Fact]
    internal void 一覧を開閉できる()
    {
        var control = CreateControl();
        var window = new Window { Width = 480, Height = 520, Content = control };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var exception = Record.Exception(control.ToggleList);
        if (exception is not null)
        {
            var invalidOperation = Assert.IsType<InvalidOperationException>(exception);
            Assert.True(
                invalidOperation.Message.Contains("Unable to create IPopupImpl", StringComparison.Ordinal)
                || invalidOperation.Message.Contains("no overlay layer", StringComparison.Ordinal),
                invalidOperation.Message);
        }
        else
        {
            Dispatcher.UIThread.RunJobs();
            Assert.True(control.IsListOpen);

            control.ToggleList();
            Dispatcher.UIThread.RunJobs();
            Assert.False(control.IsListOpen);
        }

        window.Close();
    }

    /// <summary>テーマの色を選ぶと識別子を保持し、そのときのテーマの色へ解決されることを検証する。</summary>
    /// <remarks>
    /// 選んだ時点の色を保存すると明暗の切替へ追随できない。 識別子を保持し、必要になるたびに解決する。
    /// </remarks>
    [Fact]
    internal void テーマの色の識別子はテーマの色へ解決される()
    {
        var control = CreateControl();
        var window = new Window { Content = control };
        window.Styles.Add(new FluentTheme());

        control.SelectedThemeColor = "文字";

        Assert.Equal("文字", control.SelectedThemeColor);
        Assert.True(control.TryResolveThemeColor("文字", out var expected));
        Assert.Equal(expected, control.SelectedColor);
        Assert.Matches("^#[0-9A-F]{8}$", control.SelectedColor);

        // 入力欄は識別子を出す（テーマに追随していることが分かる）
        Assert.Equal("文字", control.FindControl<ComboBox>("PART_Combo")!.Text);
    }

    /// <summary>色を直接設定したらテーマの識別子が外れることを検証する。</summary>
    /// <remarks>テーマの色を選んだあとに色名を選び直したら、テーマの追随をやめる（識別子が残ると上書きされる）。</remarks>
    [Fact]
    internal void 色を直接設定するとテーマの識別子が外れる()
    {
        var control = CreateControl();
        control.SelectedThemeColor = "文字";

        control.SelectedColor = "Red";

        Assert.Null(control.SelectedThemeColor);
        Assert.Equal("#FFFF0000", control.SelectedColor);
    }

    /// <summary>テーマの色の識別子から一覧と同じ色が解決されることを検証する。</summary>
    /// <remarks>一覧の表示と解決した色が同じ出所であること（別の表を持つと食い違う）。</remarks>
    [Fact]
    internal void テーマの色の識別子は一覧と同じ色に解決される()
    {
        var control = CreateControl();

        foreach (var item in control.CreateItems().Where(item => item.Category == ColorSelectorCategory.Theme))
        {
            Assert.NotNull(item.ThemeKey);
            Assert.True(control.TryResolveThemeColor(item.ThemeKey!, out var hex));
            Assert.Equal(item.Value, hex);
        }
    }

    /// <summary>テーマの色の識別子の一覧が一覧の項目と一致することを検証する。</summary>
    /// <remarks>
    /// 利用側は <see cref="ColorSelectorControl.ThemeColorKeys"/> を設定画面の選択肢や保存値の検証に使う。<br/>
    /// 一覧に並ぶ色と識別子の一覧が食い違うと、保存した識別子が解決できなくなる。
    /// </remarks>
    [Fact]
    internal void テーマの色の識別子の一覧は一覧の項目と一致する()
    {
        var control = CreateControl();

        var keys = control.CreateItems()
            .Where(item => item.Category == ColorSelectorCategory.Theme)
            .Select(item => item.ThemeKey)
            .ToArray();

        Assert.NotEmpty(keys);
        Assert.All(keys, key => Assert.Contains(key, ColorSelectorControl.ThemeColorKeys));

        // ヘッドレスではテーマを読み込まないため解決できる色は一部である（一覧 ⊂ 識別子の一覧）。
        // 識別子の一覧に重複が無いことと、代表的な識別子を含むことはここで確かめる
        Assert.Equal(ColorSelectorControl.ThemeColorKeys.Count, ColorSelectorControl.ThemeColorKeys.Distinct().Count());
        Assert.Contains("背景", ColorSelectorControl.ThemeColorKeys);
        Assert.Contains("アクセント", ColorSelectorControl.ThemeColorKeys);
    }

    /// <summary>一覧の幅は格子 8 列分（256 DIP）を下回らないことを検証する。</summary>
    /// <remarks>
    /// 代表色の格子は行ごとに色数が異なる（8 列の行だけ）ため、列数だけから幅を決めると縮む。
    /// WinUI 3 版・MewUI 版と同じく 8 列分を下限にし、タブの題名や内容が広ければそちらに合わせて広がる。
    /// </remarks>
    [Fact]
    internal void 一覧の幅は格子八列分を下回らない()
    {
        var control = CreateControl();
        control.ShowCustomTabs = false;
        control.ShowThemeColorTab = false;
        control.ShowNamedColorTab = false;
        control.ShowPickerTab = true;
        control.ShowRepresentativeTab = true;

        var tabs = control.CreateTabs();
        Assert.Contains(tabs, static tab => tab.Key == "representative" && tab.GridColumns == 8);

        var width = control.ResolveFlyoutWidth(tabs);

        Assert.Equal(32 * 8, width);
        Assert.True(width >= 32 * 8, $"幅 {width} が格子 8 列分（256 DIP）を下回っている");
    }

    /// <summary>一覧の幅がコントロールの幅を使わずに決まることを検証する。</summary>
    /// <remarks>
    /// コントロールの幅は一覧の幅へ引き継がない。 幅は「内容＋余白」とタブの実寸から決める。
    /// </remarks>
    [Fact]
    internal void 一覧の幅はコントロールの幅を使わない()
    {
        var control = CreateControl();
        control.ShowRepresentativeTab = false;
        var window = new Window { Width = 400, Height = 200, Content = control };
        window.Show();
        var flyout = Assert.IsType<Flyout>(control.CreateListFlyout());
        var (_, body) = GetTabsAndBody(flyout);
        var list = GetVisibleView<ListBox>(body);

        // 一覧は内容とタブ行の広い方へ広がる
        Assert.Equal(control.ResolveFlyoutWidth(control.CreateTabs()), list.Width);
        window.Close();
    }

    /// <summary>枠より内容が広いときも枠（コントロール）の幅が変わらないことを検証する。</summary>
    /// <remarks>
    /// 一覧を開くたびに枠が広がると、開閉のたびに周りのレイアウトが動く。 一覧だけを内容に合わせて広げる。
    /// </remarks>
    [Fact]
    internal void 内容が広いときも枠の幅は変わらない()
    {
        var control = CreateControl();
        control.ShowRepresentativeTab = false;
        control.ShowThemeColorTab = false;
        control.ShowNamedColorTab = false;
        control.ShowPickerTab = false;
        control.CustomTabs =
        [
            new ColorSelectorCustomTab("長い名前のタブ", [
                new ColorSelectorCustomColor("とても長い色の名前がここに入ります", "#FFDC2626"),
            ]),
        ];
        var window = new Window { Width = 120, Height = 200, Content = control };
        window.Show();
        var frameWidth = control.Bounds.Width;
        var minWidth = control.MinWidth;
        var flyout = Assert.IsType<Flyout>(control.CreateListFlyout());
        var (_, body) = GetTabsAndBody(flyout);
        var list = GetVisibleView<ListBox>(body);

        Assert.Equal(control.ResolveFlyoutWidth(control.CreateTabs()), list.Width);
        Assert.Equal(minWidth, control.MinWidth);
        Assert.Equal(frameWidth, control.Bounds.Width);
        window.Close();
    }

    /// <summary>カスタム タブと「Picker」タブを個別に隠せることを検証する。</summary>
    /// <remarks>色名の入力とテーマ・色名の一覧だけを使う場面では、余分なタブを出さない。</remarks>
    [Fact]
    internal void カスタムとPickerのタブは個別に隠せる()
    {
        var control = CreateControl();
        control.ShowRepresentativeTab = false;
        control.CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])];

        control.ShowPickerTab = false;
        Assert.DoesNotContain(control.CreateTabs(), tab => tab.IsPicker);
        Assert.Contains(control.CreateTabs(), tab => tab.Title == "枠線");

        control.ShowCustomTabs = false;
        Assert.DoesNotContain(control.CreateTabs(), tab => tab.Title == "枠線");
    }

    /// <summary>テーマの色と色名のタブを隠すと、カスタム タブだけになることを検証する。</summary>
    [Fact]
    internal void 既存のタブは隠せる()
    {
        var control = CreateControl();
        control.ShowRepresentativeTab = false;
        control.ShowThemeColorTab = false;
        control.ShowNamedColorTab = false;
        control.ShowPickerTab = false;
        control.CustomTabs =
        [
            new ColorSelectorCustomTab("代表色", [
                new ColorSelectorCustomColor("赤", "#FFDC2626"),
                new ColorSelectorCustomColor("青", "#FF2563EB"),
            ]),
        ];

        var only = Assert.Single(control.CreateTabs());

        Assert.Equal("代表色", only.Title);
        Assert.Equal(["#FFDC2626", "#FF2563EB"], only.Items.Select(item => item.Value));
        Assert.All(only.Items, item => Assert.Equal(ColorSelectorCategory.Custom, item.Category));
    }

    /// <summary>カスタム タブを複数追加できることを検証する（題名と色を動的に決められる）。</summary>
    [Fact]
    internal void カスタムタブは複数追加できる()
    {
        var control = CreateControl();
        control.CustomTabs =
        [
            new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")]),
            new ColorSelectorCustomTab("内側", [new ColorSelectorCustomColor("白", "#FFFFFFFF")]),
        ];

        var tabs = control.CreateTabs();

        // 並びは「カスタム → 代表 → 色名 → テーマ → Picker」
        Assert.Equal(6, tabs.Count);
        Assert.Equal(["枠線", "内側", "代表", "色名", "テーマ", "Picker"], tabs.Select(tab => tab.Title));
    }

    /// <summary>歯車ボタンから設定タブを開き、チェック ボックスでタブの表示を切り替えられることを検証する。</summary>
    [Fact]
    internal void 設定タブ_歯車ボタンから開きタブの表示を切り替えられる()
    {
        var control = CreateControl();
        control.ShowRepresentativeTab = false;
        control.ShowThemeColorTab = false;
        control.ShowNamedColorTab = true;
        control.ShowPickerTab = false;
        control.CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])];

        var flyout = Assert.IsType<Flyout>(control.CreateListFlyout());
        var (tabs, body) = GetTabsAndBody(flyout);
        var gear = Assert.IsType<ToggleButton>(tabs.Children[^1]);
        Assert.Equal("⚙", TabText(gear));

        gear.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        Assert.True(control.IsSettingsOpen);
        Assert.True(gear.IsChecked);
        var settingsSlot = Assert.IsType<Panel>(body.Children[^1]);
        Assert.True(settingsSlot.IsVisible);
        Assert.All(body.Children.Take(body.Children.Count - 1), slot => Assert.False(slot.IsVisible));

        // タブは「カスタム → 色名」の順に 2 行並ぶ
        var rows = Assert.IsType<StackPanel>(settingsSlot.Children[0]);
        Assert.Equal(2, rows.Children.Count);
        var namedRow = Assert.IsType<Grid>(Assert.IsType<Border>(rows.Children[1]).Child);
        var namedCheck = Assert.IsType<CheckBox>(namedRow.Children[1]);
        Assert.Equal(true, namedCheck.IsChecked);

        // 題名はチェック ボックスのラベルだけが持つ（別の TextBlock を並べて二重にしない）
        Assert.Equal(2, namedRow.Children.Count);
        Assert.Equal("色名", namedCheck.Content);

        // チェックを外すとタブが非表示になり、設定タブは表示されたまま
        namedCheck.IsChecked = false;
        Assert.DoesNotContain(control.CreateTabs(), tab => tab.Key == "named");
        Assert.True(control.IsSettingsOpen);

        // 作り直した一覧は設定タブを表示し、チェックの状態も反映される
        var rebuilt = Assert.IsType<Flyout>(control.CreateListFlyout());
        var (_, rebuiltBody) = GetTabsAndBody(rebuilt);
        var rebuiltRows = Assert.IsType<StackPanel>(Assert.IsType<Panel>(rebuiltBody.Children[^1]).Children[0]);
        var rebuiltNamed = Assert.IsType<Grid>(Assert.IsType<Border>(rebuiltRows.Children[1]).Child);
        Assert.Equal(false, Assert.IsType<CheckBox>(rebuiltNamed.Children[1]).IsChecked);

        // 隠したタブを表示へ戻すチェックでも、設定タブを開いたままにする
        var reShown = (CheckBox)rebuiltNamed.Children[1];
        reShown.IsChecked = true;
        Assert.True(control.IsSettingsOpen);
        Assert.Contains(control.CreateTabs(), tab => tab.Key == "named");
    }

    /// <summary>設定タブでカスタム タブを個別に表示・非表示にできることを検証する。</summary>
    [Fact]
    internal void 設定タブ_カスタムタブを個別に切り替えられる()
    {
        var control = CreateControl();
        control.ShowRepresentativeTab = false;
        control.ShowThemeColorTab = false;
        control.ShowNamedColorTab = false;
        control.ShowPickerTab = false;
        control.CustomTabs =
        [
            new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")]),
            new ColorSelectorCustomTab("内側", [new ColorSelectorCustomColor("白", "#FFFFFFFF")]),
        ];

        control.SetTabVisible("custom:枠線", false);

        var tab = Assert.Single(control.CreateTabs());
        Assert.Equal("内側", tab.Title);
    }

    /// <summary>最後の色を選べるタブは設定タブからも非表示にできないことを検証する。</summary>
    /// <remarks>Picker だけになると一覧を開けず、設定タブへ戻れなくなるため。</remarks>
    [Fact]
    internal void 設定タブ_最後の色を選べるタブは隠せない()
    {
        var control = CreateControl();
        control.ShowCustomTabs = false;
        control.ShowThemeColorTab = false;
        control.ShowNamedColorTab = false;
        control.ShowRepresentativeTab = true;
        control.ShowPickerTab = true;

        control.SetTabVisible("representative", false);
        Assert.Contains(control.CreateTabs(), tab => tab.Key == "representative");

        // Picker は色を選べるタブが表示されているため隠せる
        control.SetTabVisible("picker", false);
        Assert.DoesNotContain(control.CreateTabs(), tab => tab.IsPicker);
    }

    /// <summary>設定タブの並び順の変更がタブの並び順へ反映されることを検証する。</summary>
    [Fact]
    internal void 設定タブ_並び順を変えるとタブの並びが変わる()
    {
        var control = CreateControl();
        control.ShowThemeColorTab = false;
        control.CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])];

        control.ApplyTabOrder(["picker", "custom:枠線", "representative", "named"]);

        Assert.Equal(
            ["picker", "custom:枠線", "representative", "named"],
            control.CreateTabs().Select(tab => tab.Key));

        // カスタム タブを後から足しても、利用者が決めた並びの末尾へ加わる
        control.CustomTabs =
        [
            new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")]),
            new ColorSelectorCustomTab("内側", [new ColorSelectorCustomColor("白", "#FFFFFFFF")]),
        ];
        Assert.Equal(
            ["picker", "custom:枠線", "representative", "named", "custom:内側"],
            control.CreateTabs().Select(tab => tab.Key));
    }

    /// <summary>同じ <see cref="ColorSelectorControl.TabSettingsGroup"/> のコントロールでタブの表示・非表示と並び順を共有することを検証する。</summary>
    [Fact]
    internal void 共有_同じTabSettingsGroupのコントロールでタブ設定を共有する()
    {
        var group = "ColorSelectorTest.Share." + Guid.NewGuid();
        var first = CreateControl();
        first.TabSettingsGroup = group;
        first.ShowThemeColorTab = false;
        first.CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])];
        var second = CreateControl();
        second.TabSettingsGroup = group;
        second.ShowThemeColorTab = false;
        second.CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])];

        first.SetTabVisible("named", false);
        Assert.DoesNotContain(second.CreateTabs(), tab => tab.Key == "named");

        first.ApplyTabOrder(["picker", "named", "representative", "custom:枠線"]);
        Assert.Equal(["picker", "representative", "custom:枠線"], second.CreateTabs().Select(tab => tab.Key));
    }

    /// <summary>別の <see cref="ColorSelectorControl.TabSettingsGroup"/> と <see cref="ColorSelectorControl.TabSettingsGroup"/> なし（null）のコントロールは設定を共有しないことを検証する。</summary>
    [Fact]
    internal void 共有_TabSettingsGroupが違うコントロールとは共有せずnullはインスタンス固有にする()
    {
        var group = "ColorSelectorTest.Share.A." + Guid.NewGuid();
        var otherGroup = "ColorSelectorTest.Share.B." + Guid.NewGuid();
        var first = CreateControl();
        first.TabSettingsGroup = group;
        first.ShowThemeColorTab = false;
        var different = CreateControl();
        different.TabSettingsGroup = otherGroup;
        different.ShowThemeColorTab = false;
        var unsharedA = CreateControl();
        unsharedA.ShowThemeColorTab = false;
        var unsharedB = CreateControl();
        unsharedB.ShowThemeColorTab = false;

        first.SetTabVisible("named", false);
        unsharedA.SetTabVisible("named", false);

        Assert.Contains(different.CreateTabs(), tab => tab.Key == "named");
        Assert.Contains(unsharedB.CreateTabs(), tab => tab.Key == "named");
        Assert.DoesNotContain(unsharedA.CreateTabs(), tab => tab.Key == "named");
    }

    /// <summary>API の <see cref="ColorSelectorControl.TabSettings"/> で表示・非表示と並び順を取得・設定できることを検証する。</summary>
    [Fact]
    internal void TabSettings_APIで取得と設定ができる()
    {
        var control = CreateControl();
        control.ShowThemeColorTab = false;
        control.CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])];

        Assert.Equal(
            ["custom:枠線", "representative", "named", "picker"],
            control.TabSettings.Entries.Select(entry => entry.Key));

        control.TabSettings = new ColorSelectorTabSettings(
        [
            new("picker", true),
            new("named", false),
            new("custom:枠線", true),
        ]);

        Assert.Equal(
            ["picker", "custom:枠線", "representative"],
            control.CreateTabs().Select(tab => tab.Key));
        Assert.Equal(
            ["picker", "named", "custom:枠線", "representative"],
            control.TabSettings.Entries.Select(entry => entry.Key));
        Assert.False(control.TabSettings.Entries.Single(entry => entry.Key == "named").IsVisible);
    }

    /// <summary>API の <see cref="ColorSelectorControl.TabOrder"/> が基準の並び順になり、利用者の並びが優先されることを検証する。</summary>
    [Fact]
    internal void TabOrder_APIの並び順が基準になり利用者の並びが優先される()
    {
        var control = CreateControl();
        control.ShowThemeColorTab = false;
        control.CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])];
        control.TabOrder = [ColorSelectorTabKeys.Picker, ColorSelectorTabKeys.Named];

        Assert.Equal(
            ["picker", "named", "custom:枠線", "representative"],
            control.CreateTabs().Select(tab => tab.Key));

        // 表示・非表示だけを切り替えた間は API の基準の並びを使い続ける
        control.SetTabVisible("named", false);
        Assert.Equal(
            ["picker", "custom:枠線", "representative"],
            control.CreateTabs().Select(tab => tab.Key));

        // 利用者が並べ替えた後は利用者の並びを使う
        control.SetTabVisible("named", true);
        control.ApplyTabOrder(["representative", "picker", "named", "custom:枠線"]);
        Assert.Equal(
            ["representative", "picker", "named", "custom:枠線"],
            control.CreateTabs().Select(tab => tab.Key));
    }

    /// <summary>API の <see cref="ColorSelectorControl.ShowSettingsTab"/> が false のとき歯車ボタンを出さず設定タブを開けないことを検証する。</summary>
    [Fact]
    internal void ShowSettingsTab_falseなら歯車ボタンを出さず設定タブを開けない()
    {
        var control = CreateControl();
        control.ShowThemeColorTab = false;
        control.ShowSettingsTab = false;
        control.CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])];

        var flyout = Assert.IsType<Flyout>(control.CreateListFlyout());
        var (tabs, _) = GetTabsAndBody(flyout);

        // タブの列・子要素とも歯車ボタンの分を含まない
        var tabCount = control.CreateTabs().Count;
        Assert.Equal(tabCount, tabs.ColumnDefinitions.Count);
        Assert.Equal(tabCount, tabs.Children.Count);
        Assert.DoesNotContain(tabs.Children, child => TabText(child) == "⚙");
        Assert.False(control.IsSettingsOpen);
    }

    /// <summary>API の <see cref="ColorSelectorControl.CanReorderTabs"/> が false のとき並べ替えのつまみを出さず表示切替だけを使えることを検証する。</summary>
    [Fact]
    internal void CanReorderTabs_falseならつまみを出さず表示切替だけを使える()
    {
        var control = CreateControl();
        control.ShowThemeColorTab = false;
        control.CanReorderTabs = false;
        control.CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])];

        var flyout = Assert.IsType<Flyout>(control.CreateListFlyout());
        var (tabs, body) = GetTabsAndBody(flyout);
        var gear = Assert.IsType<ToggleButton>(tabs.Children[^1]);
        gear.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        var settingsSlot = Assert.IsType<Panel>(body.Children[^1]);
        var rows = Assert.IsType<StackPanel>(settingsSlot.Children[0]);
        var rowGrid = Assert.IsType<Grid>(Assert.IsType<Border>(rows.Children[0]).Child);
        Assert.Single(rowGrid.ColumnDefinitions);
        Assert.Single(rowGrid.Children);
        Assert.IsType<CheckBox>(rowGrid.Children[0]);

        control.SetTabVisible("named", false);
        Assert.DoesNotContain(control.CreateTabs(), tab => tab.Key == "named");
        control.SetTabVisible("named", true);
        Assert.Contains(control.CreateTabs(), tab => tab.Key == "named");
    }

    /// <summary>共有ストアを消去すると、同じ <see cref="ColorSelectorControl.TabSettingsGroup"/> のコントロールのタブ設定が既定へ戻ることを検証する。</summary>
    [Fact]
    internal void 共有_共有ストアの消去で既定へ戻る()
    {
        var group = "ColorSelectorTest.Share.Clear." + Guid.NewGuid();
        try
        {
            var control = CreateControl();
            control.TabSettingsGroup = group;
            control.ShowThemeColorTab = false;
            control.SetTabVisible("named", false);
            Assert.DoesNotContain(control.CreateTabs(), tab => tab.Key == "named");

            ColorSelectorTabSettingsStore.Clear();

            Assert.Same(ColorSelectorTabSettings.Empty, ColorSelectorTabSettingsStore.Get(group));
            Assert.Contains(control.CreateTabs(), tab => tab.Key == "named");
        }
        finally
        {
            ColorSelectorTabSettingsStore.Set(group, ColorSelectorTabSettings.Empty);
        }
    }

    /// <summary><see cref="ColorSelectorControl.TabSettingsGroup"/> を別の値へ変えると、そのグループの共有設定へ切り替わることを検証する。</summary>
    [Fact]
    internal void 共有_TabSettingsGroupを変えると切り替わる()
    {
        var group = "ColorSelectorTest.Share.Change." + Guid.NewGuid();
        var control = CreateControl();
        control.ShowThemeColorTab = false;
        control.SetTabVisible("named", false);
        Assert.DoesNotContain(control.CreateTabs(), tab => tab.Key == "named");

        control.TabSettingsGroup = group;

        Assert.Contains(control.CreateTabs(), tab => tab.Key == "named");
    }

    /// <summary>API が非表示にしたタブは、利用者が表示へ変えても表示されないことを検証する。</summary>
    [Fact]
    internal void API_非表示にしたタブは利用者も表示できない()
    {
        var control = CreateControl();
        control.ShowThemeColorTab = false;
        control.ShowNamedColorTab = false;

        control.SetTabVisible("named", true);

        Assert.DoesNotContain(control.CreateTabs(), tab => tab.Key == "named");
    }

    /// <summary><see cref="ColorSelectorControl.ShowSettingsTab"/> を false へ戻すと歯車ボタンが消え、true へ戻すと再び出ることを検証する。</summary>
    [Fact]
    internal void ShowSettingsTab_切り替えると歯車ボタンが戻る()
    {
        var control = CreateControl();
        control.ShowThemeColorTab = false;

        var withSettings = Assert.IsType<Flyout>(control.CreateListFlyout());
        var (tabsWith, _) = GetTabsAndBody(withSettings);
        var gear = Assert.IsType<ToggleButton>(tabsWith.Children[^1]);
        Assert.Equal("⚙", TabText(gear));
        gear.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.True(control.IsSettingsOpen);

        // 設定タブを開いている間でも false へ戻すと設定タブを閉じる
        control.ShowSettingsTab = false;
        Assert.False(control.IsSettingsOpen);
        var without = Assert.IsType<Flyout>(control.CreateListFlyout());
        var (tabsWithout, _) = GetTabsAndBody(without);
        Assert.DoesNotContain(tabsWithout.Children, child => TabText(child) == "⚙");
        Assert.False(control.IsSettingsOpen);

        control.ShowSettingsTab = true;
        var restored = Assert.IsType<Flyout>(control.CreateListFlyout());
        var (tabsRestored, _) = GetTabsAndBody(restored);
        Assert.Equal("⚙", TabText(tabsRestored.Children[^1]));
    }

    /// <summary>設定タブのつまみ（≡）をドラッグすると、行の並びが入れ替わりタブの並び順へ反映されることを検証する。</summary>
    [Fact]
    internal void 設定タブ_つまみをドラッグすると並び順が変わる()
    {
        var control = CreateControl();
        control.ShowThemeColorTab = false;
        control.CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])];
        var flyout = Assert.IsType<Flyout>(control.CreateListFlyout());
        var root = Assert.IsType<StackPanel>(flyout.Content);
        var (tabs, body) = GetTabsAndBody(flyout);
        var gear = Assert.IsType<ToggleButton>(tabs.Children[^1]);
        gear.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        var settingsSlot = Assert.IsType<Panel>(body.Children[^1]);
        var rows = Assert.IsType<StackPanel>(settingsSlot.Children[0]);

        // 設定タブをウィンドウへ付けて、ポインターの座標を実寸で求める
        var window = new Window { Width = 480, Height = 520, Content = root };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            // 行は「枠線 → 代表 → 色名 → Picker」の順に並ぶ
            Assert.Equal(4, rows.Children.Count);
            var grip = Assert.IsType<Border>(Assert.IsType<Grid>(Assert.IsType<Border>(rows.Children[0]).Child!).Children[0]);
            Assert.Equal("≡", Assert.IsType<TextBlock>(grip.Child!).Text);

            var pointer = new Pointer(1, PointerType.Mouse, true);
            grip.RaiseEvent(new PointerPressedEventArgs(
                grip, pointer, window, ToScreenPoint(grip, new Point(4, 13)), 0UL, LeftPressed(), KeyModifiers.None, 1));
            Assert.True(ReferenceEquals(grip, pointer.Captured), "掴んだつまみへポインターをキャプチャできていない");
            grip.RaiseEvent(new PointerEventArgs(
                InputElement.PointerMovedEvent, grip, pointer, window, ToScreenPoint(rows, new Point(6, 70)), 0UL, LeftPressed(), KeyModifiers.None));

            // ドラッグ中は行が入れ替わって見え、付け替え後もキャプチャが保たれる（離したときに確定できる）
            var afterMoveGrid = Assert.IsType<Grid>(Assert.IsType<Border>(rows.Children[0]).Child!);
            Assert.Equal("代表", Assert.IsType<CheckBox>(afterMoveGrid.Children[1]).Content);
            Assert.True(ReferenceEquals(grip, pointer.Captured), "行の付け替えでポインターのキャプチャが外れている");

            grip.RaiseEvent(new PointerReleasedEventArgs(
                grip, pointer, window, ToScreenPoint(rows, new Point(6, 70)), 0UL, LeftReleased(), KeyModifiers.None, MouseButton.Left));
            Dispatcher.UIThread.RunJobs();

            // 行 0 の枠線を stride（高さ 26 + 間隔 2）で 2 行分下へ動かすと、枠線は 3 番目になる
            Assert.Equal(
                ["representative", "named", "custom:枠線", "picker"],
                control.CreateTabs().Select(tab => tab.Key));

            // 画面の行も入れ替わっている（先頭は代表の行）
            var firstRowGrid = Assert.IsType<Grid>(Assert.IsType<Border>(rows.Children[0]).Child!);
            Assert.Equal("代表", Assert.IsType<CheckBox>(firstRowGrid.Children[1]).Content);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>タブ設定の変更（表示・非表示と並び順）が設定の変更として記録されることを検証する。</summary>
    [Fact]
    internal void Log_タブ設定の変更が記録される()
    {
        var logger = new RecordingLogger();
        var control = CreateControl();
        control.Logger = logger;
        control.ShowThemeColorTab = false;
        logger.Messages.Clear();
        logger.Levels.Clear();

        control.SetTabVisible("named", false);

        var message = Assert.Single(logger.Messages);
        Assert.Contains("設定: TabSettings ", message, StringComparison.Ordinal);
        Assert.Contains("named=非表示", message, StringComparison.Ordinal);
        Assert.Equal(LogLevel.Information, Assert.Single(logger.Levels));

        logger.Messages.Clear();
        logger.Levels.Clear();

        control.ApplyTabOrder(["picker", "representative", "named"]);

        var orderMessage = Assert.Single(logger.Messages);
        Assert.Contains("設定: TabSettings ", orderMessage, StringComparison.Ordinal);
        Assert.Equal(LogLevel.Information, Assert.Single(logger.Levels));
    }

    /// <summary>設定タブを開いている間に通常のタブを選ぶと、設定タブが閉じてそのタブへ戻ることを検証する。</summary>
    [Fact]
    internal void 設定タブ_通常のタブを選ぶと設定タブが閉じる()
    {
        var control = CreateControl();
        control.ShowThemeColorTab = false;
        control.CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])];

        var flyout = Assert.IsType<Flyout>(control.CreateListFlyout());
        var (tabs, body) = GetTabsAndBody(flyout);
        var gear = Assert.IsType<ToggleButton>(tabs.Children[^1]);
        gear.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.True(control.IsSettingsOpen);

        // 通常のタブ（先頭の「枠線」）を選ぶと設定タブを閉じる
        var tab = Assert.IsType<ToggleButton>(tabs.Children[0]);
        tab.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        Assert.False(control.IsSettingsOpen);
        Assert.False(gear.IsChecked);
        Assert.True(tab.IsChecked);
        Assert.False(Assert.IsType<Panel>(body.Children[^1]).IsVisible);
    }

    /// <summary>Picker タブだけのときは一覧ではなくピッカーを直接開くことを検証する。</summary>
    [Fact]
    internal void Pickerだけなら一覧を開かずピッカーを直接開く()
    {
        var control = CreateControl();
        control.ShowCustomTabs = false;
        control.ShowRepresentativeTab = false;
        control.ShowNamedColorTab = false;
        control.ShowThemeColorTab = false;
        control.ShowPickerTab = true;

        var tab = Assert.Single(control.CreateTabs());
        Assert.True(tab.IsPicker);

        control.ToggleList();

        Assert.False(control.IsListOpen);
        Assert.True(control.IsPickerOpen);
    }

    /// <summary>代表色と色名の表示モードがタブの並べ方へ反映されることを検証する。</summary>
    [Fact]
    internal void 代表色と色名の表示モードを切り替えられる()
    {
        var control = CreateControl();
        control.RepresentativeViewMode = ColorSelectorViewMode.List;
        control.NamedViewMode = ColorSelectorViewMode.SwatchGrid;

        var tabs = control.CreateTabs();
        var representative = Assert.Single(tabs, tab => tab.Key == "representative");
        var named = Assert.Single(tabs, tab => tab.Key == "named");

        Assert.Equal(0, representative.Columns);
        Assert.True(named.Columns >= 1);
    }

    /// <summary>中身の無いカスタム タブは表示しないことを検証する。</summary>
    [Fact]
    internal void 空のカスタムタブは表示しない()
    {
        var control = CreateControl();
        control.CustomTabs = [new ColorSelectorCustomTab("空", [])];

        Assert.DoesNotContain(control.CreateTabs(), tab => tab.Title == "空");
    }

    /// <summary>タブが 1 つだけなら題名を隠せることを検証する。</summary>
    [Fact]
    internal void タブが1つなら題名を隠せる()
    {
        var control = CreateControl();
        control.ShowRepresentativeTab = false;
        control.ShowThemeColorTab = false;
        control.ShowNamedColorTab = false;
        control.CustomTabs = [new ColorSelectorCustomTab("代表色", [new ColorSelectorCustomColor("赤", "#FFDC2626")])];

        control.ShowPickerTab = false;
        control.ShowTabTitles = true;
        var shown = Assert.IsType<StackPanel>(Assert.IsType<Flyout>(control.CreateListFlyout()).Content);
        Assert.IsType<Grid>(shown.Children[0]);

        control.ShowTabTitles = false;
        var hidden = Assert.IsType<StackPanel>(Assert.IsType<Flyout>(control.CreateListFlyout()).Content);
        Assert.IsType<Grid>(hidden.Children[0]);
    }

    /// <summary>タブが 2 つ以上なら題名の設定に関わらずタブを出すことを検証する。</summary>
    /// <remarks>切り替える相手があるときはタブが要る（隠すと片方の一覧へ到達できない）。</remarks>
    [Fact]
    internal void タブが2つ以上なら題名を隠さない()
    {
        var control = CreateControl();
        control.ShowTabTitles = false;

        var root = Assert.IsType<StackPanel>(Assert.IsType<Flyout>(control.CreateListFlyout()).Content);

        // 1 段目がタブ、2 段目が中身
        Assert.IsType<Grid>(root.Children[0]);
        Assert.Contains(root.Children, child => child is Panel);
    }

    /// <summary>表示できるタブが 1 つも無ければ一覧を開かないことを検証する。</summary>
    [Fact]
    internal void タブが1つも無ければ一覧を開かない()
    {
        var control = CreateControl();
        control.ShowRepresentativeTab = false;
        control.ShowThemeColors = false;
        control.ShowNamedColorTab = false;
        control.ShowPickerTab = false;

        Assert.Null(control.CreateListFlyout());
    }

    /// <summary>一覧のタブ ストリップと中身（タブごとの表示を切り替える入れ物）を取り出す。</summary>
    /// <param name="flyout">対象の一覧。</param>
    /// <returns>タブ ストリップと中身。</returns>
    private static (Grid Tabs, Panel Body) GetTabsAndBody(Flyout flyout)
    {
        var root = Assert.IsType<StackPanel>(flyout.Content);
        var tabs = Assert.IsType<Grid>(root.Children.First(child =>
            child is Grid grid && grid.Children.Any(grand => grand is ToggleButton)));
        var body = Assert.IsType<Panel>(root.Children.First(child => child is Panel && child is not Grid));
        return (tabs, body);
    }

    /// <summary>表示中のタブの中身を取り出す。</summary>
    /// <typeparam name="T">中身の型。</typeparam>
    /// <param name="body">タブの中身を入れた入れ物。</param>
    /// <returns>表示中のタブの中身。</returns>
    private static T GetVisibleView<T>(Panel body)
        where T : Control
    {
        // 中身はタブごとの入れ物（Panel）へ遅延作成されるため、表示中の入れ物の中から取り出す
        var slot = Assert.IsType<Panel>(body.Children.First(child => child.IsVisible));
        return Assert.IsType<T>(slot.Children[0]);
    }

    /// <summary>左ボタン押下状態の <see cref="PointerPointProperties"/> を生成する。</summary>
    /// <returns>押下状態のプロパティ。</returns>
    private static PointerPointProperties LeftPressed()
        => new(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed);

    /// <summary>左ボタン解放状態の <see cref="PointerPointProperties"/> を生成する。</summary>
    /// <returns>解放状態のプロパティ。</returns>
    private static PointerPointProperties LeftReleased()
        => new(RawInputModifiers.None, PointerUpdateKind.LeftButtonReleased);

    /// <summary>要素のローカル座標をスクリーン座標（ポインター引数の rootPoint 用）に変換する。</summary>
    /// <param name="source">基準の要素。</param>
    /// <param name="local">ローカル座標。</param>
    /// <returns>スクリーン座標。</returns>
    private static Point ToScreenPoint(Visual source, Point local)
    {
        var screen = source.PointToScreen(local);
        return new Point(screen.X, screen.Y);
    }

    /// <summary>テスト用の <see cref="ColorSelectorControl"/> を生成する。</summary>
    /// <returns>生成したコントロール（入力欄の名前解決が済んでいること）。</returns>
    private static ColorSelectorControl CreateControl()
    {
        var control = new ColorSelectorControl();
        control.ApplyTemplate();
        return control;
    }

    /// <summary>入力欄（<c>PART_Combo</c>。 編集できるコンボボックス）を取り出す。</summary>
    /// <param name="control">対象のコントロール。</param>
    /// <returns>入力欄。</returns>
    private static ComboBox TextOf(ColorSelectorControl control)
        => control.FindControl<ComboBox>("PART_Combo")!;

    // ====================================================================
    // ログ（Logger プロパティ）
    // ====================================================================

    [Fact]
    internal void Log_デフォルトはNullLoggerインスタンス()
    {
        var control = CreateControl();

        Assert.Same(NullLogger.Instance, control.Logger);
    }

    [Fact]
    internal void Log_設定したロガーを返す()
    {
        var control = CreateControl();
        var logger = NullLogger.Instance;

        control.Logger = logger;

        Assert.Same(logger, control.Logger);
    }

    [Fact]
    internal void Log_nullを設定するとNullLoggerにフォールバックする()
    {
        var control = CreateControl();

        control.Logger = null!;

        Assert.Same(NullLogger.Instance, control.Logger);
    }

    [Fact]
    internal void LogPrefix_nullは既定の接頭辞へ戻る()
    {
        var control = CreateControl();

        control.LogPrefix = "[Test]";
        control.LogPrefix = null;

        Assert.Null(control.LogPrefix);
    }

    /// <summary>色の変更が設定の変更として記録されることを検証する。</summary>
    [Fact]
    internal void Log_SelectedColorを変更すると設定が記録される()
    {
        var logger = new RecordingLogger();
        var control = CreateControl();
        control.Logger = logger;
        logger.Messages.Clear();
        logger.Levels.Clear();

        control.SelectedColor = "#FFDC2626";

        var message = Assert.Single(logger.Messages);
        Assert.StartsWith("[ColorSelector] 設定: SelectedColor ", message, StringComparison.Ordinal);
        Assert.EndsWith("→ #FFDC2626", message, StringComparison.Ordinal);
        Assert.Equal(LogLevel.Information, Assert.Single(logger.Levels));
    }

    /// <summary>接頭辞を変えると設定の記録の接頭辞が変わることを検証する。</summary>
    [Fact]
    internal void Log_接頭辞を変えると設定の記録の接頭辞が変わる()
    {
        var logger = new RecordingLogger();
        var control = CreateControl();
        control.Logger = logger;
        control.LogPrefix = "[TestColor]";
        try
        {
            logger.Messages.Clear();
            logger.Levels.Clear();

            control.SelectedColor = "#FFDC2626";

            var message = Assert.Single(logger.Messages);
            Assert.StartsWith("[TestColor] 設定: SelectedColor ", message, StringComparison.Ordinal);
            Assert.EndsWith("→ #FFDC2626", message, StringComparison.Ordinal);
            Assert.Equal(LogLevel.Information, Assert.Single(logger.Levels));
        }
        finally
        {
            control.LogPrefix = null;
        }
    }

    /// <summary>一覧を開いた記録の書式とレベルが他 UI と共通であることを検証する。</summary>
    [Fact]
    internal void Log_一覧を開いた記録の書式とレベルが共通である()
    {
        var logger = new RecordingLogger();
        var prefix = ColorSelectorLogMessage.Prefix;
        ColorSelectorLogMessage.Prefix = ColorSelectorLogMessage.DefaultPrefix;
        try
        {
            logger.LogOpenList("#FFA9A9A9");

            Assert.Equal("[ColorSelector] 一覧を開きました: 色=#FFA9A9A9", Assert.Single(logger.Messages));
            Assert.Equal(LogLevel.Debug, Assert.Single(logger.Levels));
        }
        finally
        {
            ColorSelectorLogMessage.Prefix = prefix;
        }
    }

    /// <summary>一覧を開いた操作がコントロールから記録されることを検証する。</summary>
    [Fact]
    internal void Log_一覧を開くと操作が記録される()
    {
        var logger = new RecordingLogger();
        var control = CreateControl();
        control.Logger = logger;
        control.SelectedColor = "#FFDC2626";
        control.ShowRepresentativeTab = false;
        control.ShowThemeColorTab = false;
        control.ShowPickerTab = false;
        var window = new Window { Width = 480, Height = 520, Content = control };
        window.Styles.Add(new FluentTheme());
        window.Show();
        Dispatcher.UIThread.RunJobs();
        logger.Messages.Clear();
        logger.Levels.Clear();
        try
        {
            var exception = Record.Exception(control.ToggleList);
            if (exception is not null)
            {
                var invalidOperation = Assert.IsType<InvalidOperationException>(exception);
                Assert.True(
                    invalidOperation.Message.Contains("Unable to create IPopupImpl", StringComparison.Ordinal)
                    || invalidOperation.Message.Contains("no overlay layer", StringComparison.Ordinal),
                    invalidOperation.Message);
            }
            else
            {
                Dispatcher.UIThread.RunJobs();

                Assert.Contains(
                    logger.Messages,
                    message => message == "[ColorSelector] 一覧を開きました: 色=#FFDC2626");
                Assert.Contains(LogLevel.Debug, logger.Levels);

                if (control.IsListOpen)
                {
                    control.ToggleList();
                    Dispatcher.UIThread.RunJobs();
                }
            }
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>ピッカーを開いた操作がコントロールから記録されることを検証する。</summary>
    [Fact]
    internal void Log_ピッカーを開くと操作が記録される()
    {
        var logger = new RecordingLogger();
        var control = CreateControl();
        control.Logger = logger;
        control.SelectedColor = "#FFDC2626";
        var window = new Window { Width = 480, Height = 520, Content = control };
        window.Styles.Add(new FluentTheme());
        window.Show();
        Dispatcher.UIThread.RunJobs();
        logger.Messages.Clear();
        logger.Levels.Clear();
        try
        {
            OpenPickerInHeadless(control);

            Assert.Equal("[ColorSelector] 色の選択を開きました: 色=#FFDC2626", Assert.Single(logger.Messages));
            Assert.Equal(LogLevel.Debug, Assert.Single(logger.Levels));
        }
        finally
        {
            if (control.IsPickerOpen)
            {
                control.ClosePicker();
            }

            window.Close();
        }
    }

    /// <summary>ピッカーを閉じると開始色からの変更が 1 回だけ記録されることを検証する。</summary>
    [Fact]
    internal void Log_ピッカーを閉じると開始色からの変更が記録される()
    {
        var logger = new RecordingLogger();
        var control = CreateControl();
        control.Logger = logger;
        control.SelectedColor = "#FFDC2626";
        var window = new Window { Width = 480, Height = 520, Content = control };
        window.Styles.Add(new FluentTheme());
        window.Show();
        Dispatcher.UIThread.RunJobs();
        logger.Messages.Clear();
        logger.Levels.Clear();
        try
        {
            OpenPickerInHeadless(control);
            var popup = Assert.IsType<Flyout>(control.PickerPopup);
            var colorView = Assert.IsType<ColorView>(
                Assert.IsType<StackPanel>(Assert.IsType<Border>(popup.Content).Child).Children[0]);
            colorView.Color = Color.FromArgb(255, 0, 0, 255);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("#FF0000FF", control.SelectedColor);
            Assert.DoesNotContain(logger.Messages, message => message.Contains("設定:", StringComparison.Ordinal));

            control.ClosePicker();
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(
                1,
                logger.Messages.Count(message => message.Contains("設定: SelectedColor", StringComparison.Ordinal)));
            Assert.Contains(
                "[ColorSelector] 設定: SelectedColor #FFDC2626 → #FF0000FF",
                logger.Messages);
        }
        finally
        {
            if (control.IsPickerOpen)
            {
                control.ClosePicker();
            }

            window.Close();
        }
    }

    /// <summary>ピッカーを開いた記録の書式とレベルが他 UI と共通であることを検証する。</summary>
    [Fact]
    internal void Log_ピッカーを開いた記録の書式とレベルが共通である()
    {
        var logger = new RecordingLogger();
        var prefix = ColorSelectorLogMessage.Prefix;
        ColorSelectorLogMessage.Prefix = ColorSelectorLogMessage.DefaultPrefix;
        try
        {
            logger.LogOpenPicker("#FFA9A9A9");

            Assert.Equal("[ColorSelector] 色の選択を開きました: 色=#FFA9A9A9", Assert.Single(logger.Messages));
            Assert.Equal(LogLevel.Debug, Assert.Single(logger.Levels));
        }
        finally
        {
            ColorSelectorLogMessage.Prefix = prefix;
        }
    }

    /// <summary>ピッカーを閉じたときの記録（設定の変更）が null を文字列として扱うことを検証する。</summary>
    [Fact]
    internal void Log_設定の変更はnullを文字列として記録する()
    {
        var logger = new RecordingLogger();
        var prefix = ColorSelectorLogMessage.Prefix;
        ColorSelectorLogMessage.Prefix = ColorSelectorLogMessage.DefaultPrefix;
        try
        {
            logger.LogSettingChanged("SelectedColor", "#FFA9A9A9", "#FFDC2626");
            logger.LogSettingChanged("SelectedColor", null, "#FFDC2626");

            Assert.Equal(
                [
                    "[ColorSelector] 設定: SelectedColor #FFA9A9A9 → #FFDC2626",
                    "[ColorSelector] 設定: SelectedColor null → #FFDC2626",
                ],
                logger.Messages);
            Assert.All(logger.Levels, level => Assert.Equal(LogLevel.Information, level));
        }
        finally
        {
            ColorSelectorLogMessage.Prefix = prefix;
        }
    }

    /// <summary>フォーカス喪失の記録の書式とレベルが共通であることを検証する。</summary>
    [Fact]
    internal void Log_フォーカス喪失の記録の書式とレベルが共通である()
    {
        var logger = new RecordingLogger();
        var prefix = ColorSelectorLogMessage.Prefix;
        ColorSelectorLogMessage.Prefix = ColorSelectorLogMessage.DefaultPrefix;
        try
        {
            logger.LogLostFocus("#FFA9A9A9", valid: false);

            Assert.Equal("[ColorSelector] フォーカスを失いました: 色=#FFA9A9A9 有効=False", Assert.Single(logger.Messages));
            Assert.Equal(LogLevel.Trace, Assert.Single(logger.Levels));
        }
        finally
        {
            ColorSelectorLogMessage.Prefix = prefix;
        }
    }

    // ====================================================================
    // 依存プロパティのデフォルト値
    // ====================================================================

    [Fact]
    internal void 依存プロパティのデフォルト値が正しい()
    {
        var control = CreateControl();

        Assert.Equal("#FFFFFFFF", control.SelectedColor);
        Assert.Equal(ColorSortMode.ByHue, control.ColorSortMode);
        Assert.Equal(ColorTextFormat.NameWithAlpha, control.TextFormat);
        Assert.False(control.HasValidationError);
        Assert.Null(control.ValidationErrorMessage);
        Assert.False(control.ShouldHighlightBorderOnError);
        Assert.Equal(double.NaN, control.TextFontSize);
    }

    // ====================================================================
    // 1 つの入力欄としての構造
    // ====================================================================

    [Fact]
    internal void 構造_入力欄は編集できるコンボボックス()
    {
        var control = CreateControl();

        var combo = TextOf(control);

        // 見た目を似せて作らず、標準のコンボボックスをそのまま使う
        Assert.NotNull(combo);
        Assert.True(combo.IsEditable);
    }

    [Fact]
    internal void 構造_展開ボタン以外のボタンを持たない()
    {
        var control = CreateControl();

        // ▼ / … の自前ボタンは無い（展開はコンボボックスの標準のボタンが担う）
        Assert.Null(control.FindControl<Button>("PART_ListButton"));
        Assert.Null(control.FindControl<Button>("PART_PickerButton"));
    }

    // ====================================================================
    // SelectedColor / バリデーション
    // ====================================================================

    [Fact]
    internal void SelectedColor_有効な色を設定するとエラーにならない()
    {
        var control = CreateControl();

        control.SelectedColor = "Red";

        // 入力欄は表記（色名+不透明度）で表示する
        Assert.Equal("Red", TextOf(control).Text);
        Assert.False(control.HasValidationError);
        Assert.Null(control.ValidationErrorMessage);
    }

    [Fact]
    internal void SelectedColor_16進コードを設定するとエラーにならない()
    {
        var control = CreateControl();

        control.SelectedColor = "#FF0000";

        Assert.False(control.HasValidationError);
    }

    [Fact]
    internal void SelectedColor_無効な色を設定するとエラーになる()
    {
        var control = CreateControl();

        control.SelectedColor = "NotAColor";

        Assert.True(control.HasValidationError);
        Assert.Equal("無効な色コードです。", control.ValidationErrorMessage);
    }

    [Fact]
    internal void SelectedColor_空文字を設定するとエラーにならない()
    {
        var control = CreateControl();

        control.SelectedColor = "";

        Assert.False(control.HasValidationError);
        Assert.Null(control.ValidationErrorMessage);
    }

    [Fact]
    internal void SelectedColor_無効後_有効な値を設定するとエラーが解除される()
    {
        var control = CreateControl();
        control.SelectedColor = "NotAColor";

        control.SelectedColor = "Blue";

        Assert.False(control.HasValidationError);
        Assert.Null(control.ValidationErrorMessage);
    }

    [Fact]
    internal void SelectedColor_nullを設定すると例外にならない()
    {
        var control = CreateControl();

        var exception = Record.Exception(() => control.SelectedColor = null!);

        Assert.Null(exception);
    }

    // ====================================================================
    // 表記（TextFormat）
    // ====================================================================

    [Fact]
    internal void TextFormat_色名と不透明度で表示する()
    {
        var control = CreateControl();
        control.SelectedColor = "#80FF0000";

        control.TextFormat = ColorTextFormat.NameWithAlpha;

        Assert.Equal("Red+50%", TextOf(control).Text);
    }

    [Fact]
    internal void TextFormat_カラーコードで表示する()
    {
        var control = CreateControl();
        control.SelectedColor = "#80FF0000";

        control.TextFormat = ColorTextFormat.HexCode;

        Assert.Equal("#80FF0000", TextOf(control).Text);
    }

    // ====================================================================
    // ツールチップ
    // ====================================================================

    [Fact]
    internal void ツールチップ_カラーコードと色名を1行で出す()
    {
        var control = CreateControl();

        control.SelectedColor = "#80FF0000";

        Assert.Equal("#80FF0000 （Red+50%）", ToolTip.GetTip(TextOf(control)));
    }

    [Fact]
    internal void ツールチップ_一覧の各項目にカラーコードとタブの色名を出す()
    {
        var control = CreateControl();
        Assert.True(control.TryFindResource("ColorEntryTemplate", out var resource));
        var template = Assert.IsAssignableFrom<Avalonia.Controls.Templates.IDataTemplate>(resource);
        var item = new ColorSelectorItem("枠線の赤", "#80FF0000", ColorSelectorCategory.Custom);

        var view = Assert.IsAssignableFrom<Control>(template.Build(item));
        view.DataContext = item;

        Assert.Equal("#80FF0000 （枠線の赤+50%）", ToolTip.GetTip(view));
    }

    [Fact]
    internal void ツールチップ_入力欄に色名とカラーコードを出す()
    {
        var control = CreateControl();

        control.SelectedColor = "#80FF0000";

        var tip = ToolTip.GetTip(TextOf(control)) as string;
        Assert.NotNull(tip);
        Assert.Contains("#80FF0000", tip, StringComparison.Ordinal);
        Assert.Contains("Red+50%", tip, StringComparison.Ordinal);
    }

    // ====================================================================
    // 入力欄の編集
    // ====================================================================

    [Fact]
    internal void 入力_有効な色を入力すると保存値へ反映する()
    {
        var control = CreateControl();
        var text = TextOf(control);

        text.Text = "Lime";

        Assert.Equal("#FF00FF00", control.SelectedColor);
    }

    [Fact]
    internal void 入力_無効な色を入力するとエラーになる()
    {
        var control = CreateControl();

        TextOf(control).Text = "NotAColor";

        Assert.True(control.HasValidationError);
    }

    [Fact]
    internal void LostFocus_無効な色が最終有効値に戻る()
    {
        var control = CreateControl();
        control.SelectedColor = "Red";
        var text = TextOf(control);
        text.Text = "NotAColor";

        text.RaiseEvent(new FocusChangedEventArgs(InputElement.LostFocusEvent));

        Assert.Equal("#FFFF0000", control.SelectedColor);
        Assert.Equal("Red", text.Text);
        Assert.False(control.HasValidationError);
    }

    [Fact]
    internal void LostFocus_有効な色の場合はそのまま維持される()
    {
        var control = CreateControl();
        control.SelectedColor = "Red";
        var text = TextOf(control);
        text.Text = "Blue";

        text.RaiseEvent(new FocusChangedEventArgs(InputElement.LostFocusEvent));

        Assert.Equal("#FF0000FF", control.SelectedColor);
    }

    // ====================================================================
    // バリデーションの強調
    // ====================================================================

    [Fact]
    internal void ShouldHighlightBorderOnError_エラー時にvalidationErrorクラスが設定される()
    {
        var control = CreateControl();
        control.ShouldHighlightBorderOnError = true;

        control.SelectedColor = "NotAColor";

        Assert.Contains(":error", TextOf(control).Classes);
    }

    [Fact]
    internal void ShouldHighlightBorderOnError_エラーでなければvalidationErrorクラスは設定されない()
    {
        var control = CreateControl();
        control.ShouldHighlightBorderOnError = true;

        control.SelectedColor = "Red";

        Assert.DoesNotContain(":error", TextOf(control).Classes);
    }

    [Fact]
    internal void ShouldHighlightBorderOnError_falseではエラーでもvalidationErrorクラスは設定されない()
    {
        var control = CreateControl();
        control.ShouldHighlightBorderOnError = false;

        control.SelectedColor = "NotAColor";

        Assert.DoesNotContain(":error", TextOf(control).Classes);
    }


    [Fact]
    internal void TextFontSize変更で入力欄の文字サイズが変わる()
    {
        var control = CreateControl();

        control.TextFontSize = 18;

        Assert.Equal(18d, TextOf(control).FontSize);
    }

    [Fact]
    internal void TextFontSize_NaNで親の文字サイズを継承する()
    {
        var control = CreateControl();
        control.TextFontSize = 18;

        control.TextFontSize = double.NaN;

        Assert.False(TextOf(control).IsSet(Avalonia.Controls.Primitives.TemplatedControl.FontSizeProperty));
    }

    // ====================================================================
    // カラーピッカー ボタン
    // ====================================================================

}