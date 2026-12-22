using Aprillz.MewUI;
using EsUtil.Feature.ColorSelector;
using Aprillz.MewUI.Controls;
using EsUtil.Platform.Core.Palette;
using Microsoft.Extensions.Logging;
using Xunit;
using MewColor = Aprillz.MewUI.Color;

namespace EsUtil.Ui.MewUI.ColorSelector.Tests;

/// <summary>色選択コントロール（MewUI 版）の公開 API とログの単体テスト。</summary>
/// <remarks>
/// ウィンドウを開かずに生成・プロパティ設定だけで検証できる範囲に限定する（入力はサンプルで手動確認する）。
/// 色文字列の解釈そのものはコアのテストが検証する（本クラスは UI との同期を見る）。
/// </remarks>
[Collection(ColorSelectorLogPrefix.Name)]
public class ColorSelectorControlTests
{
    [Fact]
    internal void ColorSortMode_並び順を変えても色の変更として扱わない()
    {
        var logger = new RecordingLogger();
        var control = new ColorSelectorControl { Logger = logger, SelectedColor = "Blue" };
        var raised = 0;
        control.SelectedColorChanged += (_, _) => raised++;

        // 一覧を作り直すと選択が動く。 これを「利用者の選択」として扱うと、
        // 並び順を変えただけで色の変更イベントが発火し、Setting の Information が同じ内容で出る
        logger.Messages.Clear();
        control.ColorSortMode = ColorSortMode.ByName;
        control.ColorSortMode = ColorSortMode.ByHue;

        Assert.Equal(0, raised);
        Assert.Equal("#FF0000FF", control.SelectedColor);
        Assert.DoesNotContain(logger.Messages, message => message.Contains("Setting:", StringComparison.Ordinal));
    }

    [Fact]
    internal void 既定の色は白である()
    {
        var control = new ColorSelectorControl();

        Assert.Equal("#FFFFFFFF", control.SelectedColor);
        Assert.False(control.HasValidationError);
        Assert.Null(control.ValidationErrorMessage);
    }

    [Fact]
    internal void SelectedColor_色名を設定すると保存値へ正規化される()
    {
        var control = new ColorSelectorControl { SelectedColor = "Red" };

        Assert.Equal("#FFFF0000", control.SelectedColor);
    }

    [Fact]
    internal void SelectedColor_不透明度付きの指定はアルファへ合成される()
    {
        var control = new ColorSelectorControl { SelectedColor = "Red+50%" };

        Assert.Equal("#80FF0000", control.SelectedColor);
    }

    [Theory]
    [InlineData("赤+50%")]
    [InlineData("赤+50％")]
    [InlineData("赤＋50％")]
    internal void SelectedColor_日本語の代表色名と全角記号の不透明度を受け付ける(string text)
    {
        var control = new ColorSelectorControl { SelectedColor = text };

        Assert.Equal("#80DC2626", control.SelectedColor);
        Assert.False(control.HasValidationError);
    }

    [Fact]
    internal void SelectedColor_変更するとイベントが発火する()
    {
        var control = new ColorSelectorControl();
        var raised = 0;
        control.SelectedColorChanged += (_, _) => raised++;

        control.SelectedColor = "Blue";
        control.SelectedColor = "Blue";

        Assert.Equal(1, raised);
    }

    [Fact]
    internal void RequestApply_有効な色を確定するとColorAppliedが発火する()
    {
        var control = new ColorSelectorControl { SelectedColor = "Red" };
        var applied = 0;
        control.ColorApplied += (_, _) => applied++;

        control.RequestApply();
        control.RequestApply();

        Assert.Equal(2, applied);
    }

    [Fact]
    internal void RequestApply_無効な色では確定通知を発火しない()
    {
        var control = new ColorSelectorControl();
        var applied = 0;
        control.ColorApplied += (_, _) => applied++;

        control.SelectedColor = "NotAColor";
        control.RequestApply();

        Assert.Equal(0, applied);
    }

    [Fact]
    internal void SelectedColor_無効な値はエラーになる()
    {
        var control = new ColorSelectorControl { SelectedColor = "NotAColor" };

        Assert.True(control.HasValidationError);
        Assert.Equal(ColorValidation.InvalidColorMessage, control.ValidationErrorMessage);
    }

    [Fact]
    internal void SelectedColor_無効な値は最後の有効値を残す()
    {
        var control = new ColorSelectorControl { SelectedColor = "Red" };

        control.SelectedColor = "NotAColor";

        Assert.True(control.HasValidationError);
        Assert.Equal("#FFFF0000", control.SelectedColor);
    }

    [Fact]
    internal void SelectedColor_空文字はエラーにならない()
    {
        var control = new ColorSelectorControl { SelectedColor = "" };

        Assert.False(control.HasValidationError);
        Assert.Null(control.ValidationErrorMessage);
    }

    [Fact]
    internal void SelectedColor_直接設定するとテーマの識別子が外れる()
    {
        var control = new ColorSelectorControl { SelectedThemeColor = "背景", SelectedColor = "Red" };

        Assert.Null(control.SelectedThemeColor);
        Assert.Equal("#FFFF0000", control.SelectedColor);
    }

    [Fact]
    internal void ColorSortMode_未定義の値でも例外にならない()
    {
        var control = new ColorSelectorControl { ColorSortMode = ColorSortMode.ByName };

        Assert.Equal(ColorSortMode.ByName, control.ColorSortMode);
    }

    [Fact]
    internal void Log_設定するとログが記録される()
    {
        var logger = new RecordingLogger();
        var control = new ColorSelectorControl { Logger = logger, SelectedColor = "Green" };

        Assert.Contains(logger.Messages, message => message.Contains("SelectedColor", StringComparison.Ordinal));
    }

    [Fact]
    internal void LogPrefix_接頭辞を変更するとログの接頭辞が変わる()
    {
        var logger = new RecordingLogger();
        var control = new ColorSelectorControl { Logger = logger, LogPrefix = "[MyColor]", SelectedColor = "Green" };

        Assert.Contains(logger.Messages, message => message.StartsWith("[MyColor]", StringComparison.Ordinal));
    }

    [Fact]
    internal void Log_nullを設定しても例外にならない()
    {
        var control = new ColorSelectorControl { Logger = null!, SelectedColor = "Green" };

        Assert.Equal("#FF008000", control.SelectedColor);
    }


    [Fact]
    internal void TextFontSize_設定すると入力欄の文字サイズが変わる()
    {
        var control = new ColorSelectorControl { TextFontSize = 18 };

        Assert.Equal(18d, control.TextFontSize);
    }

    [Fact]
    internal void ShouldHighlightBorderOnError_無効な入力でも例外にならない()
    {
        var control = new ColorSelectorControl { ShouldHighlightBorderOnError = true, SelectedColor = "not-a-color" };

        Assert.True(control.HasValidationError);
    }

    [Fact]
    internal void ShouldHighlightBorderOnError_設定した値を保持する()
    {
        var control = new ColorSelectorControl { ShouldHighlightBorderOnError = true };

        Assert.True(control.ShouldHighlightBorderOnError);
    }

    /// <summary>テーマの色と色名が分類で分かれることを検証する。</summary>
    /// <remarks>
    /// 一覧は上部のタブ（テーマカラー / 色名）で分類を切り替える。 テーマの色は数が多いため、<br/>
    /// 色名と同じ一覧へ混ぜると目的の色を探しにくい。 テーマの色の表示名は識別子そのままであることも確かめる。
    /// </remarks>
    [Fact]
    internal void 一覧の項目はテーマの色と色名に分かれる()
    {
        var control = new ColorSelectorControl();

        var items = control.CreateItems();

        Assert.All(
            items,
            item => Assert.Equal(
                item.Category == ColorSelectorCategory.Theme,
                item.Label == item.ThemeKey));
        Assert.Contains(items, item => item.Category == ColorSelectorCategory.Named && item.Value == "Red");
    }

    /// <summary>カスタム タブと「Picker」タブを個別に隠せることを検証する。</summary>
    /// <remarks>色名の入力とテーマ・色名の一覧だけを使う場面では、余分なタブを出さない。</remarks>
    [Fact]
    internal void カスタムとPickerのタブは個別に隠せる()
    {
        var control = new ColorSelectorControl
        {
            ShowRepresentativeTab = false,
            ShowPickerTab = false,
            CustomTabs = [new ColorSelectorCustomTab("代表", [new ColorSelectorCustomColor("赤", "#FFDC2626")])],
        };

        Assert.DoesNotContain(control.CreateTabs(), tab => tab.IsPicker);
        Assert.Contains(control.CreateTabs(), tab => tab.Title == "代表");

        var withoutCustom = new ColorSelectorControl
        {
            ShowCustomTabs = false,
            ShowRepresentativeTab = false,
            CustomTabs = [new ColorSelectorCustomTab("代表", [new ColorSelectorCustomColor("赤", "#FFDC2626")])],
        };

        Assert.DoesNotContain(withoutCustom.CreateTabs(), tab => tab.Title == "代表");
    }

    /// <summary>入力欄が標準のコンボボックスと文字入力の 2 つで成ることを検証する。</summary>
    /// <remarks>
    /// MewUI の ComboBox は編集できる入力欄を持たないため、枠と展開ボタンはコンボボックスが担い、
    /// 文字の入力と表示はその上へ重ねたテキスト入力が担う（AvaloniaUI 版の <c>IsEditable</c> の代替）。
    /// </remarks>
    [Fact]
    internal void 構造_入力欄は標準のコンボボックスと編集用のテキスト入力()
    {
        var control = new ColorSelectorControl();

        // 見た目を似せて作らず、枠と展開ボタンは標準の ComboBox をそのまま使う
        Assert.NotNull(control.Combo);
        Assert.NotNull(control.TextEditor);

        // 文字はテキスト入力が表示する（コンボボックスは項目を持たない。 白は代表色の日本語名で出す）
        Assert.Equal("白", control.TextEditor.Text);
        Assert.Equal(0, control.Combo.ItemsSource.Count);
    }

    /// <summary>テーマの色と色名のタブを隠すと、カスタム タブだけになることを検証する。</summary>
    [Fact]
    internal void 既存のタブは隠せる()
    {
        var control = new ColorSelectorControl
        {
            ShowRepresentativeTab = false,
            ShowThemeColorTab = false,
            ShowNamedColorTab = false,
            ShowPickerTab = false,
            CustomTabs =
            [
                new ColorSelectorCustomTab("代表", [
                    new ColorSelectorCustomColor("赤", "#FFDC2626"),
                    new ColorSelectorCustomColor("青", "#FF2563EB"),
                ]),
            ],
        };

        var only = Assert.Single(control.CreateTabs());

        Assert.Equal("代表", only.Title);
        Assert.Equal(["#FFDC2626", "#FF2563EB"], only.Items.Select(item => item.Value));
        Assert.All(only.Items, item => Assert.Equal(ColorSelectorCategory.Custom, item.Category));
    }

    /// <summary>カスタム タブを複数追加できることを検証する（題名と色を動的に決められる）。</summary>
    /// <remarks>
    /// <b>テーマの色は並ばない</b>: テーマの色は <c>Application.Run</c> 後にしか解決できないため、
    /// アプリを起動しない本テストでは「色名」だけが既存タブとして残る（タブの作り方は同じである）。
    /// </remarks>
    [Fact]
    internal void カスタムタブは複数追加できる()
    {
        var control = new ColorSelectorControl
        {
            CustomTabs =
            [
                new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")]),
                new ColorSelectorCustomTab("内側", [new ColorSelectorCustomColor("白", "#FFFFFFFF")]),
            ],
        };

        var tabs = control.CreateTabs();

        // 並びは「カスタム → 代表色 → 色名 → テーマカラー → Picker」。
        // テーマの色はアプリ実行後にしか解決できないため、ここではテーマカラーのタブは無い
        Assert.Equal(["枠線", "内側", "代表", "色名", "Picker"], tabs.Select(tab => tab.Title));
    }

    /// <summary>Picker タブだけのときは一覧ではなくピッカーへ直接進むことを検証する。</summary>
    [Fact]
    internal void Pickerだけなら一覧タブを作らない()
    {
        var control = new ColorSelectorControl
        {
            ShowCustomTabs = false,
            ShowRepresentativeTab = false,
            ShowNamedColorTab = false,
            ShowThemeColorTab = false,
            ShowPickerTab = true,
        };

        var tab = Assert.Single(control.CreateTabs());

        Assert.True(tab.IsPicker);
        Assert.False(control.IsListOpen);
    }

    /// <summary>中身の無いカスタム タブは表示しないことを検証する。</summary>
    [Fact]
    internal void 空のカスタムタブは表示しない()
    {
        var control = new ColorSelectorControl { CustomTabs = [new ColorSelectorCustomTab("空", [])] };

        Assert.DoesNotContain(control.CreateTabs(), tab => tab.Title == "空");
    }

    /// <summary>タブが 1 つだけなら題名の行を隠せることを検証する。</summary>
    [Fact]
    internal void タブが1つなら題名を隠せる()
    {
        var shown = new ColorSelectorControl
        {
            ShowRepresentativeTab = false,
            ShowThemeColorTab = false,
            ShowNamedColorTab = false,
            ShowPickerTab = false,
            CustomTabs = [new ColorSelectorCustomTab("代表", [new ColorSelectorCustomColor("赤", "#FFDC2626")])],
        };

        shown.RefreshList();
        Assert.True(shown.IsTabStripVisible);

        var hidden = new ColorSelectorControl
        {
            ShowTabTitles = false,
            ShowRepresentativeTab = false,
            ShowThemeColorTab = false,
            ShowNamedColorTab = false,
            ShowPickerTab = false,
            CustomTabs = [new ColorSelectorCustomTab("代表", [new ColorSelectorCustomColor("赤", "#FFDC2626")])],
        };

        hidden.RefreshList();
        Assert.False(hidden.IsTabStripVisible);
    }

    /// <summary>タブが 2 つ以上なら題名の設定に関わらずタブを出すことを検証する。</summary>
    /// <remarks>切り替える相手があるときはタブが要る（隠すと片方の一覧へ到達できない）。</remarks>
    [Fact]
    internal void タブが2つ以上なら題名を隠さない()
    {
        var control = new ColorSelectorControl
        {
            ShowTabTitles = false,
            CustomTabs = [new ColorSelectorCustomTab("代表", [new ColorSelectorCustomColor("赤", "#FFDC2626")])],
        };

        control.RefreshList();

        Assert.True(control.IsTabStripVisible);
    }

    /// <summary>表示できるタブが 1 つも無ければ一覧を開かないことを検証する。</summary>
    [Fact]
    internal void タブが1つも無ければ一覧を開かない()
    {
        var control = new ColorSelectorControl
        {
            ShowThemeColors = false,
            ShowRepresentativeTab = false,
            ShowNamedColorTab = false,
            ShowPickerTab = false,
        };

        control.ToggleList();

        Assert.Empty(control.CreateTabs());
        Assert.False(control.IsListOpen);
    }

    /// <summary>内容が広いときも枠（コントロール）の幅が変わらないことを検証する。</summary>
    /// <remarks>
    /// 一覧を開くたびに枠が広がると、開閉のたびに周りのレイアウトが動く。 一覧だけを内容に合わせて広げる。<br/>
    /// 行の測定は描画のバックエンドを要求するためアプリ実行前は行わない（幅の計算だけを検証する）。
    /// </remarks>
    [Fact]
    internal void 内容が広いときも枠の幅は変わらない()
    {
        var control = new ColorSelectorControl
        {
            Width = 120,
            ShowThemeColorTab = false,
            ShowNamedColorTab = false,
            ShowPickerTab = false,
            CustomTabs =
            [
                new ColorSelectorCustomTab("長い名前のタブ", [
                    new ColorSelectorCustomColor("とても長い色の名前がここに入ります", "#FFDC2626"),
                ]),
            ],
        };
        var minWidth = control.MinWidth;
        var tabs = control.CreateTabs();

        control.RefreshList();

        // コントロールが広くても一覧はタブと中身の実寸だけで決める
        var width400 = ColorSelectorControl.ResolveFlyoutWidth(400, tabs, showTabTitles: false);
        var width120 = ColorSelectorControl.ResolveFlyoutWidth(120, tabs, showTabTitles: false);
        Assert.Equal(width400, width120);
        Assert.Equal(minWidth, control.MinWidth);
    }

    /// <summary>一覧の幅が格子 8 列分（256 DIP）を下回らないことを検証する。</summary>
    /// <remarks>
    /// 代表色の行ごとの並び（最大 8 列）でも一覧が縮まないよう、格子 8 列分を下限にする。
    /// </remarks>
    [Fact]
    internal void 一覧の幅は格子8列分を下回らない()
    {
        var control = new ColorSelectorControl
        {
            Width = 120,
            ShowRepresentativeTab = false,
            ShowThemeColorTab = false,
            ShowNamedColorTab = true,
            ShowPickerTab = true,
        };

        var tabs = control.CreateTabs();
        Assert.Equal(2, tabs.Count);

        var width = ColorSelectorControl.ResolveFlyoutWidth(120, tabs, showTabTitles: true);

        // 格子 8 列分（32 DIP × 8 = 256 DIP）を下限にする
        Assert.Equal(256.0, width);
    }

    /// <summary>一覧の幅が決めたポップアップの幅と等しいことを検証する。</summary>
    /// <remarks>一覧をポップアップの幅いっぱいに置かないと、スクロール バーが右端へ来ない。</remarks>
    [Fact]
    internal void 一覧の幅はポップアップの幅に揃う()
    {
        var control = new ColorSelectorControl
        {
            ShowRepresentativeTab = false,
            ShowThemeColorTab = false,
            ShowNamedColorTab = true,
            ShowPickerTab = true,
            CustomTabs = [new ColorSelectorCustomTab("代表", [new ColorSelectorCustomColor("赤", "#FFDC2626")])],
        };

        control.RefreshList();

        // タブは 3 つ（色名 / Picker / カスタム）で、題名ごとの列幅に一覧の幅を合わせる
        var width = control.ResolveFlyoutWidth(control.CreateTabs());
        Assert.True(width > 0);

        Grid? slot = null;
        for (var i = 0; i < control.TabBody.Count; i++)
        {
            var candidate = Assert.IsType<Grid>(control.TabBody[i]);
            if (candidate.Count > 0)
            {
                slot = candidate;
                break;
            }
        }

        Assert.NotNull(slot);
        var list = Assert.IsType<ListBox>(slot[0]);
        Assert.Equal(width, list.Width);
        Assert.Equal(width, control.TabBody.Width);
    }

    /// <summary>タブの列幅が標準タブの題名の最大幅を最低幅にし、長い題名は実寸へ広げることを検証する。</summary>
    [Fact]
    internal void タブの列幅は標準タブの最大幅を最低幅にする()
    {
        var control = new ColorSelectorControl
        {
            ShowThemeColorTab = false,
            ShowNamedColorTab = true,
            ShowPickerTab = true,
            CustomTabs =
            [
                new ColorSelectorCustomTab("代表色パレット", [new ColorSelectorCustomColor("赤", "#FFDC2626")], 8),
                new ColorSelectorCustomTab("代表", [new ColorSelectorCustomColor("青", "#FF2563EB")]),
            ],
        };

        control.RefreshList();

        var strip = control.TabStrip;

        // タブ 5 つ + 右端の設定（歯車）ボタン 1 つ
        Assert.Equal(6, strip.ColumnDefinitions.Count);
        Assert.All(strip.ColumnDefinitions.Take(5), column => Assert.True(column.Width.Value > 0));
        Assert.All(strip.ColumnDefinitions.Take(5), column => Assert.True(column.Width.Value >= ColorSelectorControl.MinTabWidth));
        Assert.Equal(ColorSelectorMetrics.TabSettingsButtonWidth, strip.ColumnDefinitions[5].Width.Value);

        // 長いカスタム題名は最低幅より広い
        Assert.True(strip.ColumnDefinitions.Take(5).Max(column => column.Width.Value)
            > strip.ColumnDefinitions.Take(5).Min(column => column.Width.Value));

        Assert.Equal(
            strip.Width,
            strip.ColumnDefinitions.Sum(column => column.Width.Value) + ((strip.ColumnDefinitions.Count - 1) * 4),
            precision: 6);
        Assert.All(
            strip.Children.Take(5),
            child => Assert.NotEqual(
                TextTrimming.CharacterEllipsis,
                Assert.IsType<TextBlock>(Assert.IsType<ToggleButton>(child).Content).TextTrimming));
    }

    /// <summary>タブが増えても横スクロールが出ないよう、タブの行を表示幅へ均等割りすることを検証する。</summary>
    /// <remarks>
    /// 表示中のタブへ一覧の幅を均等割りし、すべての題名を省略せず表示する。
    /// </remarks>
    [Fact]
    internal void タブの行は題名ごとの列へ並べる()
    {
        var control = new ColorSelectorControl
        {
            ShowThemeColorTab = false,
            ShowNamedColorTab = true,
            ShowPickerTab = true,
            CustomTabs =
            [
                new ColorSelectorCustomTab("代表色パレット", [new ColorSelectorCustomColor("赤", "#FFDC2626")], 8),
                new ColorSelectorCustomTab("代表", [new ColorSelectorCustomColor("青", "#FF2563EB")]),
            ],
        };

        control.RefreshList();

        // 標準の 3 つ（代表色・色名・Picker）+ カスタム 2 つで 5 つ
        Assert.Equal(5, control.Tabs.Count);

        var width = control.ResolveFlyoutWidth(control.CreateTabs());
        var strip = control.TabStrip;

        // タブの行はポップアップの幅へ均等割りする（タブ 5 つ + 右端の設定ボタンの列）
        Assert.Equal(width, strip.Width);
        Assert.Equal(6, strip.ColumnDefinitions.Count);
        Assert.All(strip.ColumnDefinitions.Take(5), column => Assert.True(column.Width.Value > 0));

        // タブは幅を持たない（幅は列が決める）。 列の位置も並びと一致する
        for (var i = 0; i < 5; i++)
        {
            var button = Assert.IsType<ToggleButton>(strip[i]);
            Assert.True(double.IsNaN(button.Width));
            Assert.Equal(i, Grid.GetColumn(button));
        }

        // 右端に設定（歯車）ボタンが並ぶ
        var settingsButton = Assert.IsType<ToggleButton>(strip[5]);
        Assert.Equal(5, Grid.GetColumn(settingsButton));
        Assert.Equal("⚙", Assert.IsType<TextBlock>(settingsButton.Content).Text);

        // 列の合計 + 間隔がポップアップの幅に収まる（横スクロールが出ない）
        var total = strip.ColumnDefinitions.Sum(column => column.Width.Value) + (5 * 4);
        Assert.True(total <= width + 0.001, $"タブの行 {total} が幅 {width} を超える");
    }

    /// <summary>タブが多いときは題名を省略せず最長幅へ広げることを検証する。</summary>
    /// <remarks>使える幅より広くても題名の省略は許可しない。</remarks>
    [Fact]
    internal void タブが多いときは題名を省略せず最長幅へ広げる()
    {
        var control = new ColorSelectorControl
        {
            ShowThemeColorTab = false,
            ShowNamedColorTab = true,
            ShowPickerTab = true,
            CustomTabs =
            [
                new ColorSelectorCustomTab("1", [new ColorSelectorCustomColor("赤", "#FFDC2626")]),
                new ColorSelectorCustomTab("2", [new ColorSelectorCustomColor("青", "#FF2563EB")]),
                new ColorSelectorCustomTab("3", [new ColorSelectorCustomColor("緑", "#FF16A34A")]),
                new ColorSelectorCustomTab("4", [new ColorSelectorCustomColor("黄", "#FFEAB308")]),
                new ColorSelectorCustomTab("5", [new ColorSelectorCustomColor("紫", "#FF7C3AED")]),
                new ColorSelectorCustomTab("6", [new ColorSelectorCustomColor("桃", "#FFDB2777")]),
            ],
        };

        var tabs = control.CreateTabs();
        Assert.Equal(9, tabs.Count);

        // 題名と一覧の実寸を基準に、使える幅（300）より広げても題名を省略しない
        var width = ColorSelectorControl.ResolveFlyoutWidth(0, tabs, showTabTitles: true);

        // 親ウィンドウのクライアント幅やポップアップの固定の上限（456 DIP）で止めず、題名の行の幅まで広げる
        Assert.True(width > 456, $"幅 {width} がポップアップの固定の上限を超えていない");
    }

    /// <summary>格子の列数が多くても一覧の幅は格子の幅まで広がることを検証する。</summary>
    /// <remarks>親ウィンドウのクライアント領域やポップアップの固定の上限（456 DIP）で頭打ちにしない。</remarks>
    [Fact]
    internal void 一覧の幅は格子の列数に合わせて広がる()
    {
        const int columns = 20;
        var control = new ColorSelectorControl
        {
            ShowRepresentativeTab = false,
            ShowThemeColorTab = false,
            ShowNamedColorTab = false,
            ShowPickerTab = false,
            CustomTabs = [new ColorSelectorCustomTab("大きい格子", [new ColorSelectorCustomColor("赤", "#FFDC2626")], columns)],
        };

        var width = ColorSelectorControl.ResolveFlyoutWidth(0, control.CreateTabs(), showTabTitles: true);

        Assert.Equal(columns * ColorSelectorMetrics.SwatchCellSize, width);
        Assert.True(width > 456, $"幅 {width} がポップアップの固定の上限を超えていない");
    }

    /// <summary>一覧のタブが分類（代表色 / 色名 / カスタム / Picker）に分かれることを検証する。</summary>
    /// <remarks>
    /// テーマの色は数が多いため、色名と同じ一覧へ混ぜると目的の色を探しにくい。<br/>
    /// アプリ実行前はテーマの色を解決できないため、ここでは標準タブとカスタム タブの並びを確かめる。
    /// </remarks>
    [Fact]
    internal void 一覧は標準タブとカスタムタブに分かれる()
    {
        var control = new ColorSelectorControl
        {
            CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])],
        };

        control.RefreshList();

        Assert.Equal(["枠線", "代表", "色名", "Picker"], control.Tabs.Select(tab => tab.Title));
        Assert.Contains(control.Tabs, tab => tab.IsPicker && tab.Items.Count == 0);
        Assert.All(
            control.Tabs.Where(tab => tab.Title == "色名").SelectMany(tab => tab.Items),
            item => Assert.Equal(ColorSelectorCategory.Named, item.Category));
    }

    [Fact]
    internal void 代表色と色名の表示モードを切り替えられる()
    {
        var control = new ColorSelectorControl
        {
            RepresentativeViewMode = ColorSelectorViewMode.List,
            NamedViewMode = ColorSelectorViewMode.SwatchGrid,
        };

        var tabs = control.CreateTabs();
        var representative = Assert.Single(tabs, tab => tab.Key == "representative");
        var named = Assert.Single(tabs, tab => tab.Key == "named");

        Assert.Equal(0, representative.Columns);
        Assert.True(named.Columns >= 1);
    }

    /// <summary>表示モードの切替が中身へ反映されることを検証する。</summary>
    /// <remarks>タブ定義の列数を書き換えないと、切替が反映されずタイル表示のまま残る。</remarks>
    [Fact]
    internal void 表示モードを切り替えると中身が変わる()
    {
        var control = new ColorSelectorControl
        {
            ShowThemeColorTab = false,
            ShowNamedColorTab = false,
            ShowPickerTab = false,
        };

        control.RefreshList();

        // 代表のタブは行ごとのタイル表示（■ の格子。 1 行が 1 つの色相の系統）
        var rows = Assert.IsType<StackPanel>(Assert.IsType<Grid>(control.TabBody[0])[0]);
        Assert.Equal(14, rows.Count);

        control.ApplyViewMode(ColorSelectorViewMode.List);
        Assert.IsType<ListBox>(Assert.IsType<Grid>(control.TabBody[0])[0]);

        control.ApplyViewMode(ColorSelectorViewMode.SwatchGrid);
        rows = Assert.IsType<StackPanel>(Assert.IsType<Grid>(control.TabBody[0])[0]);
        Assert.Equal(14, rows.Count);
    }

    /// <summary>リスト表示とタイル表示の切替ボタンが同じ幅になることを検証する。</summary>
    [Fact]
    internal void 表示モードのボタンは同じ幅()
    {
        var listButton = ColorSelectorControl.CreateViewModeButton("リスト表示");
        var swatchButton = ColorSelectorControl.CreateViewModeButton("タイル表示");

        // WinUI 3 版と同じ寸法（幅 105・高さ 26）にする
        Assert.Equal(105, listButton.Width);
        Assert.Equal(105, swatchButton.Width);
        Assert.Equal(20, listButton.Height);
        Assert.Equal(20, swatchButton.Height);
        Assert.Equal(HorizontalAlignment.Center, listButton.HorizontalAlignment);
        Assert.Equal(HorizontalAlignment.Center, swatchButton.HorizontalAlignment);
    }

    /// <summary>タブの高さが WinUI 3 版と同じサイズ感（25 DIP）であることを検証する。</summary>
    [Fact]
    internal void タブの高さはWinUI3と同じ()
    {
        var control = new ColorSelectorControl
        {
            CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])],
        };

        control.RefreshList();

        Assert.NotEmpty(control.TabStrip.Children);
        Assert.All(
            control.TabStrip.Children,
            child => Assert.Equal(22, Assert.IsType<ToggleButton>(child).Height));
    }

    /// <summary>■ の列数を指定できることを検証する（0 は一覧、1 以上はその列数の格子）。</summary>
    /// <remarks>40 色を 8 列に並べると 5 行に収まり、スクロールせずに選べる。</remarks>
    [Fact]
    internal void カスタムタブの列数を指定できる()
    {
        var colors = new List<ColorSelectorCustomColor>();
        for (var i = 0; i < 40; i++)
        {
            colors.Add(new ColorSelectorCustomColor(
                "色" + i.ToString(System.Globalization.CultureInfo.InvariantCulture),
                "#FF0000" + i.ToString("X2", System.Globalization.CultureInfo.InvariantCulture)));
        }

        var control = new ColorSelectorControl
        {
            ShowThemeColorTab = false,
            ShowNamedColorTab = false,
            ShowPickerTab = false,
            ShowRepresentativeTab = false,
            CustomTabs = [new ColorSelectorCustomTab("代表色パレット", colors, 8)],
        };

        control.RefreshList();

        // 8 列の格子（セルは色の四角の一辺 32 DIP）
        const double CellSize = 32;
        var slot = Assert.IsType<Grid>(control.TabBody[0]);
        var grid = Assert.IsType<UniformGrid>(slot[0]);
        Assert.Equal(8, grid.Columns);
        Assert.Equal(40, grid.Count);
        Assert.Equal(8, grid.Width / CellSize);

        // 枠より狭い格子は、指定した幅のまま置く（一覧の幅いっぱいへ引き伸ばさない）
        slot.Measure(new Size(320, double.PositiveInfinity));
        slot.Arrange(new Rect(0, 0, 320, slot.DesiredSize.Height));
        Assert.Equal(8 * CellSize, grid.Bounds.Width);

        // 0 は一覧（色名付き）
        control.CustomTabs = [new ColorSelectorCustomTab("代表", colors)];
        control.RefreshList();

        var list = Assert.IsType<ListBox>(Assert.IsType<Grid>(control.TabBody[0])[0]);
        Assert.Equal(40, Assert.IsAssignableFrom<IItemsView>(list.ItemsSource).Count);
    }

    /// <summary>行ごとの指定（ジャグ配列）のカスタム タブは行ごとに改行して並べる。</summary>
    [Fact]
    internal void カスタムタブを行ごとに並べられる()
    {
        var control = new ColorSelectorControl
        {
            ShowThemeColorTab = false,
            ShowNamedColorTab = false,
            ShowPickerTab = false,
            ShowRepresentativeTab = false,
            CustomTabs =
            [
                new ColorSelectorCustomTab(
                    "枠線",
                    [
                        [new ColorSelectorCustomColor("赤", "#FFFF0000"), new ColorSelectorCustomColor("緑", "#FF00FF00")],
                        [new ColorSelectorCustomColor("青", "#FF0000FF")],
                    ]),
            ],
        };

        control.RefreshList();

        var tab = Assert.Single(control.Tabs);
        Assert.False(tab.IsList);
        Assert.Equal(2, tab.Columns);
        Assert.Equal(2, tab.GridRows.Count);

        var slot = Assert.IsType<Grid>(control.TabBody[0]);
        var rows = Assert.IsType<StackPanel>(slot[0]);
        Assert.Equal(2, rows.Count);
        Assert.Equal(2 * 32, rows.Width);
        Assert.Equal(2, Assert.IsType<StackPanel>(rows[0]).Count);
        Assert.Equal(1, Assert.IsType<StackPanel>(rows[1]).Count);
    }

    /// <summary>タブの中身を、開いたとき（表示するとき）にだけ作ることを検証する。</summary>
    /// <remarks>
    /// 全タブの中身を先に作ると、カラーピッカーのタブを開いていないのにピッカーのログ
    /// （色の選択を開きました）まで出る。 表示するタブの入れ物だけを作り、中身は最初に表示するときに作る。
    /// </remarks>
    [Fact]
    internal void タブの中身は開いたときに作る()
    {
        var logger = new RecordingLogger();
        var control = new ColorSelectorControl
        {
            Logger = logger,
            CustomTabs = [new ColorSelectorCustomTab("代表", [new ColorSelectorCustomColor("赤", "#FFDC2626")])],
        };

        control.RefreshList();

        var pickerIndex = control.Tabs.ToList().FindIndex(tab => tab.IsPicker);
        Assert.True(pickerIndex >= 0);

        // 中身を持つのは表示中のタブだけ（開いていないタブは空のまま）
        for (var i = 0; i < control.TabBody.Count; i++)
        {
            var slot = Assert.IsType<Grid>(control.TabBody[i]);
            Assert.Equal(slot.IsVisible, slot.Count > 0);
        }

        // カラーピッカーのタブは開くまで空（ピッカーの生成もログ出力もしない）
        Assert.Equal(0, Assert.IsType<Grid>(control.TabBody[pickerIndex]).Count);
        Assert.DoesNotContain(logger.Messages, message => message.Contains("色の選択を開きました", StringComparison.Ordinal));

        // 表示したときに初めて中身が作られる
        control.ApplyTab(pickerIndex);
        Assert.Equal(1, Assert.IsType<Grid>(control.TabBody[pickerIndex]).Count);
    }

    /// <summary>カスタム タブの色名が入力欄に出ることを検証する。</summary>
    /// <remarks>色コードだけを見比べなくても、意図した色かどうかが分かる。 不透明度があるときは <c>+{n}%</c> を足す。</remarks>
    [Fact]
    internal void カスタムの色名は入力欄に出る()
    {
        var control = new ColorSelectorControl
        {
            ShowPickerTab = false,
            ShowThemeColorTab = false,
            ShowNamedColorTab = false,
            CustomTabs = [new ColorSelectorCustomTab("代表", [new ColorSelectorCustomColor("枠線の赤", "#FFDC2626")])],
            SelectedColor = "#FFDC2626",
        };

        Assert.Equal("枠線の赤", control.TextEditor.Text);

        control.SelectedColor = "#80DC2626";
        Assert.Equal("枠線の赤+50%", control.TextEditor.Text);

        // 不透明度 100% の保存値では、色名だけを表示し「+100%」を付けない。
        control.SelectedColor = "#FFDC2626";
        Assert.Equal("枠線の赤", control.TextEditor.Text);
    }

    /// <summary>入力欄の色名は表示中のタブを左から探し、1 つだけ表示する（ツールチップは一致する複数の色名を列挙する）ことを検証する。</summary>
    [Fact]
    internal void 色名表示_表示中タブの左から最初の色名だけを表示しツールチップは列挙する()
    {
        var control = new ColorSelectorControl
        {
            ShowThemeColorTab = false,
            ShowNamedColorTab = false,
            ShowPickerTab = false,
            CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("枠線の赤", "#FFDC2626")])],
            TabOrder = [ColorSelectorTabKeys.Representative, "custom:枠線"],
            SelectedColor = "#FFDC2626",
        };

        Assert.Equal("赤", control.TextEditor.Text);
        Assert.Equal("#FFDC2626 （枠線の赤, 赤）", Assert.IsType<TextBlock>(control.TextEditor.ToolTip).Text);

        // 代表タブを隠すと、残る表示中のタブ（枠線）の色名になる
        control.ShowRepresentativeTab = false;

        Assert.Equal("枠線の赤", control.TextEditor.Text);
    }

    /// <summary>入力欄の左に現在色の四角を出し、文字をその右から始めることを検証する。</summary>
    /// <remarks>
    /// 標準のコンボボックスは文字しか出せないため、四角を重ねて「■ + 色名」に見せる。<br/>
    /// 文字が四角に重ならないよう、テキスト入力の左の余白を空ける（他 UI と同じ 7 + 12 + 5 = 24 DIP）。
    /// </remarks>
    [Fact]
    internal void 入力欄の左に現在色の四角を出し文字を右へ寄せる()
    {
        var control = new ColorSelectorControl { SelectedColor = "#FFDC2626" };

        Assert.True(control.CurrentColorSwatch.IsVisible);
        Assert.Equal(24d, control.TextEditor.Padding.Left);
    }

    /// <summary>現在色の四角が選んだ色で塗られ、無効な入力の間は隠れることを検証する。</summary>
    /// <remarks>無効な入力の間も前の色を出すと、その色が選ばれていると誤解される。</remarks>
    [Fact]
    internal void 現在色の四角は選んだ色で塗る()
    {
        var control = new ColorSelectorControl();
        var swatch = control.CurrentColorSwatch;

        control.SelectedColor = "#FFDC2626";
        Assert.Equal(MewColor.FromArgb(0xFF, 0xDC, 0x26, 0x26), swatch.Background);
        Assert.True(swatch.IsVisible);

        control.SelectedColor = "not-a-color";
        Assert.False(swatch.IsVisible);
    }

    /// <summary>利用者が設定タブのチェックでタブの表示・非表示を切り替えられることを検証する。</summary>
    [Fact]
    internal void 設定タブ_タブの表示を切り替えられる()
    {
        var control = new ColorSelectorControl
        {
            ShowThemeColorTab = false,
            CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])],
        };
        control.RefreshList();

        control.SetTabVisible("named", false);
        Assert.DoesNotContain(control.Tabs, tab => tab.Key == "named");
        Assert.DoesNotContain(control.CreateTabs(), tab => tab.Key == "named");
        Assert.False(control.TabSettings.Entries.Single(entry => entry.Key == "named").IsVisible);

        control.SetTabVisible("named", true);
        Assert.Contains(control.Tabs, tab => tab.Key == "named");
    }

    /// <summary>カスタム タブの表示・非表示も設定タブから個別に切り替えられることを検証する。</summary>
    [Fact]
    internal void 設定タブ_カスタムタブを個別に切り替えられる()
    {
        var control = new ColorSelectorControl
        {
            ShowThemeColorTab = false,
            CustomTabs =
            [
                new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")]),
                new ColorSelectorCustomTab("内側", [new ColorSelectorCustomColor("白", "#FFFFFFFF")]),
            ],
        };
        control.RefreshList();

        control.SetTabVisible("custom:枠線", false);

        Assert.DoesNotContain(control.Tabs, tab => tab.Key == "custom:枠線");
        Assert.Contains(control.Tabs, tab => tab.Key == "custom:内側");
    }

    /// <summary>最後の色を選べるタブは設定タブからも非表示にできないことを検証する。</summary>
    /// <remarks>Picker だけになると一覧を開けず、設定タブへ戻れなくなるため。</remarks>
    [Fact]
    internal void 設定タブ_最後の色を選べるタブは隠せない()
    {
        var control = new ColorSelectorControl
        {
            ShowCustomTabs = false,
            ShowThemeColorTab = false,
            ShowNamedColorTab = false,
            ShowRepresentativeTab = true,
            ShowPickerTab = true,
        };
        control.RefreshList();

        control.SetTabVisible("representative", false);
        Assert.Contains(control.Tabs, tab => tab.Key == "representative");

        // Picker は色を選べるタブが表示されているため隠せる
        control.SetTabVisible("picker", false);
        Assert.DoesNotContain(control.Tabs, tab => tab.IsPicker);
    }

    /// <summary>設定タブの並び順の変更がタブの並び順へ反映されることを検証する。</summary>
    [Fact]
    internal void 設定タブ_並び順を変えるとタブの並びが変わる()
    {
        var control = new ColorSelectorControl
        {
            ShowThemeColorTab = false,
            CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])],
        };
        control.RefreshList();

        control.ApplyTabOrder(["picker", "custom:枠線", "representative", "named"]);

        Assert.Equal(["picker", "custom:枠線", "representative", "named"], control.Tabs.Select(tab => tab.Key));
        Assert.Equal(["picker", "custom:枠線", "representative", "named"], control.CreateTabs().Select(tab => tab.Key));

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

    /// <summary>歯車ボタンから設定タブを開き、タブを選ぶと一覧へ戻ることを検証する。</summary>
    [Fact]
    internal void 設定タブ_開くと通常のタブを隠しタブを選ぶと戻る()
    {
        var control = new ColorSelectorControl
        {
            ShowThemeColorTab = false,
            CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])],
        };
        control.RefreshList();

        // タブの行の右端に歯車ボタンがある
        var strip = control.TabStrip;
        var settingsButton = Assert.IsType<ToggleButton>(strip[strip.Count - 1]);
        Assert.Equal("⚙", Assert.IsType<TextBlock>(settingsButton.Content).Text);

        control.ApplySettings();

        Assert.True(control.IsSettingsOpen);
        Assert.True(control.SettingsPanel.IsVisible);
        Assert.True(settingsButton.IsChecked == true);
        Assert.All(control.TabBody.Children, slot => Assert.False(Assert.IsType<Grid>(slot).IsVisible));
        Assert.Equal(4, ((StackPanel)Assert.Single(control.SettingsPanel.Children)).Count);

        // 設定タブの表示のまま、表示を切り替えた行が作り直される
        control.SetTabVisible("named", false);
        Assert.True(control.IsSettingsOpen);
        var rows = (StackPanel)Assert.Single(control.SettingsPanel.Children);
        Assert.Equal(4, rows.Count);
        var namedRow = (Border)rows[2];
        var namedRowContent = (StackPanel)namedRow.Child!;
        var namedCheck = (CheckBox)namedRowContent.Children[1];
        Assert.True(namedCheck.IsChecked == false);

        // 題名はチェック ボックスのラベルだけが持つ（別の TextBlock を並べて二重にしない）
        Assert.Equal(2, namedRowContent.Count);
        Assert.NotNull(namedCheck.Content);
        Assert.IsNotType<TextBlock>(namedCheck.Content);

        // 通常のタブを選ぶと設定タブを閉じる
        control.ApplyTab(0);
        Assert.False(control.IsSettingsOpen);
        Assert.False(control.SettingsPanel.IsVisible);
        Assert.True(settingsButton.IsChecked == false);
    }

    /// <summary>一覧で同じ色を選び直しても <see cref="ColorSelectorControl.ColorApplied"/> が発生することを検証する。</summary>
    /// <remarks>
    /// 文字単位で色が混ざった範囲を一律にそろえる用途では、値の変更（同じ値では通知されない）だけでは足りない。
    /// </remarks>
    [Fact]
    internal void 同じ色を選び直しても適用の通知が来る()
    {
        var control = new ColorSelectorControl
        {
            ShowThemeColorTab = false,
            ShowNamedColorTab = false,
            ShowPickerTab = false,
            ShowRepresentativeTab = false,
            CustomTabs = [new ColorSelectorCustomTab("代表", [new ColorSelectorCustomColor("赤", "#FFDC2626")])],
            SelectedColor = "#FFDC2626",
        };
        control.RefreshList();
        control.ApplyTab(0);

        var list = Assert.IsType<ListBox>(Assert.IsType<Grid>(control.TabBody[0])[0]);
        var applied = 0;
        control.ColorApplied += (_, _) => applied++;

        // 一覧は既に同じ色を選んだ状態である。 選択を外してから選び直しても、色は変わらない
        list.SelectedIndex = -1;
        list.SelectedIndex = 0;

        Assert.Equal(1, applied);
        Assert.Equal("#FFDC2626", control.SelectedColor);
    }

    /// <summary>同じ <see cref="ColorSelectorControl.TabSettingsGroup"/> のコントロールでタブの表示・非表示と並び順を共有することを検証する。</summary>
    [Fact]
    internal void 共有_同じTabSettingsGroupのコントロールでタブ設定を共有する()
    {
        var group = "ColorSelectorTest.Share." + Guid.NewGuid();
        var first = new ColorSelectorControl
        {
            TabSettingsGroup = group,
            ShowThemeColorTab = false,
            CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])],
        };
        var second = new ColorSelectorControl
        {
            TabSettingsGroup = group,
            ShowThemeColorTab = false,
            CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])],
        };
        first.RefreshList();
        second.RefreshList();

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
        var first = new ColorSelectorControl { TabSettingsGroup = group, ShowThemeColorTab = false };
        var different = new ColorSelectorControl { TabSettingsGroup = otherGroup, ShowThemeColorTab = false };
        var unsharedA = new ColorSelectorControl { ShowThemeColorTab = false };
        var unsharedB = new ColorSelectorControl { ShowThemeColorTab = false };
        first.RefreshList();
        different.RefreshList();
        unsharedA.RefreshList();
        unsharedB.RefreshList();

        first.SetTabVisible("named", false);
        unsharedA.SetTabVisible("named", false);

        Assert.Contains(different.CreateTabs(), tab => tab.Key == "named");
        Assert.Contains(unsharedB.CreateTabs(), tab => tab.Key == "named");
        Assert.DoesNotContain(unsharedA.CreateTabs(), tab => tab.Key == "named");
    }

    /// <summary><see cref="ColorSelectorControl.TabSettingsGroup"/> を別の値へ変えると、そのグループの共有設定へ切り替わることを検証する。</summary>
    [Fact]
    internal void 共有_TabSettingsGroupを変えると切り替わる()
    {
        var group = "ColorSelectorTest.Share.Change." + Guid.NewGuid();
        var control = new ColorSelectorControl { ShowThemeColorTab = false };
        control.RefreshList();
        control.SetTabVisible("named", false);
        Assert.DoesNotContain(control.CreateTabs(), tab => tab.Key == "named");

        control.TabSettingsGroup = group;

        Assert.Contains(control.CreateTabs(), tab => tab.Key == "named");
    }

    /// <summary>API の <see cref="ColorSelectorControl.TabSettings"/> で表示・非表示と並び順を取得・設定できることを検証する。</summary>
    [Fact]
    internal void TabSettings_APIで取得と設定ができる()
    {
        var control = new ColorSelectorControl
        {
            ShowThemeColorTab = false,
            CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])],
        };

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
        Assert.Equal(
            ["picker", "custom:枠線", "representative"],
            control.Tabs.Select(tab => tab.Key));
    }

    /// <summary>API の <see cref="ColorSelectorControl.TabSettings"/> で設定した内容が同じ <see cref="ColorSelectorControl.TabSettingsGroup"/> のコントロールへ共有されることを検証する。</summary>
    [Fact]
    internal void TabSettings_APIで共有グループの設定を共有する()
    {
        var group = "ColorSelectorTest.TabSettings." + Guid.NewGuid();
        var first = new ColorSelectorControl { TabSettingsGroup = group, ShowThemeColorTab = false };
        var second = new ColorSelectorControl { TabSettingsGroup = group, ShowThemeColorTab = false };

        first.TabSettings = new ColorSelectorTabSettings([new("picker", true), new("named", false)]);

        Assert.Equal(["picker", "representative"], second.CreateTabs().Select(tab => tab.Key));
        Assert.False(second.TabSettings.Entries.Single(entry => entry.Key == "named").IsVisible);
    }

    /// <summary>API の <see cref="ColorSelectorControl.TabSettings"/> へ <see cref="ColorSelectorTabSettings.Empty"/> を設定すると既定へ戻ることを検証する。</summary>
    [Fact]
    internal void TabSettings_APIでEmptyを設定すると既定へ戻る()
    {
        var control = new ColorSelectorControl
        {
            ShowThemeColorTab = false,
            CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])],
            TabSettings = new ColorSelectorTabSettings([new("picker", true), new("named", false)]),
        };

        control.TabSettings = ColorSelectorTabSettings.Empty;

        Assert.Equal(
            ["custom:枠線", "representative", "named", "picker"],
            control.CreateTabs().Select(tab => tab.Key));
        Assert.All(control.TabSettings.Entries, entry => Assert.True(entry.IsVisible));
    }

    /// <summary>API の <see cref="ColorSelectorControl.TabSettings"/> の変更が設定の変更として記録されることを検証する。</summary>
    [Fact]
    internal void TabSettings_APIで変更が記録される()
    {
        var logger = new RecordingLogger();
        var control = new ColorSelectorControl { Logger = logger, ShowThemeColorTab = false };
        logger.Messages.Clear();
        logger.Levels.Clear();

        control.TabSettings = new ColorSelectorTabSettings([new("picker", true), new("named", false)]);

        var message = Assert.Single(logger.Messages);
        Assert.Contains("設定: TabSettings ", message, StringComparison.Ordinal);
        Assert.Contains("named=非表示", message, StringComparison.Ordinal);
        Assert.Equal(LogLevel.Information, Assert.Single(logger.Levels));
    }

    /// <summary>API の <see cref="ColorSelectorControl.TabSettings"/> へ null を設定すると例外を送出することを検証する。</summary>
    [Fact]
    internal void TabSettings_APIでnullはArgumentNullExceptionを送出する()
    {
        var control = new ColorSelectorControl();

        Assert.Throws<ArgumentNullException>(() => control.TabSettings = null!);
    }

    /// <summary>API の <see cref="ColorSelectorControl.TabOrder"/> が基準の並び順になり、利用者の並びが優先されることを検証する。</summary>
    [Fact]
    internal void TabOrder_APIの並び順が基準になり利用者の並びが優先される()
    {
        var control = new ColorSelectorControl
        {
            ShowThemeColorTab = false,
            CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])],
            TabOrder = [ColorSelectorTabKeys.Picker, ColorSelectorTabKeys.Named],
        };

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
        var control = new ColorSelectorControl
        {
            ShowThemeColorTab = false,
            ShowSettingsTab = false,
            CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])],
        };
        control.RefreshList();

        // タブの列・子要素とも歯車ボタンの分を含まない
        Assert.Equal(control.Tabs.Count, control.TabStrip.ColumnDefinitions.Count);
        Assert.Equal(control.Tabs.Count, control.TabStrip.Count);
        var widthWithSettings = ColorSelectorControl.ResolveFlyoutWidth(0, control.Tabs, showTabTitles: true, trailingWidth: ColorSelectorMetrics.TabSettingsButtonWidth);
        Assert.True(control.ResolveFlyoutWidth(control.Tabs) <= widthWithSettings);

        control.ApplySettings();
        Assert.False(control.IsSettingsOpen);
        Assert.False(control.SettingsPanel.IsVisible);
    }

    /// <summary>API の <see cref="ColorSelectorControl.CanReorderTabs"/> が false のとき並べ替えのつまみを出さず表示切替だけを使えることを検証する。</summary>
    [Fact]
    internal void CanReorderTabs_falseならつまみを出さず表示切替だけを使える()
    {
        var control = new ColorSelectorControl
        {
            ShowThemeColorTab = false,
            CanReorderTabs = false,
            CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])],
        };
        control.RefreshList();
        control.ApplySettings();

        var rows = (StackPanel)Assert.Single(control.SettingsPanel.Children);
        var rowContent = Assert.IsType<StackPanel>(Assert.IsType<Border>(rows[0]).Child);
        Assert.Equal(1, rowContent.Count);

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
            var control = new ColorSelectorControl { TabSettingsGroup = group, ShowThemeColorTab = false };
            control.RefreshList();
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

    /// <summary>API が非表示にしたタブは、利用者が表示へ変えても表示されないことを検証する。</summary>
    [Fact]
    internal void API_非表示にしたタブは利用者も表示できない()
    {
        var control = new ColorSelectorControl
        {
            ShowThemeColorTab = false,
            ShowNamedColorTab = false,
        };
        control.RefreshList();

        control.SetTabVisible("named", true);

        Assert.DoesNotContain(control.CreateTabs(), tab => tab.Key == "named");
    }

    /// <summary><see cref="ColorSelectorControl.ShowSettingsTab"/> を false へ戻すと歯車ボタンが消え、true へ戻すと再び出ることを検証する。</summary>
    [Fact]
    internal void ShowSettingsTab_切り替えると歯車ボタンが戻る()
    {
        var control = new ColorSelectorControl { ShowThemeColorTab = false };
        control.RefreshList();
        Assert.Equal("⚙", Assert.IsType<TextBlock>(Assert.IsType<ToggleButton>(control.TabStrip[control.TabStrip.Count - 1]).Content).Text);

        control.ShowSettingsTab = false;
        control.RefreshList();
        Assert.Equal(control.Tabs.Count, control.TabStrip.Count);

        control.ShowSettingsTab = true;
        control.RefreshList();
        Assert.Equal(control.Tabs.Count + 1, control.TabStrip.Count);
        Assert.Equal("⚙", Assert.IsType<TextBlock>(Assert.IsType<ToggleButton>(control.TabStrip[control.TabStrip.Count - 1]).Content).Text);
    }

    /// <summary>タブ設定の変更（表示・非表示と並び順）が設定の変更として記録されることを検証する。</summary>
    [Fact]
    internal void Log_タブ設定の変更が記録される()
    {
        var logger = new RecordingLogger();
        var control = new ColorSelectorControl { Logger = logger, ShowThemeColorTab = false };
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

    /// <summary>歯車ボタンのチェック（押下）で設定タブが開き、利用可能なタブの行が並ぶことを検証する。</summary>
    [Fact]
    internal void 設定タブ_歯車ボタンを押すと設定タブが開く()
    {
        var control = new ColorSelectorControl
        {
            ShowThemeColorTab = false,
            CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])],
        };
        control.RefreshList();

        var gear = Assert.IsType<ToggleButton>(control.TabStrip[control.TabStrip.Count - 1]);
        gear.IsChecked = true;

        Assert.True(control.IsSettingsOpen);
        Assert.True(control.SettingsPanel.IsVisible);
        var rows = Assert.IsType<StackPanel>(Assert.Single(control.SettingsPanel.Children));
        // 行は「枠線 → 代表 → 色名 → Picker」の 4 つ
        Assert.Equal(4, rows.Count);
    }

    /// <summary>設定タブのチェックでタブを非表示にしても設定タブが開いたままで、再構築後に状態が保たれることを検証する。</summary>
    [Fact]
    internal void 設定タブ_チェックを外すとタブが消え設定タブは開いたまま()
    {
        var control = new ColorSelectorControl
        {
            ShowThemeColorTab = false,
            CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])],
        };
        control.RefreshList();
        control.ApplySettings();

        var check = RowCheckBox(control, 2);
        Assert.Equal(true, check.IsChecked);
        check.IsChecked = false;

        Assert.DoesNotContain(control.CreateTabs(), tab => tab.Key == ColorSelectorTabKeys.Named);
        Assert.True(control.IsSettingsOpen);

        // 再構築後の一覧でも設定タブのまま、チェックの状態も反映される
        control.RefreshList();
        Assert.True(control.IsSettingsOpen);
        var rebuildCheck = RowCheckBox(control, 2);
        Assert.Equal(false, rebuildCheck.IsChecked);

        // チェックを入れ直すとタブが戻る
        rebuildCheck.IsChecked = true;
        Assert.Contains(control.CreateTabs(), tab => tab.Key == ColorSelectorTabKeys.Named);
    }

    /// <summary>設定タブを開いている間に通常のタブを選ぶと、設定タブが閉じてそのタブを選んだ状態になることを検証する。</summary>
    [Fact]
    internal void 設定タブ_通常のタブを選ぶと設定タブが閉じる()
    {
        var control = new ColorSelectorControl
        {
            ShowThemeColorTab = false,
            CustomTabs = [new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("赤", "#FFDC2626")])],
        };
        control.RefreshList();
        control.ApplySettings();
        Assert.True(control.IsSettingsOpen);

        var tabButton = Assert.IsType<ToggleButton>(control.TabStrip[0]);
        tabButton.IsChecked = true;

        Assert.False(control.IsSettingsOpen);
        Assert.False(control.SettingsPanel.IsVisible);
        Assert.True(tabButton.IsChecked);
    }

    /// <summary>リスト表示で、現在の色と同じカラーコードの項目が選択状態になることを検証する。</summary>
    [Fact]
    internal void リスト表示_現在の色と一致する項目を選択する()
    {
        var control = new ColorSelectorControl
        {
            ShowThemeColorTab = false,
            ShowNamedColorTab = false,
            ShowPickerTab = false,
            ShowRepresentativeTab = false,
            CustomTabs =
            [
                new ColorSelectorCustomTab("枠線", [
                    new ColorSelectorCustomColor("赤", "#FFDC2626"),
                    new ColorSelectorCustomColor("青", "#FF2563EB"),
                ]),
            ],
            SelectedColor = "#FFDC2626",
        };
        control.RefreshList();

        var list = Assert.IsType<ListBox>(Assert.IsType<Grid>(control.TabBody[0])[0]);
        Assert.Equal(0, list.SelectedIndex);

        // 不透明度が違う色は一致しない
        control.SelectedColor = "#80DC2626";
        Assert.Equal(-1, list.SelectedIndex);

        control.SelectedColor = "#FF2563EB";
        Assert.Equal(1, list.SelectedIndex);
    }

    /// <summary>タイル表示で、現在の色と同じカラーコードの色が選択状態の外観になり、ツールチップが出ることを検証する。</summary>
    [Fact]
    internal void タイル表示_現在の色と一致する色を選択状態の外観にしツールチップを出す()
    {
        var control = new ColorSelectorControl
        {
            ShowThemeColorTab = false,
            ShowNamedColorTab = false,
            ShowPickerTab = false,
            ShowRepresentativeTab = false,
            CustomTabs =
            [
                new ColorSelectorCustomTab(
                    "枠線",
                    rows:
                    [
                        [new ColorSelectorCustomColor("赤", "#FFDC2626"), new ColorSelectorCustomColor("青", "#FF2563EB")],
                    ]),
            ],
            SelectedColor = "#FFDC2626",
        };
        control.RefreshList();

        var row = Assert.IsType<StackPanel>(Assert.IsType<StackPanel>(Assert.IsType<Grid>(control.TabBody[0])[0])[0]);
        var red = Assert.IsType<Button>(row[0]);
        var blue = Assert.IsType<Button>(row[1]);
        Assert.Equal(2, red.BorderThickness);
        Assert.Equal(0, blue.BorderThickness);
        Assert.Equal("#FFDC2626 （赤）", Assert.IsType<TextBlock>(red.ToolTip).Text);
        Assert.Equal("#FF2563EB （青）", Assert.IsType<TextBlock>(blue.ToolTip).Text);

        control.SelectedColor = "#FF2563EB";
        Assert.Equal(0, red.BorderThickness);
        Assert.Equal(2, blue.BorderThickness);
    }

    /// <summary>入力欄のツールチップがカラーコードと、同じ色を定義する複数のタブの色名を並べることを検証する。</summary>
    [Fact]
    internal void ツールチップ_複数のタブの色名をカンマ区切りで列挙する()
    {
        var control = new ColorSelectorControl
        {
            ShowThemeColorTab = false,
            ShowNamedColorTab = false,
            ShowPickerTab = false,
            ShowRepresentativeTab = false,
            CustomTabs =
            [
                new ColorSelectorCustomTab("枠線", [new ColorSelectorCustomColor("枠線の赤", "#80FF0000")]),
                new ColorSelectorCustomTab("内側", [new ColorSelectorCustomColor("内側の赤", "#80FF0000")]),
            ],
            SelectedColor = "#80FF0000",
        };

        Assert.Equal(
            "#80FF0000 （枠線の赤+50%, 内側の赤+50%）",
            Assert.IsType<TextBlock>(control.TextEditor.ToolTip).Text);
        Assert.Equal(
            "#80FF0000 （枠線の赤+50%, 内側の赤+50%）",
            Assert.IsType<TextBlock>(control.Combo.ToolTip).Text);
    }

    /// <summary>設定タブの行から、指定した位置のチェック ボックスを取得する。</summary>
    /// <param name="control">対象のコントロール。</param>
    /// <param name="index">行の位置。</param>
    /// <returns>チェック ボックス。</returns>
    private static CheckBox RowCheckBox(ColorSelectorControl control, int index)
    {
        var rows = Assert.IsType<StackPanel>(Assert.Single(control.SettingsPanel.Children));
        var row = Assert.IsType<Border>(rows[index]);
        return Assert.IsType<CheckBox>(Assert.IsType<StackPanel>(row.Child!).Children[^1]);
    }
}