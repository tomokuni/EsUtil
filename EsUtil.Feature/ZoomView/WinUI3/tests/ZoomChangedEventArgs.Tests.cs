using Xunit;
using Microsoft.UI.Xaml.Media.Imaging;

namespace EsUtil.Feature.ZoomView.WinUI3.Tests;

/// <summary><see cref="ZoomChangedEventArgs"/>（ズーム率の変更通知）のテスト。</summary>
public class ZoomChangedEventArgsTests
{
    /// <summary>表示用の射影を省略可能な共通 API として公開することを検証する。</summary>
    [Fact]
    internal void DisplaySource_省略可能な表示用射影を公開する()
    {
        Assert.Equal(
            typeof(WriteableBitmap),
            typeof(ZoomViewControl).GetProperty(nameof(ZoomViewControl.DisplaySource))?.PropertyType);
    }

    /// <summary>保持した状態の 4 値が個別プロパティから取得できることを検証する。</summary>
    [Fact]
    internal void 保持した値を取得できる()
    {
        var state = new ZoomState(ZoomPercent: 125, IsFit: false, CanZoomIn: true, CanZoomOut: false);
        var args = new ZoomChangedEventArgs(state);

        Assert.Equal(state, args.State);
        Assert.Equal(125, args.ZoomPercent);
        Assert.False(args.IsFit);
        Assert.True(args.CanZoomIn);
        Assert.False(args.CanZoomOut);
    }

    /// <summary>ズーム、Fit、パン、ホイール、スクロールバーの公開入口を検証する。</summary>
    [Fact]
    internal void 公開API_ズームパンホイール入口を持つ()
    {
        var type = typeof(ZoomViewControl);

        Assert.NotNull(type.GetProperty(nameof(ZoomViewControl.ZoomPercent)));
        Assert.NotNull(type.GetProperty(nameof(ZoomViewControl.IsFit)));
        Assert.NotNull(type.GetProperty(nameof(ZoomViewControl.CanZoomIn)));
        Assert.NotNull(type.GetProperty(nameof(ZoomViewControl.CanZoomOut)));
        Assert.NotNull(type.GetProperty(nameof(ZoomViewControl.IsCenterAlign)));
        Assert.NotNull(type.GetProperty(nameof(ZoomViewControl.Appearance)));
        Assert.NotNull(type.GetMethod(nameof(ZoomViewControl.ZoomIn)));
        Assert.NotNull(type.GetMethod(nameof(ZoomViewControl.ZoomOut)));
        Assert.NotNull(type.GetMethod(nameof(ZoomViewControl.ZoomFit)));
        Assert.NotNull(type.GetMethod(nameof(ZoomViewControl.BeginPan)));
        Assert.NotNull(type.GetMethod(nameof(ZoomViewControl.PanTo)));
        Assert.NotNull(type.GetMethod(nameof(ZoomViewControl.EndPan)));
        Assert.NotNull(type.GetMethod(nameof(ZoomViewControl.PanByWheel)));
        Assert.NotNull(type.GetMethod(nameof(ZoomViewControl.ZoomByWheel)));
        Assert.NotNull(type.GetMethod(nameof(ZoomViewControl.ResolveImageRectViewport)));
    }

    /// <summary>ズーム状態は画像・ビューポートから Fit を解決し、固定倍率へ遷移できることを検証する。</summary>
    [Fact]
    internal void ZoomViewCore_Fitと固定倍率を解決する()
    {
        var core = new ZoomViewCore();
        core.SetViewport(new EsUtil.Platform.Core.Geometry.EsSize(400, 200));
        core.SetSource(new EsUtil.Platform.Core.Geometry.EsSize(1000, 500));

        Assert.True(core.IsFit);
        Assert.Equal(40, core.ZoomPercent, 3);

        core.SetFixedZoom(200);

        Assert.False(core.IsFit);
        Assert.Equal(200, core.ZoomPercent, 3);

        core.ZoomFit();

        Assert.True(core.IsFit);
        Assert.Equal(40, core.ZoomPercent, 3);
    }
}