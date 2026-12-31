using System.Text;
using EsUtil.Feature.TextRecognition.RapidOcr.Internal;
using Xunit;

namespace EsUtil.Feature.TextRecognition.RapidOcr.Tests;

/// <summary><see cref="RapidOcrDictionary"/> の検証。</summary>
public sealed class RapidOcrDictionaryTests
{
    /// <summary>0 は空白、1 から辞書の行、最後は半角スペースになることを確認する。</summary>
    [Fact]
    internal void Resolve_maps_class_indices()
    {
        var dictionary = CreateDictionary("あ", "い");

        Assert.Equal(char.MinValue, dictionary.Resolve(0));
        Assert.Equal('あ', dictionary.Resolve(1));
        Assert.Equal('い', dictionary.Resolve(2));
        Assert.Equal(' ', dictionary.Resolve(3));
    }

    /// <summary>範囲外の添字でも例外にしないことを確認する。</summary>
    [Fact]
    internal void Resolve_handles_out_of_range()
    {
        var dictionary = CreateDictionary("あ");

        Assert.Equal(' ', dictionary.Resolve(100));
        Assert.Equal(char.MinValue, dictionary.Resolve(-1));
    }

    /// <summary>テスト用の辞書を作る。</summary>
    /// <param name="lines">辞書の行。</param>
    /// <returns>辞書。</returns>
    private static RapidOcrDictionary CreateDictionary(params string[] lines)
    {
        var path = Path.Combine(Path.GetTempPath(), "rapidocr-dict-" + Guid.NewGuid().ToString("N") + ".txt");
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