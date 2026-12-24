using EsUtil.Platform.Core.Geometry;
using Xunit;

namespace EsUtil.Ui.WinForms.ZoomView.Tests;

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
}
