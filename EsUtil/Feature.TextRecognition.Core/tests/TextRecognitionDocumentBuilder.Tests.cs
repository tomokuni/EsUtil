using System.Collections.Immutable;
using EsUtil.Feature.TextRecognition.Core.Text;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Ocr;
using Xunit;

namespace EsUtil.Feature.TextRecognition.Core.Tests;

/// <summary><see cref="TextRecognitionDocumentBuilder"/> の検証。</summary>
public sealed class TextRecognitionDocumentBuilderTests
{
    /// <summary>拡大して認識した位置を元画像の座標へ戻すことを確認する。</summary>
    [Fact]
    internal void Build_scales_positions_to_original_image()
    {
        var line = new TextRecognitionLine(
            ImmutableArray.Create(new TextRecognitionWord("A", new EsRectInt(15, 30, 45, 15))));

        var lines = TextRecognitionDocumentBuilder.Build([line], 1.5, 1.5, 0, 0, 200, 300, "en");

        var built = Assert.Single(lines);
        Assert.Equal(new EsRectInt(10, 20, 30, 10), built.Bounds);
        Assert.Equal(new EsRectInt(10, 20, 30, 10), built.Words[0].Bounds);
        Assert.Equal("A", built.Text);
    }

    /// <summary>余白を差し引いて元画像の座標へ戻すことを確認する。</summary>
    [Fact]
    internal void Build_subtracts_padding()
    {
        var line = new TextRecognitionLine(
            ImmutableArray.Create(new TextRecognitionWord("A", new EsRectInt(18, 18, 10, 10))));

        var lines = TextRecognitionDocumentBuilder.Build([line], 1, 1, 8, 8, 100, 100, "en");

        Assert.Equal(new EsRectInt(10, 10, 10, 10), lines[0].Bounds);
    }

    /// <summary>日本語の行は単語を連結することを確認する。</summary>
    [Fact]
    internal void Build_composes_japanese_line_text()
    {
        var line = new TextRecognitionLine(ImmutableArray.Create(
            new TextRecognitionWord("文", new EsRectInt(0, 0, 30, 30)),
            new TextRecognitionWord("字", new EsRectInt(30, 0, 30, 30))));

        var lines = TextRecognitionDocumentBuilder.Build([line], 1, 1, 0, 0, 100, 100, "ja-JP");

        Assert.Equal("文字", lines[0].Text);
    }

    /// <summary>英語はエンジンの行の文字列を使うことを確認する。</summary>
    [Fact]
    internal void Build_uses_engine_text_for_spaces_languages()
    {
        var line = new TextRecognitionLine(
            ImmutableArray.Create(new TextRecognitionWord("Hello", new EsRectInt(0, 0, 40, 20))),
            "Hello world");

        var lines = TextRecognitionDocumentBuilder.Build([line], 1, 1, 0, 0, 100, 100, "en-US");

        Assert.Equal("Hello world", lines[0].Text);
        Assert.Equal("Hello world", lines[0].EngineText);
    }

    /// <summary>画像の外へはみ出した位置を収めることを確認する。</summary>
    [Fact]
    internal void Build_clamps_positions_to_image()
    {
        var line = new TextRecognitionLine(
            ImmutableArray.Create(new TextRecognitionWord("A", new EsRectInt(90, 90, 30, 30))));

        var lines = TextRecognitionDocumentBuilder.Build([line], 1, 1, 0, 0, 100, 100, "en");

        Assert.Equal(new EsRectInt(90, 90, 10, 10), lines[0].Bounds);
    }
}