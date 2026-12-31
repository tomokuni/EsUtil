using Xunit;

namespace EsUtil.Feature.Annotation.AvaloniaUI.Tests;

/// <summary>Annotation の AvaloniaUI 公開入口と代表色の構成を検証する。</summary>
public sealed class AnnotationEditorPanelTests
{
    /// <summary>本文・注釈レイヤー・書式バー・パネル操作の公開入口を持つことを検証する。</summary>
    [Fact]
    internal void 公開API_本文注釈パネル書式の入口を持つ()
    {
        var type = typeof(AnnotationEditorPanel);

        Assert.NotNull(type.GetProperty(nameof(AnnotationEditorPanel.Layer)));
        Assert.NotNull(type.GetProperty(nameof(AnnotationEditorPanel.IsEditing)));
        Assert.NotNull(type.GetProperty(nameof(AnnotationEditorPanel.ShowFormatBarWhileEditing)));
        Assert.NotNull(type.GetProperty(nameof(AnnotationEditorPanel.FormatBarOptions)));
        Assert.NotNull(type.GetProperty(nameof(AnnotationEditorPanel.FormatBarItems)));
        Assert.NotNull(type.GetProperty(nameof(AnnotationEditorPanel.ColorTextFormat)));
        Assert.NotNull(type.GetMethod(nameof(AnnotationEditorPanel.ShowStylePanel)));
        Assert.NotNull(type.GetMethod(nameof(AnnotationEditorPanel.CloseStylePanel)));
        Assert.NotNull(type.GetMethod(nameof(AnnotationEditorPanel.CreatePanel)));
        Assert.NotNull(type.GetMethod(nameof(AnnotationEditorPanel.RemovePanel)));
    }

    /// <summary>代表色はコアの一覧へ委譲され、行ごとの並びを持つことを検証する。</summary>
    [Fact]
    internal void RepresentativeColors_コアの一覧へ委譲する()
    {
        Assert.True(AnnotationPalette.RepresentativeColors.Count > 0);
        Assert.True(AnnotationPalette.RepresentativeRows.Count > 0);
        Assert.Equal(
            AnnotationPaletteCatalog.PaletteTabTitle,
            AnnotationPalette.PaletteTabTitle);
        Assert.True(
            AnnotationPalette.RepresentativeRows
                .All(static row => row.Count > 0));
    }
}
