using System.Globalization;
using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using EsUtil.Feature.Marquee;
using EsUtil.Platform.Core.Coord;
using EsUtil.Platform.Core.Geometry;
using EsUtil.SampleKit.MewUI;
using EsUtil.Feature.AreaSelector.MewUI.Sample.Imaging;
using Microsoft.Extensions.Logging;

namespace EsUtil.Feature.AreaSelector.MewUI.Sample.Views;

/// <summary>選択オーバーレイの動作確認ウィンドウ。</summary>
/// <remarks>
/// <b>確認できること</b>: 画像上でのドラッグ選択・ルーペの追従・選択矩形の破線・暗転マスク・モード切替・付加情報ラベル。<br/>
/// テスト画像は <see cref="TestImageFactory"/> が生成する（外部ファイルを必要としない）。<br/>
/// <b>配置</b>: サンプル共通の <see cref="SampleShell"/>（左: 設定 / 右上: 画像 / 右下: ログ）を使う。
/// </remarks>
internal static class MainWindow
{
    /// <summary>テスト画像の幅（ピクセル）。</summary>
    private const int ImageWidth = 800;

    /// <summary>テスト画像の高さ（ピクセル）。</summary>
    private const int ImageHeight = 600;

    /// <summary>ウィンドウを組み立てる。</summary>
    /// <returns>生成したウィンドウ。</returns>
    public static Window Create()
    {
        var logging = new SampleLogging();
        var log = new SampleLogPanel(logging.Buffer);
        var logger = logging.Logger;
        logger.LogInformation("サンプルを起動しました。");

        var source = TestImageFactory.Create(ImageWidth, ImageHeight);
        var imageSource = ImageSource.FromBgraPixels(source.Width, source.Height, source.ReadOnlyPixels, true);
        var image = new Image { Source = imageSource, Width = ImageWidth, Height = ImageHeight };

        var overlay = new AreaSelectorControl
        {
            Logger = logger,
            LogPrefix = "[AreaSelector]",
            OperationTextProvider = () => "確定: Enter / キャンセル: Escape",
            InfoTextProvider = () => "選択オーバーレイ（サンプル）",
        };
        overlay.SetCoordTransform(new CoordTransform(p => p, p => p, () => new EsSize(ImageWidth, ImageHeight)));
        overlay.SetLoupeSource(source);

        var status = new TextBlock().Text("待機中...").FontSize(11);
        status.TextWrapping = TextWrapping.Wrap;
        overlay.ConfirmRequested += (_, e) =>
        {
            status.Text = string.Create(CultureInfo.InvariantCulture, $"確定: {e.SelectionSourceRect}");
            logger.LogInformation("確定要求を受け取りました。");
        };
        overlay.CancelRequested += (_, _) =>
        {
            status.Text = "キャンセル要求を受け取りました。";
            logger.LogInformation("キャンセル要求を受け取りました。");
        };

        void ApplyOptions(Func<AreaSelectorOptions, AreaSelectorOptions> change)
            => overlay.Options = change(overlay.Options);

        var properties = new StackPanel().Vertical().Spacing(6).Children(
            SampleSettings.Choice("動作モード", ["Select", "Highlight"], (int)AreaSelectorMode.Select, index =>
                overlay.Mode = (AreaSelectorMode)index),
            SampleSettings.Check("ルーペを表示", AreaSelectorOptions.Default.ShowLoupe, value =>
                ApplyOptions(options => options with { ShowLoupe = value })),
            SampleSettings.Slider("ルーペのオフセット", AreaSelectorOptions.Default.LoupeOffset, 0, 64, 4, true, value =>
                ApplyOptions(options => options with { LoupeOffset = value })),
            SampleSettings.Check("操作ラベルを表示", AreaSelectorLabelOptions.Default.ShowOperationLabel, value =>
                ApplyOptions(options => options with { Labels = options.Labels with { ShowOperationLabel = value } })),
            SampleSettings.Check("情報ラベルを表示", AreaSelectorLabelOptions.Default.ShowInfoLabel, value =>
                ApplyOptions(options => options with { Labels = options.Labels with { ShowInfoLabel = value } })),
            SampleSettings.Check("暗転マスクを表示", MarqueeAppearance.Default.ShowOuterMask, value =>
                overlay.MarqueeAppearance = overlay.MarqueeAppearance with { ShowOuterMask = value }),
            SampleSettings.Text("ログ接頭辞", "[AreaSelector]", value => overlay.LogPrefix = value));

        var methods = new StackPanel().Vertical().Spacing(6).Children(
            SampleSettings.Buttons(
                ("選択矩形を設定（SetSelection）", () => overlay.SetSelection(new EsRect(100, 100, 300, 200))),
                ("選択をクリア（ClearSelection）", () => overlay.ClearSelection()),
                ("確定を要求（RequestConfirm）", () => overlay.RequestConfirm()),
                ("キャンセルを要求（RequestCancel）", () => overlay.RequestCancel()),
                ("ルーペを破棄（ClearLoupe）", () => overlay.ClearLoupe())));

        var samples = new StackPanel().Vertical().Spacing(6).Children(
            SampleSettings.LogLevel(logging),
            SampleSettings.Buttons(("テスト ログを出力（非同期）", () => logger.LogInformation("テスト ログ（非同期）"))),
            status);

        var host = new AreaSelectorHost(image, overlay, new EsSize(ImageWidth, ImageHeight));
        var window = SampleShell.Create("AreaSelector サンプル (MewUI)", properties, methods, samples, host, log);
        window.Closed += () =>
        {
            source.Dispose();
            logging.Dispose();
        };
        return window;
    }
}