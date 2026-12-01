using System.Text;
using EsUtil.Feature.TextRecognition.RapidOcr.Internal;
using Xunit;

namespace EsUtil.Feature.TextRecognition.RapidOcr.Tests;

/// <summary><see cref="RapidOcrCtcDecoder"/> の検証。</summary>
public sealed class RapidOcrCtcDecoderTests
{
    /// <summary>空白と連続する同じクラスを読み飛ばすことを確認する。</summary>
    [Fact]
    internal void Decode_skips_blank_and_repeats()
    {
        // 0=空白, 1=あ, 2=い, 3=スペース
        float[,] logits = { { 0.9f, 0.1f, 0f, 0f }, { 0.1f, 0.9f, 0f, 0f }, { 0.1f, 0.9f, 0f, 0f }, { 0.9f, 0.1f, 0f, 0f }, { 0.1f, 0f, 0.9f, 0f } };
        var dictionary = CreateDictionary("あ", "い");

        var (text, score) = RapidOcrCtcDecoder.Decode((t, c) => logits[t, c], 5, 4, dictionary);

        Assert.Equal("あい", text);
        Assert.True(score > 0.8, $"score={score}");
    }

    /// <summary>同じ文字が連続する場合は空白を挟んで 2 文字になることを確認する。</summary>
    [Fact]
    internal void Decode_keeps_repeated_characters_separated_by_blank()
    {
        float[,] logits = { { 0.1f, 0.9f, 0f }, { 0.9f, 0.1f, 0f }, { 0.1f, 0.9f, 0f } };
        var dictionary = CreateDictionary("あ");

        var (text, _) = RapidOcrCtcDecoder.Decode((t, c) => logits[t, c], 3, 3, dictionary);

        Assert.Equal("ああ", text);
    }

    /// <summary>文字が無い場合は空文字と 0 の確信度を返すことを確認する。</summary>
    [Fact]
    internal void Decode_returns_empty_without_characters()
    {
        float[,] logits = { { 0.9f, 0.1f }, { 0.9f, 0.1f } };
        var dictionary = CreateDictionary("あ");

        var (text, score) = RapidOcrCtcDecoder.Decode((t, c) => logits[t, c], 2, 2, dictionary);

        Assert.Equal("", text);
        Assert.Equal(0, score);
    }

    /// <summary>テスト用の辞書を作る。</summary>
    /// <param name="lines">辞書の行。</param>
    /// <returns>辞書。</returns>
    private static RapidOcrDictionary CreateDictionary(params string[] lines)
    {
        var path = Path.Combine(Path.GetTempPath(), "rapidocr-ctc-" + Guid.NewGuid().ToString("N") + ".txt");
        File.WriteAllText(path, string.Join("\n", lines), new UTF8Encoding(false));
        try
        {
            return new RapidOcrDictionary(path);
        }
        finally
        {
            File.Delete(path);
        }
    }
}