using System.Globalization;
using EsUtil.SampleKit.WinForms;
using EsUtil.Feature.ZoomView.WinForms.Sample.Imaging;
using Microsoft.Extensions.Logging;

namespace EsUtil.Feature.ZoomView.WinForms.Sample.Views;

/// <summary>ズームビューの動作確認フォーム。</summary>
/// <remarks>
/// <b>確認できること</b>: 画像の Fit 表示・⊖⊕ の段階ズーム・Ctrl+ホイールのズーム・パン・スクロールバー・外観の変更。<br/>
/// テスト画像は <see cref="TestImageFactory"/> が生成する（外部ファイルを必要としない）。<br/>
/// <b>配置</b>: サンプル共通の <see cref="SampleShell"/>（左: 設定 / 右上: ズームビュー / 右下: ログ）を使う。<br/>
/// WinForms は表示テーマを持たないため、「表示テーマ」の共通設定行は出ない。
/// </remarks>
internal static class MainForm
{
    /// <summary>テスト画像の幅（ピクセル）。</summary>
    private const int ImageWidth = 1600;

    /// <summary>テスト画像の高さ（ピクセル）。</summary>
    private const int ImageHeight = 1200;

    /// <summary>メイン フォームを生成する。</summary>
    /// <returns>生成したフォーム。</returns>
    public static Form Create()
    {
        // ── ログ（Serilog。 非同期に表示する） ──
        var logging = new SampleLogging();
        var logger = logging.Logger;
        logger.LogInformation("サンプルを起動しました。");

        // ── テスト画像とズームビュー ──
        var source = TestImageFactory.Create(ImageWidth, ImageHeight);
        var zoomView = new ZoomViewControl
        {
            Dock = DockStyle.Fill,
            Source = source,
            Logger = logger,
            LogPrefix = "[ZoomView]",
        };

        var status = new Label { AutoSize = true, Text = "待機中..." };
        zoomView.ZoomChanged += (_, _) => UpdateStatus();
        zoomView.ViewportChanged += (_, _) => UpdateStatus();

        // ── プロパティ設定（対象コントロールの公開プロパティ。 並びは他 UI と共通） ──
        var properties = Column(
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
        var methods = Column(
            SampleSettings.Buttons(
                ("ズームイン（ZoomIn）", () => zoomView.ZoomIn()),
                ("ズームアウト（ZoomOut）", () => zoomView.ZoomOut()),
                ("Fit 表示（ZoomFit）", () => zoomView.ZoomFit()),
                ("100% にする（ZoomPercent = 100）", () => zoomView.ZoomPercent = 100)));

        // ── サンプル設定（サンプルアプリの外観と状態） ──
        var samples = Column(
            SampleSettings.LogLevel(logging),
            SampleSettings.Buttons(("テスト ログを出力（非同期）", () => logger.LogInformation("テスト ログ（非同期）"))),
            status);

        var log = new SampleLogPanel(logging.Buffer);
        var form = SampleShell.Create("ZoomView サンプル (WinForms)", properties, methods, samples, zoomView, log);
        form.FormClosed += (_, _) =>
        {
            source.Dispose();
            logging.Dispose();
        };

        UpdateStatus();
        return form;

        // 現在のズーム状態を画面へ出す
        void UpdateStatus()
        {
            var text = string.Create(
                CultureInfo.InvariantCulture,
                $"ズーム: {zoomView.ZoomPercent:0.#}% / Fit: {zoomView.IsFit} / ズームイン可: {zoomView.CanZoomIn} / ズームアウト可: {zoomView.CanZoomOut}");
            status.Text = text;
        }
    }

    /// <summary>設定の行を縦に並べる。</summary>
    /// <param name="rows">行。</param>
    /// <returns>縦に並べた要素。</returns>
    private static Control Column(params Control[] rows)
    {
        var panel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
        };
        panel.Controls.AddRange(rows);
        return panel;
    }
}