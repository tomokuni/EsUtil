using Avalonia.Media;
using Xunit;

namespace EsUtil.Feature.CropView.AvaloniaUI.Tests;

/// <summary><see cref="CropViewControl"/> の共通公開 API のテスト。</summary>
public class CropViewControlTests
{
    /// <summary>表示用の射影を公開することを検証する。</summary>
    [Fact]
    internal void DisplaySource_表示用射影を公開する()
    {
        var property = typeof(CropViewControl).GetProperty(nameof(CropViewControl.DisplaySource));

        Assert.NotNull(property);
        Assert.Equal(typeof(IImage), property.PropertyType);
    }
}
