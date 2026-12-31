using Xunit;

namespace EsUtil.Feature.TextRecognition.AvaloniaUI.Tests;

/// <summary>TextRecognition の AvaloniaUI 公開入口と既定エンジンを検証する。</summary>
public sealed class TextRecognitionControlTests
{
    /// <summary>画像・認識・選択・描画計画の公開入口を持つことを検証する。</summary>
    [Fact]
    internal void 公開API_画像認識選択描画の入口を持つ()
    {
        var type = typeof(TextRecognitionControl);

        Assert.NotNull(type.GetProperty(nameof(TextRecognitionControl.Source)));
        Assert.NotNull(type.GetProperty(nameof(TextRecognitionControl.ImageDisplayRect)));
        Assert.NotNull(type.GetProperty(nameof(TextRecognitionControl.Factory)));
        Assert.NotNull(type.GetProperty(nameof(TextRecognitionControl.Engine)));
        Assert.NotNull(type.GetProperty(nameof(TextRecognitionControl.ActiveEngine)));
        Assert.NotNull(type.GetProperty(nameof(TextRecognitionControl.Plan)));
        Assert.NotNull(type.GetProperty(nameof(TextRecognitionControl.HasSelection)));
        Assert.NotNull(type.GetMethod(nameof(TextRecognitionControl.RecognizeAsync)));
        Assert.NotNull(type.GetMethod(nameof(TextRecognitionControl.ClearSelection)));
        Assert.NotNull(type.GetMethod(nameof(TextRecognitionControl.TryCopyAsync)));
    }

    /// <summary>描画計画の空値は項目を持たず、元画像矩形を持たないことを検証する。</summary>
    [Fact]
    internal void DrawPlan_空値は項目と選択を持たない()
    {
        Assert.Empty(TextRecognitionDrawPlan.Empty.ResolveDrawItems());
        Assert.True(TextRecognitionDrawPlan.Empty.Lines.IsEmpty);
        Assert.True(TextRecognitionDrawPlan.Empty.SelectionRects.IsEmpty);
        Assert.Equal(0, TextRecognitionDrawPlan.Empty.BorderThickness);
    }
}
