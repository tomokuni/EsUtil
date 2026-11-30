using System.Collections.Immutable;
using EsUtil.Feature.TextRecognition.Core.Text;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Ocr;
using Xunit;

namespace EsUtil.Feature.TextRecognition.Core.Tests;

/// <summary><see cref="TextRecognitionLineComposer"/> の検証。</summary>
public sealed class TextRecognitionLineComposerTests
{
    private static TextRecognitionWord Word(string text, int x, int width, int height = 30)
        => new(text, new EsRectInt(x, 0, width, height));

    /// <summary>日本語の連続した文字に空白を入れないことを確認する。</summary>
    [Fact]
    internal void Compose_joins_japanese_without_spaces()
    {
        var words = ImmutableArray.Create(Word("文", 0, 30), Word("字", 30, 30));

        Assert.Equal("文字", TextRecognitionLineComposer.Compose(words));
    }

    /// <summary>日本語でも大きな間隔があれば空白を入れることを確認する。</summary>
    [Fact]
    internal void Compose_keeps_wide_japanese_gap()
    {
        var words = ImmutableArray.Create(Word("文", 0, 30), Word("字", 100, 30));

        Assert.Equal("文 字", TextRecognitionLineComposer.Compose(words));
    }

    /// <summary>英単語の間に空白を入れることを確認する。</summary>
    [Fact]
    internal void Compose_separates_latin_words()
    {
        var words = ImmutableArray.Create(Word("The", 0, 45), Word("quick", 60, 60));

        Assert.Equal("The quick", TextRecognitionLineComposer.Compose(words));
    }

    /// <summary>英字と日本語の間には空白を入れることを確認する。</summary>
    [Fact]
    internal void Compose_separates_latin_and_japanese()
    {
        var words = ImmutableArray.Create(Word("Sample", 0, 200), Word("文", 210, 30));

        Assert.Equal("Sample 文", TextRecognitionLineComposer.Compose(words));
    }

    /// <summary>句読点の前には空白を入れないことを確認する。</summary>
    [Fact]
    internal void Compose_does_not_space_before_closing_punctuation()
    {
        var words = ImmutableArray.Create(Word("す", 0, 30), Word("。", 40, 12));

        Assert.Equal("す。", TextRecognitionLineComposer.Compose(words));
    }

    /// <summary>開き括弧の後には空白を入れないことを確認する。</summary>
    [Fact]
    internal void Compose_does_not_space_after_opening_punctuation()
    {
        var words = ImmutableArray.Create(Word("「", 0, 20), Word("文", 30, 30));

        Assert.Equal("「文", TextRecognitionLineComposer.Compose(words));
    }

    /// <summary>空白だけの単語を無視することを確認する。</summary>
    [Fact]
    internal void Compose_ignores_blank_words()
    {
        var words = ImmutableArray.Create(Word("A", 0, 20), Word(" ", 25, 10), Word("B", 40, 20));

        Assert.Equal("A B", TextRecognitionLineComposer.Compose(words));
    }

    /// <summary>単語が無い場合は空文字を返すことを確認する。</summary>
    [Fact]
    internal void Compose_returns_empty_without_words()
        => Assert.Equal("", TextRecognitionLineComposer.Compose([]));
}
