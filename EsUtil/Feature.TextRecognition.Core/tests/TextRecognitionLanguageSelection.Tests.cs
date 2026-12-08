using EsUtil.Feature.TextRecognition.Core.Language;
using EsUtil.Platform.Core.Ocr;
using Xunit;

namespace EsUtil.Feature.TextRecognition.Core.Tests;

/// <summary><see cref="TextRecognitionLanguageSelection"/> の検証。</summary>
public sealed class TextRecognitionLanguageSelectionTests
{
    private static readonly TextRecognitionLanguage s_japanese = new("ja-JP", "日本語");
    private static readonly TextRecognitionLanguage s_english = new("en-US", "English");
    private static readonly TextRecognitionLanguage s_german = new("de-DE", "Deutsch");
    private static readonly string[] s_default = ["ja", "en"];

    /// <summary>日本語が優先されることを確認する。</summary>
    [Fact]
    internal void Select_prefers_japanese()
        => Assert.Equal(s_japanese, TextRecognitionLanguageSelection.Select([s_english, s_japanese], s_default));

    /// <summary>日本語が無い場合は英語を選ぶことを確認する。</summary>
    [Fact]
    internal void Select_falls_back_to_english()
        => Assert.Equal(s_english, TextRecognitionLanguageSelection.Select([s_german, s_english], s_default));

    /// <summary>どれも一致しない場合は先頭を選ぶことを確認する。</summary>
    [Fact]
    internal void Select_falls_back_to_first()
        => Assert.Equal(s_german, TextRecognitionLanguageSelection.Select([s_german, s_english], ["fr"]));

    /// <summary>言語が無い場合は null を返すことを確認する。</summary>
    [Fact]
    internal void Select_returns_null_without_languages()
        => Assert.Null(TextRecognitionLanguageSelection.Select([], s_default));

    /// <summary>地域付きのタグが前方一致で一致することを確認する。</summary>
    [Fact]
    internal void Select_matches_region_tag()
        => Assert.Equal(s_japanese, TextRecognitionLanguageSelection.Select([s_japanese], ["ja"]));

    /// <summary>空の優先タグは無視されることを確認する。</summary>
    [Fact]
    internal void Select_ignores_blank_preferred_tags()
        => Assert.Equal(s_english, TextRecognitionLanguageSelection.Select([s_english], ["", "en"]));
}
