using System.Globalization;
using System.Runtime.InteropServices.WindowsRuntime;
using EsUtil.Feature.Marquee;
using EsUtil.Platform.Core.Coord;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.SampleKit.WinUI3;
using EsUtil.Feature.AreaSelector.WinUI3.Sample.Imaging;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

namespace EsUtil.Feature.AreaSelector.WinUI3.Sample.Views;

/// <summary>選択オーバーレイの動作確認ウィンドウ。</summary>
/// <remarks>
/// <b>確認できること</b>: 画像上でのドラッグ選択・ルーペの追従・選択矩形の破線・暗転マスク・モード切替・付加情報ラベル。<br/>
/// テスト画像は <see cref="TestImageFactory"/> が生成する（外部ファイルを必要としない）。<br/>
/// <b>配置</b>: サンプル共通の <see cref="SampleShell"/>（左: 設定 / 右上: 画像 / 右下: ログ）を使う。
/// </remarks>
public sealed class MainWindow : Window
{
    /// <summary>テスト画像の幅（ピクセル）。</summary>
    private const int ImageWidth = 800;

    /// <summary>テスト画像の高さ（ピクセル）。</summary>
    private const int ImageHeight = 600;

    /// <summary>ログ（Serilog + 非同期表示）。</summary>
    private readonly SampleLogging _logging = new();

    /// <summary>テスト画像。</summary>
    private readonly EsReadOnlyBitmap _source = TestImageFactory.Create(ImageWidth, ImageHeight);

    /// <summary>選択オーバーレイ コントロール。</summary>
    private readonly AreaSelectorControl _overlay = new() { Width = ImageWidth, Height = ImageHeight };

    /// <summary>状態の表示。</summary>
    private readonly TextBlock _status = new() { FontSize = 11, TextWrapping = TextWrapping.Wrap, Text = "待機中..." };

    /// <summary>メイン ウィンドウを初期化する。</summary>
    public MainWindow()
    {
        var logger = _logging.Logger;
        logger.LogInformation("サンプルを起動しました。");

        _overlay.SetCoordTransform(new CoordTransform(p => p, p => p, () => new EsSize(ImageWidth, ImageHeight)));
        _overlay.SetLoupeSource(_source);
        _overlay.Logger = logger;
        _overlay.LogPrefix = "[AreaSelector]";
        _overlay.OperationTextProvider = () => "確定: Enter / キャンセル: Escape";
        _overlay.InfoTextProvider = () => "選択オーバーレイ（サンプル）";
        _overlay.ConfirmRequested += (_, e) =>
        {
            _status.Text = string.Create(CultureInfo.InvariantCulture, $"確定: {e.SelectionSourceRect}");
            logger.LogInformation("確定要求を受け取りました。");
        };
        _overlay.CancelRequested += (_, _) =>
        {
            _status.Text = "キャンセル要求を受け取りました。";
            logger.LogInformation("キャンセル要求を受け取りました。");
        };

        var host = new Canvas { Width = ImageWidth, Height = ImageHeight };
        host.Children.Add(new Image
        {
            Source = ToBitmap(_source),
            Width = ImageWidth,
            Height = ImageHeight,
            Stretch = Stretch.Fill,
            IsHitTestVisible = false,
        });
        host.Children.Add(_overlay);

        void ApplyOptions(Func<AreaSelectorOptions, AreaSelectorOptions> change)
            => _overlay.Options = change(_overlay.Options);

        var properties = new StackPanel
        {
            Spacing = 6,
            Children =
            {
                SampleSettings.Choice("動作モード", ["Select", "Highlight"], (int)AreaSelectorMode.Select, index =>
                    _overlay.Mode = (AreaSelectorMode)index),
                SampleSettings.Check("ルーペを表示", AreaSelectorOptions.Default.ShowLoupe, value =>
                    ApplyOptions(options => options with { ShowLoupe = value })),
                SampleSettings.Slider("ルーペのオフセット", AreaSelectorOptions.Default.LoupeOffset, 0, 64, 4, true, value =>
                    ApplyOptions(options => options with { LoupeOffset = value })),
                SampleSettings.Check("操作ラベルを表示", AreaSelectorLabelOptions.Default.ShowOperationLabel, value =>
                    ApplyOptions(options => options with { Labels = options.Labels with { ShowOperationLabel = value } })),
                SampleSettings.Check("情報ラベルを表示", AreaSelectorLabelOptions.Default.ShowInfoLabel, value =>
                    ApplyOptions(options => options with { Labels = options.Labels with { ShowInfoLabel = value } })),
                SampleSettings.Check("暗転マスクを表示", MarqueeAppearance.Default.ShowOuterMask, value =>
                    _overlay.MarqueeAppearance = _overlay.MarqueeAppearance with { ShowOuterMask = value }),
                SampleSettings.Text("ログ接頭辞", "[AreaSelector]", value => _overlay.LogPrefix = value),
            },
        };

        var methods = new StackPanel
        {
            Spacing = 6,
            Children =
            {
                SampleSettings.Buttons(
                    ("選択矩形を設定（SetSelection）", () => _overlay.SetSelection(new EsRect(100, 100, 300, 200))),
                    ("選択をクリア（ClearSelection）", () => _overlay.ClearSelection()),
                    ("確定を要求（RequestConfirm）", () => _overlay.RequestConfirm()),
                    ("キャンセルを要求（RequestCancel）", () => _overlay.RequestCancel()),
                    ("ルーペを破棄（ClearLoupe）", () => _overlay.ClearLoupe())),
            },
        };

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
        Title = "AreaSelector サンプル (WinUI 3)";
        Content = SampleShell.CreateContent(properties, methods, samples, host, log);
        SampleShell.ApplyWindowSize(this);

        Closed += (_, _) =>
        {
            _source.Dispose();
            _logging.Dispose();
        };
    }

    /// <summary>画像を <see cref="WriteableBitmap"/> へ変換する。</summary>
    /// <param name="image">変換する画像。</param>
    /// <returns>変換した画像。</returns>
    private static WriteableBitmap ToBitmap(EsReadOnlyBitmap image)
    {
        var bitmap = new WriteableBitmap(image.Width, image.Height);
        using (var target = bitmap.PixelBuffer.AsStream())
        {
            target.Write(image.ReadOnlyPixels);
        }

        bitmap.Invalidate();
        return bitmap;
    }
}