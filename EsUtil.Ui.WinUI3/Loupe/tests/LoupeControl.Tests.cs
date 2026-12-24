using EsUtil.Platform.Core.Imaging;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Xunit;

namespace EsUtil.Ui.WinUI3.Loupe.Tests;

/// <summary><see cref="LoupeControl"/> の公開 API を検証する。</summary>
public class LoupeControlTests
{
    [Fact]
    internal void DisplaySource_表示用射影を公開する()
    {
        var property = typeof(LoupeControl).GetProperty(nameof(LoupeControl.DisplaySource));

        Assert.NotNull(property);
        Assert.Equal(typeof(WriteableBitmap), property.PropertyType);
    }

    [Fact]
    internal void DrawPlan_既定描画の入口を公開する()
    {
        var method = typeof(LoupeControl).GetMethod(
            nameof(LoupeControl.DrawPlan),
            [
                typeof(Canvas),
                typeof(EsReadOnlyBitmap),
                typeof(LoupeDrawPlan).MakeByRefType(),
                typeof(WriteableBitmap),
            ]);

        Assert.NotNull(method);
    }
}
