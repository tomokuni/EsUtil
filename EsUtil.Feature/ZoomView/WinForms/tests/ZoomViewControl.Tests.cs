using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using Xunit;

namespace EsUtil.Feature.ZoomView.WinForms.Tests;

/// <summary><see cref="ZoomViewControl"/> の共通パン API の検証。</summary>
public sealed class ZoomViewControlTests
{
    /// <summary>表示用の射影を省略可能な共通 API として公開することを検証する。</summary>
    [Fact]
    internal void DisplaySource_省略可能な表示用射影を公開する()
    {
        using var control = new ZoomViewControl();

        Assert.Null(control.DisplaySource);
        Assert.Equal(typeof(Image), typeof(ZoomViewControl).GetProperty(nameof(ZoomViewControl.DisplaySource))?.PropertyType);
    }

    /// <summary>共通名のパン開始・移動・終了が例外なく完了することを確認する。</summary>
    [Fact]
    internal void 共通パンAPIを呼び出せる()
    {
        var control = new ZoomViewControl();

        control.BeginPan(new EsPoint(10, 10));
        control.PanTo(new EsPoint(20, 20));
        control.EndPan();

        Assert.True(control.IsFit);
    }

    /// <summary>ズームインとFit表示を切り替えるとズーム率とFit状態が変わることを検証する。</summary>
    [Fact]
    internal void ZoomInとZoomFit_ズーム段階とFitを切り替える()
    {
        using var control = new ZoomViewControl();
        var initialZoom = control.ZoomPercent;

        control.ZoomIn();

        Assert.False(control.IsFit);
        Assert.True(control.ZoomPercent > initialZoom);

        control.ZoomFit();
        Assert.True(control.IsFit);
    }

    /// <summary>ホイールでズームとパンすると表示矩形へ反映されることを検証する。</summary>
    [Fact]
    internal void ZoomByWheelとPanByWheel_表示矩形へ反映する()
    {
        using var source = EsReadOnlyBitmap.Create(200, 100);
        using var control = new ZoomViewControl
        {
            Source = source,
            Size = new System.Drawing.Size(200, 100),
        };

        control.ZoomByWheel(ZoomDirection.In, new EsPoint(50, 50));
        control.PanByWheel(new EsVector(1, 1), EsAxis.X);

        Assert.False(control.ResolveImageRectViewport().IsEmpty);
    }

    /// <summary>中央寄せとスクロールバーの外観を切り替えて状態を保持することを検証する。</summary>
    [Fact]
    internal void 表示設定_中央寄せとスクロールバーの表示を切り替える()
    {
        using var control = new ZoomViewControl();

        control.IsCenterAlign = false;
        control.Appearance = control.Appearance with
        {
            ShowScrollBars = false,
            ScrollBarThickness = 12,
        };

        Assert.False(control.IsCenterAlign);
        Assert.False(control.Appearance.ShowScrollBars);
        Assert.Equal(12, control.Appearance.ScrollBarThickness);
    }
}
