using System.Globalization;
using Avalonia.Controls;
using Avalonia.Media;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.AvaloniaUI.Imaging;
using EsUtil.SampleKit.AvaloniaUI;
using EsUtil.Feature.ZoomView.AvaloniaUI.Sample.Imaging;
using Microsoft.Extensions.Logging;

namespace EsUtil.Feature.ZoomView.AvaloniaUI.Sample.Views;

/// <summary>ズームビューの動作確認ウィンドウ。</summary>
/// <remarks>
/// <b>確認できること</b>: 画像の Fit 表示・⊖⊕ の段階ズーム・Ctrl+ホイールのズーム・パン・スクロールバー・外観の変更。<br/>
/// テスト画像は <see cref="TestImageFactory"/> が生成する（外部ファイルを必要としない）。<br/>
/// <b>配置</b>: サンプル共通の <see cref="SampleShell"/>（左: 設定 / 右上: ズームビュー / 右下: ログ）を使う。
/// </remarks>
public sealed class MainWindow : Window
{
    /// <summary>テスト画像の幅（ピクセル）。</summary>
    private const int ImageWidth = 1600;

    /// <summary>テスト画像の高さ（ピクセル）。</summary>
    private const int ImageHeight = 1200;

    /// <summary>ログ（Serilog + 非同期表示）。</summary>
    private readonly SampleLogging _logging = new();

    /// <summary>ズームビュー コントロール。</summary>
    private readonly ZoomViewControl _zoomView = new();

    /// <summary>テスト画像（拡大元）。</summary>
    private readonly EsReadOnlyBitmap _source;

    /// <summary>テスト画像の表示用射影。</summary>
    private readonly EsBitmapAdapter _displaySource;

    /// <summary>状態の表示。</summary>
    private readonly TextBlock _status = new() { FontSize = 11, TextWrapping = TextWrapping.Wrap, Text = "待機中..." };

    /// <summary>メイン ウィンドウを初期化する。</summary>
    public MainWindow()
    {
        var logger = _logging.Logger;
        logger.LogInformation("サンプルを起動しました。");

        _source = TestImageFactory.Create(ImageWidth, ImageHeight);
        _displaySource = new EsBitmapAdapter(_source);
        _zoomView.Source = _source;
        _zoomView.DisplaySource = _displaySource;
        _zoomView.Logger = logger;
        _zoomView.LogPrefix = "[ZoomView]";
        _zoomView.ZoomChanged += (_, _) => UpdateStatus();
        _zoomView.ViewportChanged += (_, _) => UpdateStatus();

        // ── プロパティ設定（対象コントロールの公開プロパティ。 並びは他 UI と共通） ──
        var properties = new StackPanel
        {
            Spacing = 6,
            Children =
            {
                SampleSettings.Check("スクロールバーを表示", true, value =>
                    _zoomView.Appearance = _zoomView.Appearance with { ShowScrollBars = value }),
                SampleSettings.Slider("スクロールバーの太さ", ZoomViewAppearance.DefaultScrollBarThickness, 1, 16, 1, true, value =>
                    _zoomView.Appearance = _zoomView.Appearance with { ScrollBarThickness = value }),
                SampleSettings.Slider("スクロールバーの余白", ZoomViewAppearance.DefaultScrollBarMargin, 0, 24, 1, true, value =>
                    _zoomView.Appearance = _zoomView.Appearance with { ScrollBarMargin = value }),
                SampleSettings.Slider("スクロールバーの枠の太さ", ZoomViewAppearance.DefaultScrollBarBorderThickness, 0, 4, 1, true, value =>
                    _zoomView.Appearance = _zoomView.Appearance with { ScrollBarBorderThickness = value }),
                SampleSettings.Check("中央寄せ", true, value => _zoomView.IsCenterAlign = value),
                SampleSettings.Text("ログ接頭辞", "[ZoomView]", value => _zoomView.LogPrefix = value),
            },
        };

        // ── API操作（対象コントロールのメソッド実行） ──
        var methods = new StackPanel
        {
            Spacing = 6,
            Children =
            {
                SampleSettings.Buttons(
                    ("ズームイン（ZoomIn）", () => _zoomView.ZoomIn()),
                    ("ズームアウト（ZoomOut）", () => _zoomView.ZoomOut()),
                    ("Fit 表示（ZoomFit）", () => _zoomView.ZoomFit()),
                    ("100% にする（ZoomPercent = 100）", () => _zoomView.ZoomPercent = 100)),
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
        var window = SampleShell.Create(
            "ZoomView サンプル (AvaloniaUI)", properties, methods, samples, _zoomView, log);
        Content = window.Content;
        Title = window.Title;
        Width = window.Width;
        Height = window.Height;
        MinWidth = window.MinWidth;
        MinHeight = window.MinHeight;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        Closed += (_, _) =>
        {
            _displaySource.Dispose();
            _source.Dispose();
            _logging.Dispose();
        };

        UpdateStatus();
        return;

        // 現在のズーム状態を画面へ出す
        void UpdateStatus()
        {
            var text = string.Create(
                CultureInfo.InvariantCulture,
                $"ズーム: {_zoomView.ZoomPercent:0.#}% / Fit: {_zoomView.IsFit} / ズームイン可: {_zoomView.CanZoomIn} / ズームアウト可: {_zoomView.CanZoomOut}");
            _status.Text = text;
        }
    }
}