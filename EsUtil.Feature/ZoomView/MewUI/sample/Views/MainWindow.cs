using System.Globalization;
using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using EsUtil.SampleKit.MewUI;
using EsUtil.Feature.ZoomView.MewUI.Sample.Imaging;
using Microsoft.Extensions.Logging;

namespace EsUtil.Feature.ZoomView.MewUI.Sample.Views;

/// <summary>ズームビューの動作確認ウィンドウ。</summary>
/// <remarks>
/// <b>確認できること</b>: 画像の Fit 表示・⊖⊕ の段階ズーム・Ctrl+ホイールのズーム・パン・スクロールバー・外観の変更。<br/>
/// テスト画像は <see cref="TestImageFactory"/> が生成する（外部ファイルを必要としない）。<br/>
/// <b>配置</b>: サンプル共通の <see cref="SampleShell"/>（左: 設定 / 右上: ズームビュー / 右下: ログ）を使う。
/// </remarks>
internal static class MainWindow
{
    /// <summary>テスト画像の幅（ピクセル）。</summary>
    private const int ImageWidth = 1600;

    /// <summary>テスト画像の高さ（ピクセル）。</summary>
    private const int ImageHeight = 1200;

    /// <summary>ウィンドウを組み立てる。</summary>
    /// <returns>生成したウィンドウ。</returns>
    public static Window Create()
    {
        // ── ログ（Serilog。 非同期に表示する） ──
        var logging = new SampleLogging();
        var log = new SampleLogPanel(logging.Buffer);
        var logger = logging.Logger;
        logger.LogInformation("サンプルを起動しました。");

        // ── テスト画像 ──
        var source = TestImageFactory.Create(ImageWidth, ImageHeight);

        // ── ズームビュー ──
        var zoomView = new ZoomViewControl
        {
            Source = source,
            Logger = logger,
            LogPrefix = "[ZoomView]",
        };

        var status = new TextBlock().Text("待機中...").FontSize(11);
        status.TextWrapping = TextWrapping.Wrap;
        zoomView.ZoomChanged += (_, _) => UpdateStatus();
        zoomView.ViewportChanged += (_, _) => UpdateStatus();

        // ── プロパティ設定（対象コントロールの公開プロパティ。 並びは他 UI と共通） ──
        var properties = new StackPanel().Vertical().Spacing(6).Children(
            SampleSettings.Check("スクロールバーを表示", true, value =>
                zoomView.Appearance = zoomView.Appearance with { ShowScrollBars = value }),
            SampleSettings.Slider("スクロールバーの太さ", ZoomViewAppearance.DefaultScrollBarThickness, 1, 16, 1, true, value =>
                zoomView.Appearance = zoomView.Appearance with { ScrollBarThickness = value }),
            SampleSettings.Slider("スクロールバーの余白", ZoomViewAppearance.DefaultScrollBarMargin, 0, 24, 1, true, value =>
                zoomView.Appearance = zoomView.Appearance with { ScrollBarMargin = value }),
            SampleSettings.Slider("スクロールバーの枠の太さ", ZoomViewAppearance.DefaultScrollBarBorderThickness, 0, 4, 1, true, value =>
                zoomView.Appearance = zoomView.Appearance with { ScrollBarBorderThickness = value }),
            SampleSettings.Check("中央寄せ", true, value => zoomView.IsCenterAlign = value),
            SampleSettings.Text("ログ接頭辞", "[ZoomView]", value => zoomView.LogPrefix = value));

        // ── API操作（対象コントロールのメソッド実行） ──
        var methods = new StackPanel().Vertical().Spacing(6).Children(
            SampleSettings.Buttons(
                ("ズームイン（ZoomIn）", () => zoomView.ZoomIn()),
                ("ズームアウト（ZoomOut）", () => zoomView.ZoomOut()),
                ("Fit 表示（ZoomFit）", () => zoomView.ZoomFit()),
                ("100% にする（ZoomPercent = 100）", () => zoomView.ZoomPercent = 100)));

        // ── サンプル設定（サンプルアプリの外観と状態） ──
        var samples = new StackPanel().Vertical().Spacing(6).Children(
            SampleSettings.LogLevel(logging),
            SampleSettings.Buttons(("テスト ログを出力（非同期）", () => logger.LogInformation("テスト ログ（非同期）"))),
            status);

        var window = SampleShell.Create(
            "ZoomView サンプル (MewUI)", properties, methods, samples, zoomView, log);
        window.Closed += () =>
        {
            source.Dispose();
            logging.Dispose();
        };

        UpdateStatus();
        return window;

        // 現在のズーム状態を画面へ出す
        void UpdateStatus()
        {
            var text = string.Create(
                CultureInfo.InvariantCulture,
                $"ズーム: {zoomView.ZoomPercent:0.#}% / Fit: {zoomView.IsFit} / ズームイン可: {zoomView.CanZoomIn} / ズームアウト可: {zoomView.CanZoomOut}");
            status.Text = text;
        }
    }
}