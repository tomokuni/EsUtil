using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using EsUtil.Feature.Marquee;
using EsUtil.Feature.SelectionOverlay;
using EsUtil.Ui.AvaloniaUI.CropView.Sample.Imaging;
using EsUtil.Ui.AvaloniaUI.Interop.Imaging;
using EsUtil.Ui.AvaloniaUI.SampleKit;
using Microsoft.Extensions.Logging;

namespace EsUtil.Ui.AvaloniaUI.CropView.Sample.Views;

/// <summary>CropView の動作確認ウィンドウ。</summary>
/// <remarks>
/// <b>確認できること</b>: 画像の表示とズーム・選択矩形・ルーペ・表示スイッチの切替・付加情報ラベル。<br/>
/// テスト画像は <see cref="TestImageFactory"/> が生成する（外部ファイルを必要としない）。<br/>
/// <b>配置</b>: サンプル共通の <see cref="SampleShell"/>（左: 設定 / 右上: 画像 / 右下: ログ）を使う。
/// </remarks>
public sealed class MainWindow : Window
{
    /// <summary>テスト画像の幅（ピクセル）。</summary>
    private const int ImageWidth = 1600;

    /// <summary>テスト画像の高さ（ピクセル）。</summary>
    private const int ImageHeight = 1200;

    /// <summary>ログ（Serilog + 非同期表示）。</summary>
    private readonly SampleLogging _logging = new();

    /// <summary>テスト画像。</summary>
    private readonly EsUtil.Platform.Core.Imaging.EsReadOnlyBitmap _source = TestImageFactory.Create(ImageWidth, ImageHeight);

    /// <summary>テスト画像の表示用アダプタ。</summary>
    private readonly EsBitmapAdapter _adapter;

    /// <summary>CropView コントロール。</summary>
    private readonly CropViewControl _view = new();

    /// <summary>状態の表示。</summary>
    private readonly TextBlock _status = new() { FontSize = 11, TextWrapping = TextWrapping.Wrap, Text = "待機中..." };

    /// <summary>メイン ウィンドウを初期化する。</summary>
    public MainWindow()
    {
        var logger = _logging.Logger;
        logger.LogInformation("サンプルを起動しました。");

        _adapter = new EsBitmapAdapter(_source);
        _view.Source = _adapter;
        _view.Logger = logger;
        _view.LogPrefix = "[CropView]";
        _view.OperationTextProvider = () => "確定: Enter / キャンセル: Escape";
        _view.InfoTextProvider = () => "CropView（サンプル）";
        _view.ConfirmRequested += (_, e) =>
        {
            _status.Text = string.Create(CultureInfo.InvariantCulture, $"確定: {e.SelectionSourceRect}");
            logger.LogInformation("確定要求を受け取りました。");
        };
        _view.CancelRequested += (_, _) =>
        {
            _status.Text = "キャンセル要求を受け取りました。";
            logger.LogInformation("キャンセル要求を受け取りました。");
        };
        _view.ZoomChanged += (_, _) => UpdateStatus();
        _view.ViewportChanged += (_, _) => UpdateStatus();

        void ApplyOptions(Func<CropViewOptions, CropViewOptions> change)
            => _view.Options = change(_view.Options);

        // ── プロパティ設定（対象コントロールの公開プロパティ。 並びは他 UI と共通） ──
        var properties = new StackPanel
        {
            Spacing = 6,
            Children =
            {
                SampleSettings.Choice("動作モード", ["Crop", "AreaSelect", "None"], (int)CropViewMode.Crop, index =>
                    _view.Mode = (CropViewMode)index),
                SampleSettings.Check("選択矩形を使う", true, value => _view.IsSelectionEnabled = value),
                SampleSettings.Check("ルーペを表示", true, value => _view.ShowLoupe = value),
                SampleSettings.Slider("ルーペのオフセット", SelectionOverlayOptions.Default.LoupeOffset, 0, 64, 4, true, value =>
                    ApplyOptions(options => options with { Overlay = options.Overlay with { LoupeOffset = value } })),
                SampleSettings.Check("暗転マスクを表示", MarqueeAppearance.Default.ShowOuterMask, value =>
                    _view.MarqueeAppearance = _view.MarqueeAppearance with { ShowOuterMask = value }),
                SampleSettings.Check("操作ラベルを表示", SelectionOverlayLabelOptions.Default.ShowOperationLabel, value =>
                    ApplyOptions(options => options with { Overlay = options.Overlay with { Labels = options.Overlay.Labels with { ShowOperationLabel = value } } })),
                SampleSettings.Check("情報ラベルを表示", SelectionOverlayLabelOptions.Default.ShowInfoLabel, value =>
                    ApplyOptions(options => options with { Overlay = options.Overlay with { Labels = options.Overlay.Labels with { ShowInfoLabel = value } } })),
                SampleSettings.Check("スクロールバーを表示", true, value =>
                    _view.ZoomAppearance = _view.ZoomAppearance with { ShowScrollBars = value }),
                SampleSettings.Check("中央寄せ", true, value => _view.IsCenterAlign = value),
                SampleSettings.Text("ログ接頭辞", "[CropView]", value => _view.LogPrefix = value),
            },
        };

        // ── API操作（対象コントロールのメソッド実行） ──
        var methods = new StackPanel
        {
            Spacing = 6,
            Children =
            {
                SampleSettings.Buttons(
                    ("選択矩形を設定（SetSelection）", () => { _view.SetSelection(new Rect(100, 100, 300, 200)); }),
                    ("選択をクリア（ClearSelection）", () => _view.ClearSelection()),
                    ("確定を要求（RequestConfirm）", () => _view.RequestConfirm()),
                    ("キャンセルを要求（RequestCancel）", () => _view.RequestCancel()),
                    ("ズームイン（ZoomIn）", () => _view.ZoomIn()),
                    ("ズームアウト（ZoomOut）", () => _view.ZoomOut()),
                    ("Fit 表示（ZoomFit）", () => _view.ZoomFit()),
                    ("ルーペを破棄（ClearLoupe）", () => _view.ClearLoupe())),
            },
        };

        // ── サンプル設定（サンプルアプリの外観と状態） ──
        var samples = new StackPanel
        {
            Spacing = 6,
            Children =
            {
                SampleSettings.LogLevel(_logging),
                SampleSettings.Buttons(("テスト ログを出力（非同期）", () => logger.LogInformation("テスト ログ（非同期）"))),
                _status,
            },
        };

        var log = new SampleLogPanel(_logging.Buffer);
        var window = SampleShell.Create("CropView サンプル (AvaloniaUI)", properties, methods, samples, _view, log);
        Content = window.Content;
        Title = window.Title;
        Width = window.Width;
        Height = window.Height;
        MinWidth = window.MinWidth;
        MinHeight = window.MinHeight;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        Closed += (_, _) =>
        {
            _adapter.Dispose();
            _source.Dispose();
            _logging.Dispose();
        };

        UpdateStatus();
        return;

        // 現在のズーム状態を画面へ出す
        void UpdateStatus()
        {
            _status.Text = string.Create(
                CultureInfo.InvariantCulture,
                $"ズーム: {_view.ZoomPercent:0.#}% / Fit: {_view.IsFit} / 選択: {_view.HasSelection}");
        }
    }
}
