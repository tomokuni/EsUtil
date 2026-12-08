using System.Collections.Immutable;
using EsUtil.Platform.Core.Geometry;
using Xunit;

namespace EsUtil.Feature.TextRecognition.Core.Tests;

/// <summary><see cref="TextRecognitionDocument"/> の検証。</summary>
public sealed class TextRecognitionDocumentTests
{
    /// <summary>行を改行で連結した文字列を返すことを確認する。</summary>
    [Fact]
    internal void Text_joins_lines_with_crlf()
    {
        var document = new TextRecognitionDocument(
            10,
            10,
            "ja",
            "test",
            ImmutableArray.Create(
                new TextRecognitionDocumentLine("1 行目", new EsRectInt(0, 0, 10, 10), []),
                new TextRecognitionDocumentLine("2 行目", new EsRectInt(0, 10, 10, 10), [])));

        Assert.Equal("1 行目\r\n2 行目", document.Text);
    }

    /// <summary>行が無い場合は空文字を返すことを確認する。</summary>
    [Fact]
    internal void Text_returns_empty_without_lines()
        => Assert.Equal("", new TextRecognitionDocument().Text);

    /// <summary>画像の大きさを幅と高さから返すことを確認する。</summary>
    [Fact]
    internal void ImageSize_uses_dimensions()
    {
        var document = new TextRecognitionDocument(640, 480, "ja", "test", []);

        Assert.Equal(640d, document.ImageSize.Width);
        Assert.Equal(480d, document.ImageSize.Height);
    }
}
