using EsUtil.Feature.Annotation.Core.Defaults;
using Xunit;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Feature.Annotation.Core.Tests;

/// <summary><see cref="AnnotationDefaults"/> の既定の外観を検証する。</summary>
public sealed class AnnotationDefaultsTests
{
    /// <summary>枠線の既定は赤い枠で内側を塗らないことを検証する。</summary>
    [Fact]
    internal void FrameAppearance_赤い枠で内側は透明()
    {
        var frame = AnnotationDefaults.FrameAppearance;

        Assert.Equal(DrawingColor.FromArgb(255, 220, 38, 38), frame.Border);
        Assert.Equal(DrawingColor.Transparent, frame.Fill);
        Assert.Equal(AnnotationDefaults.BorderThicknessDefault, frame.BorderThickness);
        Assert.Equal(AnnotationDefaults.CornerRadiusDefault, frame.CornerRadius);
    }

    /// <summary>吹き出しの既定は赤い枠とクリーム色の内側であることを検証する。</summary>
    [Fact]
    internal void BubbleAppearance_赤い枠とクリーム色の内側()
    {
        var bubble = AnnotationDefaults.BubbleAppearance;

        Assert.Equal(DrawingColor.FromArgb(255, 220, 38, 38), bubble.Border);
        Assert.Equal(DrawingColor.FromArgb(255, 254, 252, 232), bubble.Fill);
        Assert.Equal(AnnotationDefaults.BorderThicknessDefault, bubble.BorderThickness);
        Assert.Equal(AnnotationDefaults.CornerRadiusDefault, bubble.CornerRadius);
    }
}
