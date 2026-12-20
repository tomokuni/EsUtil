using System.ComponentModel;
using Aprillz.MewUI;
using EsUtil.Feature.ColorSelector;
using Aprillz.MewUI.Controls;
using EsUtil.Platform.Core;
using EsUtil.Platform.Core.Native.Win;
using EsUtil.Platform.Core.Palette;
using EsUtil.Ui.MewUI.SampleKit;
using Microsoft.Extensions.Logging;
using DrawingColor = System.Drawing.Color;
using MewColor = Aprillz.MewUI.Color;
using EsUtil.Feature.ColorSelector.Core.Tabs;

namespace EsUtil.Ui.MewUI.ColorSelector.Sample.Views;

/// <summary>色選択コントロールの動作確認ウィンドウを組み立てる。</summary>
/// <remarks>
/// <b>確認できること</b>: 色名・16 進・不透明度 % の入力、一覧からの選択、カラーピッカー、入力の検証、
/// 並び順の切り替え、保存値（<c>#AARRGGBB</c>）の受け取り。<br/>
/// <b>配置</b>: サンプル共通の <see cref="SampleShell"/>（左: 設定 / 右上: 入力欄とプレビュー / 右下: ログ）を使う。
/// </remarks>
internal static class MainWindow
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

    /// <summary>タブの設定を共有する TabSettingsGroup（先頭 2 行で共有する）。</summary>
    private const string SharedTabSettingsGroup = "sample-shared";

    /// <summary>タブの設定を共有しない行の TabSettingsGroup（先頭 2 行とは別のグループ）。 4 行目は設定しない（null）。</summary>
    private const string OtherTabSettingsGroup = "sample-other";

    /// <summary>ウィンドウを組み立てる。</summary>
    /// <returns>生成したウィンドウ。</returns>
    public static Window Create()
    {
        // ── ログ（Serilog。 非同期に表示する） ──
        var logging = new SampleLogging();
        var log = new SampleLogPanel(logging.Buffer);
        var logger = logging.Logger;
        logger.LogInformation("サンプルを起動しました。");

        var preview = new Border
        {
            Height = 64,
            BorderThickness = 1,
            BorderBrush = MewColor.FromRgb(0x80, 0x80, 0x80),
        };
        var status = new TextBlock().Text(string.Empty).FontSize(11);
        var error = new TextBlock().Text(string.Empty).FontSize(11);
        error.Foreground = MewColor.FromRgb(0xD0, 0x20, 0x20);

        // 「選択色」は 1 番目のコントロールの状態を映す（利用者がコントロール側で色を変えたら表示も追随する）。
        // 行から設定した値を書き戻すと入力中の文字が置き換わるため、その往復だけは反映しない
        var applyingFromRow = false;
        SampleField? selectedColorRow = null;

        // サンプル ウィンドウの操作（一覧の配置と幅を確かめるため、大きさと画面の位置を変えられるようにする）
        Window? window = null;
        ScrollViewer? contentScroll = null;
        Point? initialWindowPosition = null;

        void ScrollContent(bool toEnd)
        {
            if (contentScroll is null || Application.Current is not { } app || app.Dispatcher is not { } dispatcher)
            {
                return;
            }

            // 大きさの変更がレイアウトへ反映されてから寄せる
            dispatcher.BeginInvoke(
                DispatcherPriority.Background,
                () => dispatcher.BeginInvoke(
                    DispatcherPriority.Background,
                    () =>
                    {
                        var max = Math.Max(0, contentScroll.ExtentWidth - contentScroll.ViewportWidth);
                        contentScroll.SetScrollOffsets(toEnd ? max : 0, contentScroll.VerticalOffset);
                    }));
        }

        void ApplyWindowSize(int index)
        {
            if (window is null)
            {
                return;
            }

            var narrow = index == 1;
            var low = index == 2;
            window.WindowSize = narrow
                ? WindowSize.Resizable(NarrowWidth, NarrowHeight, 0, 0)
                : low
                    ? WindowSize.Resizable(DefaultWidth, NarrowHeight, 900, 0)
                    : WindowSize.Resizable(DefaultWidth, DefaultHeight, 900, 600);
            ScrollContent(narrow);
        }

        void ApplyWindowPosition(int index)
        {
            if (window is null)
            {
                return;
            }

            if (index != 1)
            {
                if (initialWindowPosition is { } original)
                {
                    window.MoveTo(original.X, original.Y);
                }

                return;
            }

            initialWindowPosition ??= window.Position;
            if (!OperatingSystem.IsWindows()
                || WinMonitorWorkArea.GetWorkArea(window.Handle) is not { } workArea)
            {
                return;
            }

            var scale = window.DpiScale > 0 ? window.DpiScale : 1;
            var frameWidth = 0;
            var frameHeight = 0;
            try
            {
                (frameWidth, frameHeight) = new WinWindowFrame().GetSize(EsWindow.FromHandle(window.Handle));
            }
            catch (Win32Exception)
            {
                // 枠を測れない場合はクライアント領域だけで寄せる
            }

            var outerWidth = (window.ClientSize.Width * scale) + frameWidth;
            var outerHeight = (window.ClientSize.Height * scale) + frameHeight;
            window.MoveTo(
                (workArea.X + workArea.Width - outerWidth) / scale,
                (workArea.Y + workArea.Height - outerHeight) / scale);
        }

        var values = new string[s_items.Length];
        var controls = new ColorSelectorControl[s_items.Length];
        var rows = new StackPanel().Vertical().Spacing(8);

        for (var i = 0; i < s_items.Length; i++)
        {
            var (label, initial) = s_items[i];
            values[i] = initial;

            string? tabSettingsGroup = i < 2 ? SharedTabSettingsGroup : i == 2 ? OtherTabSettingsGroup : null;
            var control = new ColorSelectorControl
            {
                SelectedColor = initial,
                Width = RowWidth,
                Logger = logger,
                LogPrefix = "[ColorSelector]",
                TabSettingsGroup = tabSettingsGroup,
            };
            controls[i] = control;
            var index = i;
            control.SelectedColorChanged += (_, _) =>
            {
                values[index] = control.SelectedColor;
                if (index == 0 && !applyingFromRow)
                {
                    selectedColorRow?.SetText(control.SelectedColor);
                }

                UpdateStatus(status, error, values, preview);
            };
            // 同じ色を選び直したときも発生する（ColorApplied の公開イベント）
            control.ColorApplied += (_, _) => status.Text = $"確定: {control.SelectedColor}（テーマ色: {control.SelectedThemeColor ?? "なし"}）";

            rows.Children(LabelRow(label, control));
        }

        // ── プロパティ設定（対象コントロールの公開プロパティ。 並びは他 UI と共通） ──
        selectedColorRow = SampleSettings.TextRow("選択色", s_items[0].Initial, value =>
        {
            applyingFromRow = true;
            try
            {
                controls[0].SelectedColor = value;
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

            foreach (var control in controls)
            {
                control.CustomTabs = tabs;
            }
        }

        var properties = new StackPanel().Vertical().Spacing(6).Children(
            selectedColorRow.Element,
            SampleSettings.Choice(
                "並び順",
                ["色相順", "色名順"],
                0,
                index =>
                {
                    var mode = index == 1 ? ColorSortMode.ByName : ColorSortMode.ByHue;
                    foreach (var control in controls)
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
                    foreach (var control in controls)
                    {
                        control.TextFormat = format;
                    }
                }),
            SampleSettings.Choice(
                "選択中のテーマ色",
                ["なし", "背景", "アクセント"],
                0,
                index =>
                {
                    var key = index == 0 ? null : index == 1 ? "背景" : "アクセント";
                    foreach (var control in controls)
                    {
                        control.SelectedThemeColor = key;
                    }
                }),
            SampleSettings.Check("カスタムタブを表示", true, value =>
            {
                foreach (var control in controls)
                {
                    control.ShowCustomTabs = value;
                }
            }),
            SampleSettings.Check("代表色を表示", true, value =>
            {
                foreach (var control in controls)
                {
                    control.ShowRepresentativeTab = value;
                }
            }),
            SampleSettings.Check("色名タブを表示", true, value =>
            {
                foreach (var control in controls)
                {
                    control.ShowNamedColorTab = value;
                }
            }),
            SampleSettings.Check("テーマカラータブを表示", true, value =>
            {
                foreach (var control in controls)
                {
                    control.ShowThemeColorTab = value;
                }
            }),
            SampleSettings.Check("Picker タブを表示", true, value =>
            {
                foreach (var control in controls)
                {
                    control.ShowPickerTab = value;
                }
            }),
            SampleSettings.Choice(
                "代表色の表示",
                ["リスト表示", "タイル表示"],
                1,
                index =>
                {
                    var mode = index == 0 ? ColorSelectorViewMode.List : ColorSelectorViewMode.SwatchGrid;
                    foreach (var control in controls)
                    {
                        control.RepresentativeViewMode = mode;
                    }
                }),
            SampleSettings.Choice(
                "色名の表示",
                ["リスト表示", "タイル表示"],
                0,
                index =>
                {
                    var mode = index == 0 ? ColorSelectorViewMode.List : ColorSelectorViewMode.SwatchGrid;
                    foreach (var control in controls)
                    {
                        control.NamedViewMode = mode;
                    }
                }),
            SampleSettings.Check("単独タブの題名を表示", true, value =>
            {
                foreach (var control in controls)
                {
                    control.ShowTabTitles = value;
                }
            }),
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
            SampleSettings.Check("設定タブ（歯車）を表示", true, value =>
            {
                foreach (var control in controls)
                {
                    control.ShowSettingsTab = value;
                }
            }),
            SampleSettings.Check("設定タブの並び替えを許可", true, value =>
            {
                foreach (var control in controls)
                {
                    control.CanReorderTabs = value;
                }
            }),
            SampleSettings.Choice(
                "タブの並び順（API）",
                ["既定", "Picker 先頭", "色名 先頭", "カスタム 先頭"],
                0,
                index =>
                {
                    var order = ResolveTabOrder(index);
                    foreach (var control in controls)
                    {
                        control.TabOrder = order;
                    }
                }),
            SampleSettings.Slider("文字サイズ", 12, 8, 24, 1, true, value =>
            {
                foreach (var control in controls)
                {
                    control.TextFontSize = value;
                }
            }),
            SampleSettings.Check("入力が無効なら枠線を赤くする", false, value =>
            {
                foreach (var control in controls)
                {
                    control.ShouldHighlightBorderOnError = value;
                }
            }),
            SampleSettings.Text("ログ接頭辞", "[ColorSelector]", value =>
            {
                foreach (var control in controls)
                {
                    control.LogPrefix = value;
                }
            }));

        // ── サンプル設定（サンプル固有の操作） ──
        var samples = new StackPanel().Vertical().Spacing(6).Children(
            SampleSettings.LogLevel(logging),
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
            SampleSettings.Buttons(
                ("テスト ログを出力（非同期）", () => logger.LogInformation("テスト ログ（非同期）"))),
            new TextBlock
            {
                Text = "入力できる形: 色名（Red）/ 16 進（#RRGGBB・#AARRGGBB）/ 不透明度（Red+50%）。 無効な入力はフォーカスを外すと戻ります。",
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
            },
            SampleSettings.Buttons(("保存値を初期値へ戻す", ResetValues)),
            SampleSettings.Buttons(("タブ設定を消去（TabSettingsGroup の共有を初期化）", ResetTabSettings)),
            SampleSettings.Buttons(
                ("先頭をテーマ色へ（SelectedThemeColor）", () => controls[0].SelectedThemeColor = ColorSelectorControl.ThemeColorKeys[0]),
                ("テーマ色名を解決（TryResolveThemeColor）", () =>
                    status.Text = ColorSelectorControl.ThemeColorKeys[0] is var key && controls[0].TryResolveThemeColor(key, out var hex)
                        ? $"テーマ色の解決: {key} = {hex}"
                        : $"テーマ色の解決に失敗: {key}"),
                ("テーマ色の一覧を状態へ（ThemeColorKeys）", () =>
                    status.Text = $"テーマ色 {ColorSelectorControl.ThemeColorKeys.Count} 件: {string.Join(", ", ColorSelectorControl.ThemeColorKeys.Take(6))} …")),
            status,
            error);

        var content = new StackPanel().Vertical().Spacing(12).Children(
            new TextBlock().Text("色選択コントロール（MewUI）").FontSize(16),
            new Border
            {
                Child = rows,
                Padding = new Thickness(12),
                BorderThickness = 1,
                BorderBrush = MewColor.FromRgb(0x50, 0x50, 0x50),
            },
            new TextBlock().Text("プレビュー（枠線 = 1 番目 / 背景 = 2 番目の色）").FontSize(11),
            preview);

        // 狭いウィンドウでも横スクロールで入力欄の右端（展開ボタン）へ届くようにする
        contentScroll = new ScrollViewer { HorizontalScroll = ScrollMode.Auto, VerticalScroll = ScrollMode.Auto };
        contentScroll.Content(content);
        window = SampleShell.Create(
            "ColorSelector サンプル (MewUI)",
            properties,
            methodSettings: null,
            samples,
            contentScroll,
            log);
        window.Closed += () => logging.Dispose();

        UpdateStatus(status, error, values, preview);
        return window;

        // 保存値を初期値へ戻す
        void ResetValues()
        {
            for (var i = 0; i < s_items.Length; i++)
            {
                values[i] = s_items[i].Initial;
                controls[i].SelectedColor = s_items[i].Initial;
            }

            UpdateStatus(status, error, values, preview);
        }

        // TabSettingsGroup ごとの共有タブ設定を消去する（同じ TabSettingsGroup のコントロールは通知を受けて既定へ戻る）
        void ResetTabSettings()
        {
            ColorSelectorTabSettingsStore.Clear();
            logger.LogInformation("タブ設定を消去しました。");
        }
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
            ColorSelectorTabKeys.CreateCustom("枠線"),
            ColorSelectorTabKeys.CreateCustom("内側"),
            ColorSelectorTabKeys.Representative,
            ColorSelectorTabKeys.Named,
            ColorSelectorTabKeys.Theme,
            ColorSelectorTabKeys.Picker,
        ],
        _ => [],
    };

    /// <summary>ラベルとコントロールを横に並べる。</summary>
    /// <param name="label">ラベル。</param>
    /// <param name="control">コントロール。</param>
    /// <returns>並べた要素。</returns>
    private static StackPanel LabelRow(string label, ColorSelectorControl control)
        => new StackPanel().Horizontal().Spacing(8).Children(
            new TextBlock().Text(label).Width(LabelWidth).VerticalAlignment(VerticalAlignment.Center),
            control);

    /// <summary>状態の表示とプレビューを更新する。</summary>
    /// <param name="status">保存値の表示。</param>
    /// <param name="error">エラーの表示。</param>
    /// <param name="values">各項目の保存値。</param>
    /// <param name="preview">プレビュー。</param>
    private static void UpdateStatus(TextBlock status, TextBlock error, string[] values, Border preview)
    {
        status.Text = "保存値: " + string.Join(" / ", values);
        error.Text = values.Any(value => !ColorValidation.IsValid(value))
            ? "無効な入力があります（保存前に直してください）。"
            : string.Empty;

        if (ColorString.TryParse(values[0], out var border, out _))
        {
            preview.BorderBrush = ToMew(border);
        }

        if (ColorString.TryParse(values[1], out var background, out _))
        {
            preview.Background = ToMew(background);
        }
    }

    /// <summary>コアの色を MewUI の色へ写す。</summary>
    /// <param name="color">コアの色。</param>
    /// <returns>MewUI の色。</returns>
    private static MewColor ToMew(DrawingColor color) => MewColor.FromArgb(color.A, color.R, color.G, color.B);

    /// <summary>20 列の格子タブ（■ を 20 列 × 3 行に並べる。 一覧の幅が親ウィンドウより広がることを確かめる）。</summary>
    private static readonly ColorSelectorCustomTab s_wideGridTab = CreateWideGridTab();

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
    private static readonly IReadOnlyList<ColorSelectorCustomTab> s_customTabs =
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
