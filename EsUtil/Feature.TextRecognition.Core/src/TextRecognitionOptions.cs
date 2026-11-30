namespace EsUtil.Feature.TextRecognition;

/// <summary>文字認識の調整値（開発者が部品へ渡す不変の値）。</summary>
/// <remarks>
/// <b>利用者が決める設定ではない</b>（設定画面の項目と 1 対 1 にならない）。 言語の優先順位だけを持つ。
/// </remarks>
public sealed record TextRecognitionOptions
{
    /// <summary>優先する言語タグの既定値（日本語 → 英語の順）。</summary>
    private static readonly string[] s_defaultLanguageTags = ["ja", "en"];

    /// <summary>優先する言語タグの並びを取得する。</summary>
    /// <value>先頭ほど優先される。 一致する言語が無い場合は取得できた先頭の言語を使う。</value>
    public IReadOnlyList<string> PreferredLanguageTags { get; init; } = s_defaultLanguageTags;

    /// <summary>既定の調整値を取得する。</summary>
    public static TextRecognitionOptions Default { get; } = new();
}
