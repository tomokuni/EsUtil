using EsUtil.Platform.Core.Geometry;
using Xunit;

namespace EsUtil.Feature.Annotation.WinUI3.Tests;

/// <summary><see cref="AnnotationLayerControl"/> の公開操作と保存・編集・選択の入口を検証する。</summary>
/// <remarks>コントロールの生成や実描画を必要としない API の表面だけを固定する。</remarks>
public sealed class AnnotationLayerControlTests
{
    /// <summary>選択肢を managed collection の ItemsSourceへ渡さないことを検証する。</summary>
    [Fact]
    internal void AnnotationEditorControls_選択肢はItemsへ直接追加する()
    {
        var source = ReadSource(
            "EsUtil.Feature",
            "Annotation",
            "WinUI3",
            "src",
            "AnnotationEditorControls.cs");

        Assert.False(source.Contains("ItemsSource =", StringComparison.Ordinal));
        Assert.Contains("foreach (var option in options)", source, StringComparison.Ordinal);
        Assert.True(
            source.IndexOf("foreach (var option in options)", StringComparison.Ordinal)
                < source.IndexOf("combo.SelectedIndex =", StringComparison.Ordinal));
    }

    private static string ReadSource(params string[] segments)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null
            && !File.Exists(Path.Combine(dir.FullName, "Directory.Build.props")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        var path = dir.FullName;
        foreach (var segment in segments)
        {
            path = Path.Combine(path, segment);
        }
        return File.ReadAllText(path);
    }
    /// <summary>本文編集、図形、履歴、保存、合成画像の入口が公開されることを検証する。</summary>
    [Fact]
    internal void 公開API_編集図形履歴保存の入口を持つ()
    {
        var type = typeof(AnnotationLayerControl);

        Assert.NotNull(type.GetProperty(nameof(AnnotationLayerControl.Source)));
        Assert.NotNull(type.GetProperty(nameof(AnnotationLayerControl.Document)));
        Assert.NotNull(type.GetProperty(nameof(AnnotationLayerControl.SelectedId)));
        Assert.NotNull(type.GetProperty(nameof(AnnotationLayerControl.Selected)));
        Assert.NotNull(type.GetProperty(nameof(AnnotationLayerControl.SelectionAppearance)));
        Assert.NotNull(type.GetProperty(nameof(AnnotationLayerControl.HandleSize)));
        Assert.NotNull(type.GetProperty(nameof(AnnotationLayerControl.HandleBorderThickness)));
        Assert.NotNull(type.GetMethod(nameof(AnnotationLayerControl.TryBeginEdit)));
        Assert.NotNull(type.GetMethod(nameof(AnnotationLayerControl.EndEdit)));
        Assert.NotNull(type.GetMethod(
            nameof(AnnotationLayerControl.TryApplyStyle),
            [typeof(EsUtil.Feature.StyledText.TextStyle)]));
        Assert.NotNull(type.GetMethod(nameof(AnnotationLayerControl.AddFrame), [typeof(EsRect)]));
        Assert.NotNull(type.GetMethod(nameof(AnnotationLayerControl.AddBubble), [typeof(EsRect), typeof(string)]));
        Assert.NotNull(type.GetMethod(nameof(AnnotationLayerControl.TryDeleteSelected)));
        Assert.NotNull(type.GetMethod(nameof(AnnotationLayerControl.TryUndo)));
        Assert.NotNull(type.GetMethod(nameof(AnnotationLayerControl.TryRedo)));
        Assert.NotNull(type.GetMethod(nameof(AnnotationLayerControl.TryBringSelectedToFront)));
        Assert.NotNull(type.GetMethod(nameof(AnnotationLayerControl.TrySetSelectedBodyPadding)));
        Assert.NotNull(type.GetMethod(nameof(AnnotationLayerControl.TryTransformSelectedTail)));
        Assert.NotNull(type.GetMethod(nameof(AnnotationLayerControl.RenderComposedImage)));
        Assert.NotNull(type.GetMethod(nameof(AnnotationLayerControl.SaveDocumentForImage)));
    }

    /// <summary>しっぽの描画と選択枠の余白に使う公開値を持つことを検証する。</summary>
    [Fact]
    internal void 公開API_しっぽと選択外観の入口を持つ()
    {
        var type = typeof(AnnotationLayerControl);

        Assert.NotNull(type.GetProperty(nameof(AnnotationLayerControl.SelectedTailBaseEdge)));
        Assert.NotNull(type.GetProperty(nameof(AnnotationLayerControl.SelectedTailWidth)));
        Assert.NotNull(type.GetProperty(nameof(AnnotationLayerControl.SelectedBodyPadding)));
        Assert.NotNull(type.GetProperty(nameof(AnnotationLayerControl.SelectedAppearance)));
        Assert.NotNull(type.GetProperty(nameof(AnnotationLayerControl.HandleHitRadius)));
    }

    /// <summary>文書・選択・しっぽの値型が公開の引数と戻り値として使用できることを検証する。</summary>
    [Fact]
    internal void 値型_文書としっぽを作れる()
    {
        var document = new AnnotationDocument(200, 120);
        var frame = AnnotationGeometry.CreateFrame(
            new EsRect(20, 10, 80, 60),
            AnnotationDefaults.FrameAppearance,
            new EsSize(200, 120));

        document = document.Add(frame);

        Assert.Equal(200, document.ImageWidth);
        Assert.Equal(120, document.ImageHeight);
        Assert.Single(document.Items);
        Assert.Equal(new EsRect(20, 10, 80, 60), frame.Bounds);
    }
}
