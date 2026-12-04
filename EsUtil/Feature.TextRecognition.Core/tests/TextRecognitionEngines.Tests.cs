using Xunit;

namespace EsUtil.Feature.TextRecognition.Core.Tests;

/// <summary>文字認識エンジンの識別子と列挙値の対応を検証する。</summary>
public sealed class TextRecognitionEnginesTests
{
    /// <summary>定義済みの識別子をエンジンへ解決する。</summary>
    [Theory]
    [InlineData("auto", TextRecognitionEngine.Auto)]
    [InlineData("oneocr", TextRecognitionEngine.OneOcr)]
    [InlineData("rapidocr", TextRecognitionEngine.RapidOcr)]
    [InlineData("windows-ocr", TextRecognitionEngine.WindowsOcr)]
    internal void TryParse_定義済みの識別子を解決する(string id, TextRecognitionEngine expected)
    {
        Assert.True(TextRecognitionEngines.TryParse(id, out var engine));
        Assert.Equal(expected, engine);
    }

    /// <summary>未定義または空の識別子は自動へ解決し、失敗を返す。</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("unknown")]
    internal void TryParse_未定義の識別子は失敗する(string? id)
    {
        Assert.False(TextRecognitionEngines.TryParse(id, out var engine));
        Assert.Equal(TextRecognitionEngine.Auto, engine);
    }
}
