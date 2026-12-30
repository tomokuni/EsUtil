using EsUtil.Platform.Core.Ocr;

namespace EsUtil.Feature.TextRecognition.Core.Language;

/// <summary>優先する言語の並びから、実際に使う言語を選ぶ（純粋関数）。</summary>
/// <remarks>
/// <b>日本語 → 英語 → 先頭の順</b>に探す（画面の文字は日本語と英数字が中心のため）。 一致は言語タグの前方一致で行う
/// （<c>ja</c> は <c>ja-JP</c> に一致する）。
/// </remarks>
internal static class TextRecognitionLanguageSelection
{
    /// <summary>優先する言語の並びから、実際に使う言語を選ぶ。</summary>
    /// <param name="languages">利用できる言語（取得元の順）。</param>
    /// <param name="preferredLanguageTags">優先する言語タグ（先頭ほど優先）。</param>
    /// <returns>選んだ言語。 利用できる言語が無い場合は <see langword="null"/>。</returns>
    internal static TextRecognitionLanguage? Select(
        IReadOnlyList<TextRecognitionLanguage> languages,
        IReadOnlyList<string> preferredLanguageTags)
    {
        if (languages.Count == 0)
        {
            return null;
        }

        foreach (var tag in preferredLanguageTags)
        {
            if (string.IsNullOrWhiteSpace(tag))
            {
                continue;
            }

            foreach (var language in languages)
            {
                if (Matches(language.LanguageTag, tag))
                {
                    return language;
                }
            }
        }

        return languages[0];
    }

    /// <summary>言語タグが優先するタグに一致するかを返す。</summary>
    /// <param name="languageTag">利用できる言語のタグ。</param>
    /// <param name="preferred">優先するタグ（<c>ja</c> 等）。</param>
    /// <returns>一致する場合は <see langword="true"/>。</returns>
    private static bool Matches(string languageTag, string preferred)
        => string.Equals(languageTag, preferred, StringComparison.OrdinalIgnoreCase)
            || languageTag.StartsWith(preferred + "-", StringComparison.OrdinalIgnoreCase);
}
