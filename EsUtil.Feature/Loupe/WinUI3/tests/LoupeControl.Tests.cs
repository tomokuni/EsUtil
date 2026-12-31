using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Geometry;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Reflection;
using Xunit;

namespace EsUtil.Feature.Loupe.WinUI3.Tests;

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

    [Fact]
    internal void 公開API_拡大中心外観と更新の入口を持つ()
    {
        var type = typeof(LoupeControl);

        Assert.NotNull(type.GetProperty(nameof(LoupeControl.Source)));
        Assert.NotNull(type.GetProperty(nameof(LoupeControl.DisplaySource)));
        Assert.NotNull(type.GetProperty(
            nameof(LoupeControl.CenterPoint),
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly));
        Assert.NotNull(type.GetProperty(nameof(LoupeControl.CenterPointProvider)));
        Assert.NotNull(type.GetProperty(nameof(LoupeControl.Options)));
        Assert.NotNull(type.GetProperty(nameof(LoupeControl.Appearance)));
        Assert.NotNull(type.GetProperty(nameof(LoupeControl.ClientToPixelScaling)));
        Assert.NotNull(type.GetMethod(nameof(LoupeControl.InvalidateRender)));
        Assert.NotNull(type.GetMethod(nameof(LoupeControl.RefreshPosition)));
        Assert.NotNull(type.GetMethod(nameof(LoupeControl.ResolveLayout)));
    }

    [Fact]
    internal void Appearance_ペーストボードとラベルの表示可否を解決する()
    {
        var visible = LoupeAppearance.Default;
        var hidden = visible with
        {
            ShowPasteboard = false,
            ShowCoordLabel = false,
        };

        Assert.Equal(visible.PasteboardColor, visible.ResolvePasteboardColor());
        Assert.Equal(System.Drawing.Color.Transparent, hidden.ResolvePasteboardColor());
        Assert.False(hidden.ShouldShowCoordLabel(new EsPoint(10, 20)));
    }

    [Fact]
    internal void Options_拡大率と表示サイズを安全域へ補正する()
    {
        var options = LoupeOptions.Default with
        {
            RequestedSize = 100000,
            ZoomLevel = 0,
        };

        Assert.Equal(LoupeCore.Limits.RequestedSizeMax, options.RequestedSize);
        Assert.Equal(LoupeCore.Limits.ZoomLevelMin, options.ZoomLevel);
    }
}
