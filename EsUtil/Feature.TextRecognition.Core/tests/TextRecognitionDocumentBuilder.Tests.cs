using System.Collections.Immutable;
using EsUtil.Feature.TextRecognition.Core.Text;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Ocr;
using Xunit;

namespace EsUtil.Feature.TextRecognition.Core.Tests;

/// <summary><see cref="TextRecognitionDocumentBuilder"/> の検証。</summary>
public sealed class TextRecognitionDocumentBuilderTests
{
    /// <summary>縮小して認識した位置を元画像の座標へ戻すことを確認する。</summary>
    [Fact]
    internal void Build_scales_positions_to_original_image()
    {
        var line = new TextRecognitionLine(
            ImmutableArray.Create(new TextRecognitionWord("A", new EsRectInt(10, 20, 30, 10))));

        var lines = TextRecognitionDocumentBuilder.Build([line], scaleX: 2, scaleY: 3, width: 200, height: 300);

        var built = Assert.Single(lines);
        Assert.Equal(new EsRectInt(20, 60, 60, 30), built.Bounds);
        Assert.Equal(new EsRectInt(20, 60, 60, 30), built.Words[0].Bounds);
        Assert.Equal("A", built.Text);
    }

    /// <summary>行の文字列を組み立てることを確認する。</summary>
    [Fact]
    internal void Build_composes_line_text()
    {
        var line = new TextRecognitionLine(ImmutableArray.Create(
            new TextRecognitionWord("文", new EsRectInt(0, 0, 30, 30)),
            new TextRecognitionWord("字", new EsRectInt(30, 0, 30, 30))));

        var lines = TextRecognitionDocumentBuilder.Build([line], 1, 1, 100, 100);

        Assert.Equal("文字", lines[0].Text);
    }

    /// <summary>画像の外へはみ出した位置を収めることを確認する。</summary>
    [Fact]
    internal void Build_clamps_positions_to_image()
    {
        var line = new TextRecognitionLine(
            ImmutableArray.Create(new TextRecognitionWord("A", new EsRectInt(90, 90, 30, 30))));

        var lines = TextRecognitionDocumentBuilder.Build([line], 1, 1, 100, 100);

        Assert.Equal(new EsRectInt(90, 90, 10, 10), lines[0].Bounds);
    }
}
