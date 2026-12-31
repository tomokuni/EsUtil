using Xunit;

namespace EsUtil.Feature.ZoomView.AvaloniaUI.Tests;

/// <summary><see cref="ZoomViewControl"/> の共通公開 API のテスト。</summary>
public class ZoomViewControlTests
{
    /// <summary>表示用の射影とDPIスケーリングを公開することを検証する。</summary>
    [Fact]
    internal void 共通公開APIを公開する()
    {
        var displayProperty = typeof(ZoomViewControl).GetProperty(nameof(ZoomViewControl.DisplaySource));
        var scalingProperty = typeof(ZoomViewControl).GetProperty(nameof(ZoomViewControl.ClientToPixelScaling));

        Assert.NotNull(displayProperty);
        Assert.NotNull(scalingProperty);
        Assert.Equal(typeof(double), scalingProperty.PropertyType);
        Assert.NotNull(ZoomViewControl.ClientToPixelScalingProperty);
    }
}
