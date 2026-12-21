using System.Globalization;
using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using EsUtil.Feature.Marquee;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Feature.SelectionOverlay;
using EsUtil.Ui.MewUI.CropView.Sample.Imaging;
using EsUtil.Ui.MewUI.SampleKit;
using Microsoft.Extensions.Logging;

namespace EsUtil.Ui.MewUI.CropView.Sample.Views;

/// <summary>CropView の動作確認ウィンドウ。</summary>
/// <remarks>
/// <b>確認できること</b>: 画像の表示とズーム・選択矩形・ルーペ・表示スイッチの切替・付加情報ラベル。<br/>
/// テスト画像は <see cref="TestImageFactory"/> が生成する（外部ファイルを必要としない）。<br/>
/// <b>配置</b>: サンプル共通の <see cref="SampleShell"/>（左: 設定 / 右上: 画像 / 右下: ログ）を使う。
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
        var logging = new SampleLogging();
        var log = new SampleLogPanel(logging.Buffer);
        var logger = logging.Logger;
        logger.LogInformation("サンプルを起動しました。");

        var source = TestImageFactory.Create(ImageWidth, ImageHeight);
        var view = new CropViewControl
        {
            Logger = logger,
            LogPrefix = "[CropView]",
            OperationTextProvider = () => "確定: Enter / キャンセル: Escape",
            InfoTextProvider = () => "CropView（サンプル）",
            Source = source,
        };

        var status = new TextBlock().Text("待機中...").FontSize(11);
        status.TextWrapping = TextWrapping.Wrap;
        view.ConfirmRequested += (_, e) =>
        {
            status.Text = string.Create(CultureInfo.InvariantCulture, $"確定: {e.SelectionSourceRect}");
            logger.LogInformation("確定要求を受け取りました。");
        };
        view.CancelRequested += (_, _) =>
        {
            status.Text = "キャンセル要求を受け取りました。";
            logger.LogInformation("キャンセル要求を受け取りました。");
        };
        view.ZoomChanged += (_, _) => UpdateStatus();
        view.ViewportChanged += (_, _) => UpdateStatus();

        void ApplyOptions(Func<CropViewOptions, CropViewOptions> change)
            => view.Options = change(view.Options);

        var properties = new StackPanel().Vertical().Spacing(6).Children(
            SampleSettings.Choice("動作モード", ["Crop", "AreaSelect", "None"], (int)CropViewMode.Crop, index =>
                view.Mode = (CropViewMode)index),
            SampleSettings.Check("選択矩形を使う", true, value => view.IsSelectionEnabled = value),
            SampleSettings.Check("ルーペを表示", true, value => view.ShowLoupe = value),
            SampleSettings.Slider("ルーペのオフセット", SelectionOverlayOptions.Default.LoupeOffset, 0, 64, 4, true, value =>
                ApplyOptions(options => options with { Overlay = options.Overlay with { LoupeOffset = value } })),
            SampleSettings.Check("暗転マスクを表示", MarqueeAppearance.Default.ShowOuterMask, value =>
                view.MarqueeAppearance = view.MarqueeAppearance with { ShowOuterMask = value }),
            SampleSettings.Check("操作ラベルを表示", SelectionOverlayLabelOptions.Default.ShowOperationLabel, value =>
                ApplyOptions(options => options with { Overlay = options.Overlay with { Labels = options.Overlay.Labels with { ShowOperationLabel = value } } })),
            SampleSettings.Check("情報ラベルを表示", SelectionOverlayLabelOptions.Default.ShowInfoLabel, value =>
                ApplyOptions(options => options with { Overlay = options.Overlay with { Labels = options.Overlay.Labels with { ShowInfoLabel = value } } })),
            SampleSettings.Check("スクロールバーを表示", true, value =>
                view.ZoomAppearance = view.ZoomAppearance with { ShowScrollBars = value }),
            SampleSettings.Check("中央寄せ", true, value => view.IsCenterAlign = value),
            SampleSettings.Text("ログ接頭辞", "[CropView]", value => view.LogPrefix = value));

        var methods = new StackPanel().Vertical().Spacing(6).Children(
            SampleSettings.Buttons(
                ("選択矩形を設定（SetSelection）", () => view.SetSelection(new EsRect(100, 100, 300, 200))),
                ("選択をクリア（ClearSelection）", () => view.ClearSelection()),
                ("確定を要求（RequestConfirm）", () => view.RequestConfirm()),
                ("キャンセルを要求（RequestCancel）", () => view.RequestCancel()),
                ("ズームイン（ZoomIn）", () => view.ZoomIn()),
                ("ズームアウト（ZoomOut）", () => view.ZoomOut()),
                ("Fit 表示（ZoomFit）", () => view.ZoomFit()),
                ("ルーペを破棄（ClearLoupe）", () => view.ClearLoupe())));

        var samples = new StackPanel().Vertical().Spacing(6).Children(
            SampleSettings.LogLevel(logging),
            SampleSettings.Buttons(("テスト ログを出力（非同期）", () => logger.LogInformation("テスト ログ（非同期）"))),
            status);

        var window = SampleShell.Create("CropView サンプル (MewUI)", properties, methods, samples, view, log);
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
            status.Text = string.Create(
                CultureInfo.InvariantCulture,
                $"ズーム: {view.ZoomPercent:0.#}% / Fit: {view.IsFit} / 選択: {view.HasSelection}");
        }
    }
}
