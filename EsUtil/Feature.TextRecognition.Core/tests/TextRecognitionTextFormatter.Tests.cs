using System.Collections.Immutable;
using EsUtil.Feature.TextRecognition.Core.Formatting;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Ocr;
using Xunit;

namespace EsUtil.Feature.TextRecognition.Core.Tests;

/// <summary><see cref="OcrTextFormatter"/> の検証（PowerToys の規則を写したもの）。</summary>
public sealed class TextRecognitionTextFormatterTests
{
    /// <summary>日本語・中国語だけが詰めて連結されることを確認する。</summary>
    [Theory]
    [InlineData("ja-JP", false)]
    [InlineData("zh-Hans", false)]
    [InlineData("en-US", true)]
    [InlineData("de-DE", true)]
    internal void UsesSpaces_is_false_only_for_cjk(string languageTag, bool expected)
    {
        Assert.Equal(expected, OcrTextFormatter.UsesSpaces(languageTag));
    }

    /// <summary>日本語の単語が空白なしで連結されることを確認する。</summary>
    [Fact]
    internal void JoinCjkAwareWords_joins_japanese_without_space()
    {
        var words = ImmutableArray.Create(
            Word("文", 0), Word("字", 30), Word("認", 60), Word("識", 90));

        Assert.Equal("文字認識", OcrTextFormatter.JoinCjkAwareWords(words));
    }

    /// <summary>英数字の語の間には空白が入ることを確認する。</summary>
    [Fact]
    internal void JoinCjkAwareWords_keeps_space_between_latin_words()
    {
        var words = ImmutableArray.Create(Word("Hello", 0, 40), Word("world", 46, 40));

        Assert.Equal("Hello world", OcrTextFormatter.JoinCjkAwareWords(words));
    }

    /// <summary>閉じ括弧・句読点の前には空白を入れないことを確認する。</summary>
    [Fact]
    internal void JoinCjkAwareWords_does_not_space_before_closing_punctuation()
    {
        var words = ImmutableArray.Create(Word("text", 0, 40), Word(")", 41, 8));

        Assert.Equal("text)", OcrTextFormatter.JoinCjkAwareWords(words));
    }

    /// <summary>行末の句読点だけの語を接尾辞として扱うことを確認する（.gitignore は分割しない）。</summary>
    [Fact]
    internal void JoinCjkAwareWords_attaches_suffix_punctuation()
    {
        var words = ImmutableArray.Create(Word("gitignore", 0, 60), Word(".", 61, 4));

        Assert.Equal("gitignore.", OcrTextFormatter.JoinCjkAwareWords(words));
    }

    /// <summary>日本語の行は詰めて、英語の行はエンジンの文字列を使うことを確認する。</summary>
    [Fact]
    internal void FormatDocument_picks_line_text_by_language()
    {
        var japanese = new[]
        {
            Line("文字認識", "文 字 認 識", [Word("文", 0), Word("字", 30)]),
        };
        var english = new[]
        {
            Line("Hello world", "Hello world", [Word("Hello", 0, 40)]),
        };

        Assert.Equal("文字認識", OcrTextFormatter.FormatDocument(japanese, "ja-JP"));
        Assert.Equal("Hello world", OcrTextFormatter.FormatDocument(english, "en-US"));
    }

    /// <summary>改行が空白へ畳まれることを確認する。</summary>
    [Fact]
    internal void FormatSingleLine_collapses_new_lines()
    {
        var lines = new[]
        {
            Line("one", "one", [Word("one", 0, 30)]),
            Line("two", "two", [Word("two", 0, 30)]),
        };

        Assert.Equal("one two", OcrTextFormatter.FormatSingleLine(lines, "en-US"));
    }

    /// <summary>改行と連続する空白を 1 つの区切りへ畳むことを確認する。</summary>
    [Fact]
    internal void CollapseToSingleLine_collapses_whitespace()
    {
        Assert.Equal("one two three", OcrTextFormatter.CollapseToSingleLine("  one\r\n  \ntwo   three  "));
    }

    /// <summary>表がタブ区切りになることを確認する。</summary>
    [Fact]
    internal void FormatTable_builds_tab_separated_rows()
    {
        var lines = new[]
        {
            Line("A", "A", [Word("A", 0, 20)], new EsRectInt(0, 0, 20, 20)),
            Line("B", "B", [Word("B", 200, 20)], new EsRectInt(200, 0, 20, 20)),
            Line("C", "C", [Word("C", 0, 20)], new EsRectInt(0, 100, 20, 20)),
            Line("D", "D", [Word("D", 200, 20)], new EsRectInt(200, 100, 20, 20)),
        };

        var table = OcrTextFormatter.FormatTable(lines, "en-US");

        Assert.Equal("A\tB\r\nC\tD", table);
    }

    /// <summary>単語を作る。</summary>
    /// <param name="text">文字列。</param>
    /// <param name="x">左端。</param>
    /// <param name="width">幅。</param>
    /// <returns>単語。</returns>
    private static TextRecognitionWord Word(string text, int x, int width = 30)
        => new(text, new EsRectInt(x, 0, width, 30));

    /// <summary>行を作る。</summary>
    /// <param name="text">連結した文字列。</param>
    /// <param name="engineText">エンジンの行の文字列。</param>
    /// <param name="words">単語。</param>
    /// <param name="bounds">行の矩形（省略時は単語から求める）。</param>
    /// <returns>行。</returns>
    private static TextRecognitionDocumentLine Line(
        string text, string engineText, ImmutableArray<TextRecognitionWord> words, EsRectInt? bounds = null)
        => new(text, bounds ?? new EsRectInt(0, 0, 300, 30), words, engineText);
}