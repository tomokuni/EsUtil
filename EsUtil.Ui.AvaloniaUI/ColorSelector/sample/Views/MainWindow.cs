using Avalonia;
using EsUtil.Feature.ColorSelector;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using EsUtil.Platform.Core.Palette;
using EsUtil.Ui.AvaloniaUI.SampleKit;
using Microsoft.Extensions.Logging;
using DrawingColor = System.Drawing.Color;
using EsUtil.Feature.ColorSelector.Core.Tabs;

namespace EsUtil.Ui.AvaloniaUI.ColorSelector.Sample.Views;

/// <summary>色選択コントロールの動作確認ウィンドウ。</summary>
/// <remarks>
/// <b>確認できること</b>: 色名・16 進・不透明度 % の入力、一覧からの選択、カラーピッカー、入力の検証、
/// 並び順の切り替え、保存値（<c>#AARRGGBB</c>）の受け取り。<br/>
/// <b>配置</b>: サンプル共通の <see cref="SampleShell"/>（左: 設定 / 右上: 入力欄とプレビュー / 右下: ログ）を使う。
/// </remarks>
public sealed class MainWindow : Window
{
    /// <summary>コントロールの幅（DIP）。</summary>
    private const double RowWidth = 320;

    /// <summary>ラベルの幅（DIP）。</summary>
    private const double LabelWidth = 120;

    /// <summary>ウィンドウの既定の幅（DIP）。</summary>
    private const double DefaultWidth = 1400;

    /// <summary>ウィンドウの既定の高さ（DIP）。</summary>
    private const double DefaultHeight = 900;

    /// <summary>狭いウィンドウの幅（DIP。 20 列の格子タブの一覧より狭くする）。</summary>
    private const double NarrowWidth = 600;

    /// <summary>狭いウィンドウの高さ（DIP）。</summary>
    private const double NarrowHeight = 520;

    /// <summary>一覧に出す設定項目（ラベルと初期値）。</summary>
    private static readonly (string Label, string Initial)[] s_items =
    [
        ("枠線の色", "#FFA9A9A9"),
        ("背景の色", "#FF202020"),
        ("テキストの色", "White"),
        ("強調の色", "Orange+75%"),
    ];

    /// <summary>タブの設定を共有する Tag（先頭 2 行で共有する）。</summary>
    private const string SharedTabTag = "sample-shared";

    /// <summary>タブの設定を共有しない行の Tag（先頭 2 行とは別の Tag）。 4 行目は Tag を設定しない（null）。</summary>
    private const string OtherTabTag = "sample-other";

    /// <summary>ログ（Serilog + 非同期表示）。</summary>
    private readonly SampleLogging _logging = new();

    /// <summary>各項目の保存値。</summary>
    private readonly string[] _values = [.. s_items.Select(static item => item.Initial)];

    /// <summary>各項目のコントロール。</summary>
    private readonly ColorSelectorControl[] _controls = new ColorSelectorControl[s_items.Length];

    /// <summary>プレビュー。</summary>
    private readonly Border _preview = new() { Height = 64, BorderThickness = new Thickness(1) };

    /// <summary>保存値の表示。</summary>
    private readonly TextBlock _status = new();

    /// <summary>エラーの表示。</summary>
    private readonly TextBlock _error = new();

    /// <summary>ウィンドウを初期化する。</summary>
    public MainWindow()
    {
        Title = "ColorSelector サンプル (AvaloniaUI)";
        Width = DefaultWidth;
        Height = DefaultHeight;
        MinWidth = 900;
        MinHeight = 600;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var logger = _logging.Logger;
        logger.LogInformation("サンプルを起動しました。");

        // 「選択色」は 1 番目のコントロールの状態を映す（利用者がコントロール側で色を変えたら表示も追随する）。
        // 行から設定した値を書き戻すと入力中の文字が置き換わるため、その往復だけは反映しない
        var applyingFromRow = false;
        SampleField? selectedColorRow = null;

        // サンプル ウィンドウの操作（一覧の配置と幅を確かめるため、大きさと画面の位置を変えられるようにする）
        ScrollViewer? contentScroll = null;
        PixelPoint? initialWindowPosition = null;

        void ApplyWindowSize(int index)
        {
            var narrow = index == 1;
            var low = index == 2;
            MinWidth = narrow ? 0 : 900;
            MinHeight = narrow || low ? 0 : 600;
            Width = narrow ? NarrowWidth : DefaultWidth;
            Height = narrow || low ? NarrowHeight : DefaultHeight;
            if (contentScroll is not { } scroll)
            {
                return;
            }

            // 狭いときは右の内容を横スクロールして、入力欄の右端（展開ボタン）を見える位置へ寄せる
            Dispatcher.UIThread.Post(
                () =>
                {
                    var max = Math.Max(0, scroll.Extent.Width - scroll.Viewport.Width);
                    scroll.Offset = new Vector(narrow ? max : 0, scroll.Offset.Y);
                },
                DispatcherPriority.Background);
        }

        void ApplyWindowPosition(int index)
        {
            if (index == 1)
            {
                if (Screens.ScreenFromWindow(this) is not { } screen)
                {
                    return;
                }

                initialWindowPosition ??= Position;
                var area = screen.WorkingArea;
                var scale = RenderScaling > 0 ? RenderScaling : 1;
                var frame = FrameSize ?? new Size(Width, Height);
                var frameWidth = (int)Math.Round(frame.Width * scale);
                var frameHeight = (int)Math.Round(frame.Height * scale);
                Position = new PixelPoint(area.Right - frameWidth, area.Bottom - frameHeight);
            }
            else if (initialWindowPosition is { } initial)
            {
                Position = initial;
            }
        }

        var rows = new StackPanel { Spacing = 8 };

        for (var i = 0; i < s_items.Length; i++)
        {
            var (label, initial) = s_items[i];
            object? tabTag = i < 2 ? SharedTabTag : i == 2 ? OtherTabTag : null;
            var control = new ColorSelectorControl
            {
                SelectedColor = initial,
                Width = RowWidth,
                Logger = logger,
                LogPrefix = "[ColorSelector]",
                Tag = tabTag,
            };
            _controls[i] = control;
            var index = i;
            control.PropertyChanged += (_, e) =>
            {
                if (e.Property == ColorSelectorControl.SelectedColorProperty)
                {
                    _values[index] = control.SelectedColor;
                    if (index == 0 && !applyingFromRow)
                    {
                        selectedColorRow?.SetText(control.SelectedColor);
                    }

                    UpdateStatus();
                }

                UpdateError();
            };
            // 同じ色を選び直したときも発生する（ColorApplied の公開イベント）
            control.ColorApplied += (_, _) => _status.Text = $"確定: {control.SelectedColor}（テーマ色: {control.SelectedThemeColor ?? "なし"}）";

            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            row.Children.Add(new TextBlock
            {
                Text = label,
                Width = LabelWidth,
                VerticalAlignment = VerticalAlignment.Center,
            });
            row.Children.Add(control);
            rows.Children.Add(row);
        }

        _error.FontSize = 11;
        _error.Foreground = new SolidColorBrush(Color.FromRgb(0xD0, 0x20, 0x20));

        // 「選択色」は 1 番目のコントロールの状態を映す（利用者がコントロール側で色を変えたら表示も追随する）。
        // 行から設定した値を書き戻すと入力中の文字が置き換わるため、その往復だけは反映しない。
        // 対象のコントロールを作った後で行を作る（初期値の適用先が存在する状態にする）
        selectedColorRow = SampleSettings.TextRow("選択色", s_items[0].Initial, value =>
        {
            applyingFromRow = true;
            try
            {
                _controls[0].SelectedColor = value;
            }
            finally
            {
                applyingFromRow = false;
            }
        });
        // カスタム タブは「通常の 2 つ」と「20 列の格子タブ」を独立に追加できる（20 列は一覧の幅の確認用）
        var baseCustomTabs = false;
        var wideGridTab = false;
        void ApplyCustomTabs()
        {
            var tabs = new List<ColorSelectorCustomTab>();
            if (baseCustomTabs)
            {
                tabs.AddRange(s_customTabs);
            }

            if (wideGridTab)
            {
                tabs.Add(s_wideGridTab);
            }

            SetAll(control => control.CustomTabs = tabs);
        }

        // ── プロパティ設定（対象コントロールの公開プロパティ。 並びは他 UI と共通） ──
        var properties = new StackPanel
        {
            Spacing = 6,
            Children =
            {
                selectedColorRow.Element,
                SampleSettings.Choice(
                    "並び順",
                    ["色相順", "色名順"],
                    0,
                    index =>
                    {
                        var mode = index == 1 ? ColorSortMode.ByName : ColorSortMode.ByHue;
                        foreach (var control in _controls)
                        {
                            control.ColorSortMode = mode;
                        }
                    }),
                SampleSettings.Choice(
                    "入力欄の表記",
                    ["色名 + 不透明度", "#AARRGGBB"],
                    0,
                    index =>
                    {
                        var format = index == 1 ? ColorTextFormat.HexCode : ColorTextFormat.NameWithAlpha;
                        foreach (var control in _controls)
                        {
                            control.TextFormat = format;
                        }
                    }),
                SampleSettings.Choice(
                    "選択中のテーマ色",
                    ["なし", "背景", "アクセント"],
                    0,
                    index => SetAll(control => control.SelectedThemeColor =
                        index == 0 ? null : index == 1 ? "背景" : "アクセント")),
                SampleSettings.Check("カスタムタブを表示", true, value => SetAll(control => control.ShowCustomTabs = value)),
                SampleSettings.Check("代表色を表示", true, value => SetAll(control => control.ShowRepresentativeTab = value)),
                SampleSettings.Check("色名タブを表示", true, value => SetAll(control => control.ShowNamedColorTab = value)),
                SampleSettings.Check("テーマカラータブを表示", true, value => SetAll(control => control.ShowThemeColorTab = value)),
                SampleSettings.Check("Picker タブを表示", true, value => SetAll(control => control.ShowPickerTab = value)),
                SampleSettings.Choice(
                    "代表色の表示",
                    ["リスト表示", "タイル表示"],
                    1,
                    index => SetAll(control => control.RepresentativeViewMode =
                        index == 0 ? ColorSelectorViewMode.List : ColorSelectorViewMode.SwatchGrid)),
                SampleSettings.Choice(
                    "色名の表示",
                    ["リスト表示", "タイル表示"],
                    0,
                    index => SetAll(control => control.NamedViewMode =
                        index == 0 ? ColorSelectorViewMode.List : ColorSelectorViewMode.SwatchGrid)),
                SampleSettings.Check("単独タブの題名を表示", true, value => SetAll(control => control.ShowTabTitles = value)),
                SampleSettings.Check("カスタムタブを追加", false, value =>
                {
                    baseCustomTabs = value;
                    ApplyCustomTabs();
                }),
                SampleSettings.Check("20 列の格子タブを追加", false, value =>
                {
                    wideGridTab = value;
                    ApplyCustomTabs();
                }),
                SampleSettings.Check("設定タブ（歯車）を表示", true, value => SetAll(control => control.ShowSettingsTab = value)),
                SampleSettings.Check("設定タブの並び替えを許可", true, value => SetAll(control => control.AllowTabReorder = value)),
                SampleSettings.Choice(
                    "タブの並び順（API）",
                    ["既定", "Picker 先頭", "色名 先頭", "カスタム 先頭"],
                    0,
                    index => SetAll(control => control.TabOrder = ResolveTabOrder(index))),
                SampleSettings.Slider("文字サイズ", 12, 8, 24, 1, true, value =>
                {
                    foreach (var control in _controls)
                    {
                        control.TextFontSize = value;
                    }
                }),
                SampleSettings.Check("入力が無効なら枠線を赤くする", false, value =>
                {
                    foreach (var control in _controls)
                    {
                        control.HighlightBorderOnError = value;
                    }
                }),
                SampleSettings.Text("ログ接頭辞", "[ColorSelector]", value =>
                {
                    foreach (var control in _controls)
                    {
                        control.LogPrefix = value;
                    }
                }),
            },
        };

        // ── サンプル設定（サンプル固有の操作） ──
        var samples = new StackPanel
        {
            Spacing = 6,
            Children =
            {
                SampleSettings.LogLevel(_logging),
                SampleSettings.Choice(
                    "ウィンドウの大きさ",
                    ["既定（1400×900）", "狭い（600×520）", "低い（1400×520）"],
                    0,
                    ApplyWindowSize),
                SampleSettings.Choice(
                    "ウィンドウの位置",
                    ["既定", "画面の右下へ寄せる"],
                    0,
                    ApplyWindowPosition),
                SampleSettings.Buttons(("テスト ログを出力（非同期）", () => logger.LogInformation("テスト ログ（非同期）"))),
                new TextBlock
                {
                    Text = "入力できる形: 色名（Red）/ 16 進（#RRGGBB・#AARRGGBB）/ 不透明度（Red+50%）。 無効な入力はフォーカスを外すと戻ります。",
                    FontSize = 11,
                    TextWrapping = TextWrapping.Wrap,
                },
                SampleSettings.Buttons(("保存値を初期値へ戻す", ResetValues)),
                SampleSettings.Buttons(("タブ設定を消去（Tag 共有を初期化）", ResetTabSettings)),
                SampleSettings.Buttons(
                    ("先頭をテーマ色へ（SelectedThemeColor）", () => _controls[0].SelectedThemeColor = ColorSelectorControl.ThemeColorKeys[0]),
                    ("テーマ色名を解決（TryResolveThemeColor）", () =>
                        _status.Text = ColorSelectorControl.ThemeColorKeys[0] is var key && _controls[0].TryResolveThemeColor(key, out var hex)
                            ? $"テーマ色の解決: {key} = {hex}"
                            : $"テーマ色の解決に失敗: {key}"),
                    ("テーマ色の一覧を状態へ（ThemeColorKeys）", () =>
                        _status.Text = $"テーマ色 {ColorSelectorControl.ThemeColorKeys.Count} 件: {string.Join(", ", ColorSelectorControl.ThemeColorKeys.Take(6))} …")),
                _status,
                _error,
            },
        };

        var content = new ScrollViewer
        {
            // 狭いウィンドウでも横スクロールで入力欄の右端（展開ボタン）へ届くようにする
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = new StackPanel
            {
                Spacing = 12,
                Children =
                {
                    new TextBlock { Text = "色選択コントロール（AvaloniaUI）", FontSize = 16 },
                    new Border
                    {
                        Child = rows,
                        Padding = new Thickness(12),
                        BorderThickness = new Thickness(1),
                        BorderBrush = new SolidColorBrush(Color.FromRgb(0x50, 0x50, 0x50)),
                    },
                    new TextBlock { Text = "プレビュー（枠線 = 1 番目 / 背景 = 2 番目の色）", FontSize = 11 },
                    _preview,
                },
            },
        };

        contentScroll = content;
        var log = new SampleLogPanel(_logging.Buffer);
        Content = SampleShell.CreateContent(properties, methodSettings: null, samples, content, log);
        Closed += (_, _) => _logging.Dispose();

        UpdateStatus();
    }

    /// <summary>保存値を初期値へ戻す。</summary>
    private void ResetValues()
    {
        for (var i = 0; i < s_items.Length; i++)
        {
            _values[i] = s_items[i].Initial;
            _controls[i].SelectedColor = s_items[i].Initial;
        }

        UpdateStatus();
    }

    /// <summary>検証の状態だけを更新する（入力のたびに呼ぶ）。</summary>
    /// <remarks>生成の途中（未作成の項目がある状態）でも呼ばれるため、未作成の項目は読み飛ばす。</remarks>
    private void UpdateError()
    {
        _error.Text = _controls.Any(static control => control is { HasValidationError: true })
            ? "無効な入力があります（保存前に直してください）。"
            : string.Empty;
    }

    /// <summary>状態の表示とプレビューを更新する。</summary>
    private void UpdateStatus()
    {
        _status.Text = "保存値: " + string.Join(" / ", _values);
        _error.Text = _values.Any(value => !ColorValidation.IsValid(value))
            ? "無効な入力があります（保存前に直してください）。"
            : string.Empty;

        if (ColorString.TryParse(_values[0], out var border, out _))
        {
            _preview.BorderBrush = new SolidColorBrush(ToAvalonia(border));
        }

        if (ColorString.TryParse(_values[1], out var background, out _))
        {
            _preview.Background = new SolidColorBrush(ToAvalonia(background));
        }
    }

    /// <summary>コアの色を Avalonia の色へ写す。</summary>
    /// <param name="color">コアの色。</param>
    /// <returns>Avalonia の色。</returns>
    private static Color ToAvalonia(DrawingColor color) => Color.FromArgb(color.A, color.R, color.G, color.B);

    /// <summary>すべてのコントロールへ同じ設定を書く。</summary>
    /// <param name="apply">設定する処理。</param>
    private void SetAll(Action<ColorSelectorControl> apply)
    {
        foreach (var control in _controls)
        {
            apply(control);
        }
    }

    /// <summary>Tag ごとの共有タブ設定を消去する（同じ Tag のコントロールは通知を受けて既定へ戻る）。</summary>
    private void ResetTabSettings()
    {
        ColorSelectorTabSettingsStore.Clear();
        _logging.Logger.LogInformation("タブ設定を消去しました。");
    }

    /// <summary>API のタブの基準の並び順の選択肢から <see cref="ColorSelectorControl.TabOrder"/> を返す。</summary>
    /// <param name="index">選択肢の番号。</param>
    /// <returns>基準の並び順（空は既定の並び順）。</returns>
    private static string[] ResolveTabOrder(int index) => index switch
    {
        1 => [ColorSelectorTabKeys.Picker, ColorSelectorTabKeys.Representative, ColorSelectorTabKeys.Named, ColorSelectorTabKeys.Theme],
        2 => [ColorSelectorTabKeys.Named, ColorSelectorTabKeys.Representative, ColorSelectorTabKeys.Theme, ColorSelectorTabKeys.Picker],
        3 =>
        [
            ColorSelectorTabKeys.Custom("枠線"),
            ColorSelectorTabKeys.Custom("内側"),
            ColorSelectorTabKeys.Representative,
            ColorSelectorTabKeys.Named,
            ColorSelectorTabKeys.Theme,
            ColorSelectorTabKeys.Picker,
        ],
        _ => [],
    };

    /// <summary>20 列の格子タブ（■ を 20 列 × 3 行に並べる。 一覧の幅が親ウィンドウより広がることを確かめる）。</summary>
    private static ColorSelectorCustomTab s_wideGridTab { get; } = CreateWideGridTab();

    /// <summary>20 列の格子タブを作る。</summary>
    /// <returns>20 列 × 3 行（60 色）の格子タブ。</returns>
    private static ColorSelectorCustomTab CreateWideGridTab()
    {
        const int ItemCount = 60;
        var items = new ColorSelectorCustomColor[ItemCount];
        for (var i = 0; i < items.Length; i++)
        {
            var color = FromHsv(i * 360.0 / ItemCount, 0.85, 0.95);
            items[i] = new ColorSelectorCustomColor($"色 {i + 1}", ColorString.ToArgbHex(color));
        }

        return new ColorSelectorCustomTab("20 列", items, 20);
    }

    /// <summary>HSV から色を作る。</summary>
    /// <param name="hue">色相（度。 0 以上 360 未満）。</param>
    /// <param name="saturation">彩度（0 以上 1 以下）。</param>
    /// <param name="value">明度（0 以上 1 以下）。</param>
    /// <returns>RGB の色。</returns>
    private static DrawingColor FromHsv(double hue, double saturation, double value)
    {
        var chroma = value * saturation;
        var x = chroma * (1 - Math.Abs(((hue / 60) % 2) - 1));
        var offset = value - chroma;
        var (r, g, b) = (int)(hue / 60) switch
        {
            0 => (chroma, x, 0.0),
            1 => (x, chroma, 0.0),
            2 => (0.0, chroma, x),
            3 => (0.0, x, chroma),
            4 => (x, 0.0, chroma),
            _ => (chroma, 0.0, x),
        };
        return DrawingColor.FromArgb(
            255,
            (int)Math.Round((r + offset) * 255),
            (int)Math.Round((g + offset) * 255),
            (int)Math.Round((b + offset) * 255));
    }

    /// <summary>カスタム タブの定義。</summary>
    /// <remarks>複数のカスタム タブを同時に表示できることを確認する。</remarks>
    private static IReadOnlyList<ColorSelectorCustomTab> s_customTabs { get; } =
    [
        new ColorSelectorCustomTab("枠線", [
            new ColorSelectorCustomColor("黒", "#FF000000"),
            new ColorSelectorCustomColor("濃い灰色", "#FF404040"),
            new ColorSelectorCustomColor("灰色", "#FF808080"),
            new ColorSelectorCustomColor("薄い灰色", "#FFC0C0C0"),
            new ColorSelectorCustomColor("白", "#FFFFFFFF"),
            new ColorSelectorCustomColor("赤", "#FFDC2626"),
            new ColorSelectorCustomColor("橙", "#FFEA580C"),
            new ColorSelectorCustomColor("黄", "#FFEAB308"),
            new ColorSelectorCustomColor("黄緑", "#FF65A30D"),
            new ColorSelectorCustomColor("緑", "#FF16A34A"),
            new ColorSelectorCustomColor("青緑", "#FF0D9488"),
            new ColorSelectorCustomColor("水色", "#FF0284C7"),
            new ColorSelectorCustomColor("青", "#FF2563EB"),
            new ColorSelectorCustomColor("紫", "#FF7C3AED"),
            new ColorSelectorCustomColor("桃", "#FFDB2777"),
            new ColorSelectorCustomColor("茶", "#FF92400E"),
        ], 8),
        new ColorSelectorCustomTab("内側", [
            new ColorSelectorCustomColor("黒", "#FF000000"),
            new ColorSelectorCustomColor("赤", "#FFDC2626"),
            new ColorSelectorCustomColor("青", "#FF2563EB"),
        ]),
    ];
}
