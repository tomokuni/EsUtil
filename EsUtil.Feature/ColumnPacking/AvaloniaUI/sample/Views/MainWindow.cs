using System.Collections.ObjectModel;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using EsUtil.SampleKit.AvaloniaUI;
using Microsoft.Extensions.Logging;


namespace EsUtil.Feature.ColumnPacking.AvaloniaUI.Sample.Views;

/// <summary>サンプルのメイン ウィンドウ（<see cref="ColumnPackingPanel"/> の使い方を示す）。</summary>
/// <remarks>
/// <b>示すこと</b>: <see cref="DualSourceItemsPanel.SetItems"/>（データ）と直接の子（コードで足した要素）を<br/>
/// 同時に並べられること、<see cref="ColumnPackingPanel.ColumnLimit"/> と余白で配置が変わること、<br/>
/// レイアウト結果（<see cref="ColumnPackingPanel.LayoutMinHeight"/> など）が依存関係プロパティとして読めること。<br/>
/// <b>配置</b>: サンプル共通の <see cref="SampleShell"/>（左: 設定 / 右上: パネル / 右下: ログ）を使う。
/// </remarks>
public sealed class MainWindow : Window
{
    /// <summary>項目を生成するときの名前の一覧。</summary>
    private static readonly string[] s_labels =
    [
        "丸括弧", "角括弧", "波括弧", "引用符", "カンマ", "ピリオド",
        "コロン", "セミコロン", "不等号", "イコール", "プラス", "マイナス",
        "はてな", "感嘆符", "シャープ", "ドル", "パーセント", "アンパサンド",
        "アスタリスク", "スラッシュ",
    ];

    /// <summary>タイルの文字色。</summary>
    /// <remarks>
    /// <b>文字色も固定する理由</b>: タイルの地色は明るい色で固定している。 文字色をテーマの既定（ダークでは白）に任せると、
    /// 明るい地色の上で読めなくなる。
    /// </remarks>
    private static readonly SolidColorBrush s_tileTextBrush = new(Color.FromArgb(0xFF, 0x20, 0x20, 0x20));

    /// <summary>データから子を作るときの見た目（データ駆動の子は青、直接の子は橙）。</summary>
    /// <remarks>
    /// XAML を使わないサンプルのため、テンプレートはコードで作る（<c>DataContext</c> に項目が入る）。
    /// </remarks>
    private static readonly IDataTemplate s_itemTemplate = new FuncDataTemplate<SampleItem>(
        static (item, _) => new Border
        {
            Height = item?.Height ?? 0,
            Background = new SolidColorBrush(Color.FromArgb(0xFF, 0xE8, 0xF0, 0xFE)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0xFF, 0x1E, 0x88, 0xE5)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Child = new TextBlock
            {
                Text = item?.Label ?? string.Empty,
                Foreground = s_tileTextBrush,
                Margin = new Thickness(8, 4, 8, 4),
                VerticalAlignment = VerticalAlignment.Center,
            },
        },
        supportsRecycling: false);

    /// <summary>ログ（Serilog + 非同期表示）。</summary>
    private readonly SampleLogging _logging = new();

    /// <summary>列を並べるパネル（レイアウト結果の表示付き）。</summary>
    private readonly ColumnPackingPanel _panel = new() { ColumnLimit = 10, RowSpace = 8, ColumnSpace = 8 };

    /// <summary>レイアウト結果の表示。</summary>
    private readonly TextBlock _status = new() { FontSize = 11, TextWrapping = TextWrapping.Wrap, Text = "待機中..." };

    /// <summary>並べる項目（<see cref="DualSourceItemsPanel.SetItems"/> へ渡すデータ）。</summary>
    private readonly ObservableCollection<SampleItem> _items = [];

    /// <summary>並べる項目の数。</summary>
    private int _itemCount = 20;

    /// <summary>メイン ウィンドウを初期化する。</summary>
    public MainWindow()
    {
        var logger = _logging.Logger;
        logger.LogInformation("サンプルを起動しました。");

        // パネルのログをログ領域へ流す（プロパティ変更は Information、レイアウト結果の変化は Debug）
        _panel.Logger = logger;
        _panel.LogPrefix = "[ColumnPacking]";

        // 順序が重要: ItemTemplate を先に設定する（この時点の子は再構築で消えるため、直接の子はその後に足す）。
        // その後に直接の子を足し、SetItems でデータを渡す（初回の再構築で「直接の子」として保存される）
        _panel.ItemTemplate = s_itemTemplate;
        _panel.Children.Add(CreateDirectChild("直接の子 A", 56));
        _panel.Children.Add(CreateDirectChild("直接の子 B", 72));

        RebuildItems();

        var contentArea = new ScrollViewer
        {
            Content = _panel,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
        };

        // ── プロパティ設定（対象コントロールの公開プロパティ。 並びは他 UI と共通） ──
        var properties = new StackPanel
        {
            Spacing = 6,
            Children =
            {
                SampleSettings.Slider("列の上限", 10, 1, 16, 1, true, value => _panel.ColumnLimit = (int)value),
                SampleSettings.Slider("行間", 8, 0, 24, 1, true, value => _panel.RowSpace = value),
                SampleSettings.Slider("列間", 8, 0, 24, 1, true, value => _panel.ColumnSpace = value),
                SampleSettings.Choice("配置の方法", ["貪欲法", "動的計画法", "二分探索"], 2, index =>
                    _panel.Algorithm = index switch
                    {
                        1 => ColumnPackingAlgorithm.DynamicProgramming,
                        2 => ColumnPackingAlgorithm.BinarySearch,
                        _ => ColumnPackingAlgorithm.Greedy,
                    }),
                // データから作った子と直接の子（コードで足した要素）の並び順を切り替える
                SampleSettings.Check("直接の子を後ろに置く", true, value => _panel.IsItemsSourceFirst = value),
                SampleSettings.Text("ログ接頭辞", "[ColumnPacking]", value => _panel.LogPrefix = value),
            },
        };

        // ── API操作（対象コントロールのメソッド実行） ──
        var methods = new StackPanel
        {
            Spacing = 6,
            Children =
            {
                SampleSettings.Buttons(
                    ("項目を再設定（SetItems）", RebuildItems),
                    // 100 件以上を一度に並べる（例外が出ないことを画面から確かめる）
                    ("項目を 200 件にする（SetItems）", UseManyItems)),
            },
        };

        // ── サンプル設定（サンプルアプリの外観と状態） ──
        var samples = new StackPanel
        {
            Spacing = 6,
            Children =
            {
                SampleSettings.LogLevel(_logging),
                SampleSettings.Number("アイテム数", _itemCount, 1, 200, 1, true, value =>
                {
                    _itemCount = (int)value;
                    RebuildItems();
                }),
                SampleSettings.Buttons(
                    ("レイアウト結果をログへ出力", LogLayout),
                    ("テスト ログを出力（非同期）", () => logger.LogInformation("テスト ログ（非同期）"))),
                _status,
            },
        };

        var log = new SampleLogPanel(_logging.Buffer);
        var window = SampleShell.Create(
            "ColumnPacking サンプル (AvaloniaUI)", properties, methods, samples, contentArea, log);
        Content = window.Content;
        Title = window.Title;
        Width = window.Width;
        Height = window.Height;
        MinWidth = window.MinWidth;
        MinHeight = window.MinHeight;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        SizeChanged += (_, _) => UpdateStatus();

        // 設定（列の上限・間隔・配置の方法）を変えるとサイズは変わらずに再レイアウトされる。
        // レイアウト後に結果を読み直さないと、表示が古い値のまま残る。
        _panel.LayoutResultChanged += (_, _) => UpdateStatus();
        UpdateStatus();
        Closed += (_, _) => _logging.Dispose();

        return;

        // 100 件以上を並べる（例外が出ず、スクロールなしで配置が完了することを確かめる）
        void UseManyItems()
        {
            _itemCount = 200;
            RebuildItems();
            // 子を作り直した後にもう一度配置を要求する（作り直しの途中では再レイアウトが起きないことがある）
            _panel.InvalidateMeasure();
            _status.Text = $"項目を 200 件にしました。 "
                + $"ItemsSource={(_panel.ItemsSource is null ? "null" : "設定済み")}";
        }

        // 項目を作り直す（データ側だけを差し替える。 直接の子は初回の SetItems で保存済み）
        void RebuildItems()
        {
            _items.Clear();
            foreach (var item in CreateItems(_itemCount))
            {
                _items.Add(item);
            }

            // 依存関係プロパティ（ItemsSource）を介さない入口へ渡す（保持するリストをそのまま並べる）
            _panel.SetItems(_items);

            UpdateStatus();
        }

        // レイアウト結果をログへ出力する（公開プロパティの値だけを 1 行で出す）
        void LogLayout()
        {
            if (_panel.LayoutMinHeight is not { } minHeight)
            {
                _logging.Logger.LogInformation("レイアウトはまだ確定していません。");
                return;
            }

            var usedWidth = _panel.LayoutUsedWidth ?? 0;
            var columns = _panel.LayoutColumnCount ?? 0;
            var segments = _panel.LayoutColumnSegments;
            var text = string.Create(
                CultureInfo.InvariantCulture,
                $"レイアウト結果: MinHeight={minHeight:F1} UsedWidth={usedWidth:F1} 列数={columns} ColumnSegments={segments}");
            _logging.Logger.Log(LogLevel.Information, default, text, null, static (state, _) => state);
        }

        // レイアウト結果を画面へ出す
        void UpdateStatus()
        {
            _status.Text = _panel.LayoutMinHeight is { } minHeight
                ? string.Create(
                    CultureInfo.InvariantCulture,
                    $"最小の高さ: {minHeight:F1} / 使用幅: {_panel.LayoutUsedWidth:F1} / 列数: {_panel.LayoutColumnCount} / 列の区切り: {_panel.LayoutColumnSegments}" + $" / ItemsSource={(_panel.ItemsSource is null ? "null" : "設定済み")}")
                : "レイアウトはまだ確定していません。";
        }
    }

    /// <summary>指定した件数の項目を作る（高さは 40〜96 DIP で巡回させる）。</summary>
    /// <param name="count">作る件数。</param>
    /// <returns>作った項目。</returns>
    private static ObservableCollection<SampleItem> CreateItems(int count)
    {
        var items = new ObservableCollection<SampleItem>();
        for (var index = 0; index < count; index++)
        {
            var label = string.Create(
                CultureInfo.InvariantCulture,
                $"{s_labels[index % s_labels.Length]} {index + 1}");
            items.Add(new SampleItem(label, 40 + ((index % 8) * 8)));
        }

        return items;
    }

    /// <summary>項目と一緒に並べる直接の子を作る。</summary>
    /// <param name="text">表示する文言。</param>
    /// <param name="height">高さ（DIP）。</param>
    /// <returns>作った要素。</returns>
    private static Border CreateDirectChild(string text, double height)
        => new()
        {
            Height = height,
            Background = new SolidColorBrush(Color.FromArgb(0xFF, 0xFF, 0xF3, 0xE0)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0xFF, 0xFB, 0x8C, 0x00)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Child = new TextBlock
            {
                Text = text,
                Foreground = s_tileTextBrush,
                Margin = new Thickness(8, 4, 8, 4),
                VerticalAlignment = VerticalAlignment.Center,
            },
        };
}
