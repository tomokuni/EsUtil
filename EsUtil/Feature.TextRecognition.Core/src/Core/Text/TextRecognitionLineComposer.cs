using System.Collections.Immutable;
using System.Text;
using EsUtil.Platform.Core.Ocr;

namespace EsUtil.Feature.TextRecognition.Core.Text;

/// <summary>単語の並びから行の文字列を組み立てる（純粋関数）。</summary>
/// <remarks>
/// <b>日本語に余分な空白を入れない</b>: <c>Windows.Media.Ocr</c> の行の文字列は単語を空白で連結するため、
/// そのまま使うと「文 字 認 識」になる。 単語の位置の間隔と文字の種類から、空白を入れるかを決める。<br/>
/// <b>規則</b>:
/// <list type="number">
/// <item><description>どちらかが日本語（かな・漢字・全角）で、間隔が文字の高さの 6 割以下の場合は空白を入れない。</description></item>
/// <item><description>英数字だけの語の間には空白を入れる（英語は単語の区切りが意味を持つ）。</description></item>
/// <item><description>閉じ括弧・句読点の前、開き括弧の後には空白を入れない。</description></item>
/// </list>
/// </remarks>
internal static class TextRecognitionLineComposer
{
    /// <summary>日本語とみなす間隔の上限（文字の高さに対する比率）。</summary>
    private const double JapaneseGapRatio = 0.6;

    /// <summary>単語の並びから行の文字列を組み立てる。</summary>
    /// <param name="words">行を構成する単語（認識した順）。</param>
    /// <returns>組み立てた文字列。 空白だけの単語は無視する。</returns>
    internal static string Compose(ImmutableArray<TextRecognitionWord> words)
    {
        var builder = new StringBuilder();
        TextRecognitionWord? previous = null;
        foreach (var word in words)
        {
            if (string.IsNullOrWhiteSpace(word.Text))
            {
                continue;
            }

            if (previous is { } last && NeedsSpace(last, word))
            {
                builder.Append(' ');
            }

            builder.Append(word.Text);
            previous = word;
        }

        return builder.ToString();
    }

    /// <summary>2 つの単語の間に空白を入れるかを返す。</summary>
    /// <param name="previous">前の単語。</param>
    /// <param name="current">次の単語。</param>
    /// <returns>空白を入れる場合は <see langword="true"/>。</returns>
    internal static bool NeedsSpace(TextRecognitionWord previous, TextRecognitionWord current)
    {
        if (previous.Text.Length == 0 || current.Text.Length == 0)
        {
            return false;
        }

        var last = previous.Text[^1];
        var first = current.Text[0];
        if (IsClosingPunctuation(first) || IsOpeningPunctuation(last))
        {
            return false;
        }

        var previousJapanese = ContainsJapanese(previous.Text);
        var currentJapanese = ContainsJapanese(current.Text);
        if (previousJapanese && currentJapanese)
        {
            var height = Math.Max(previous.Bounds.Height, current.Bounds.Height);
            if (height <= 0)
            {
                return false;
            }

            var gap = current.Bounds.X - previous.Bounds.Right;
            return gap > height * JapaneseGapRatio;
        }

        return true;
    }

    /// <summary>文字列に日本語（かな・漢字・全角の記号）が含まれるかを返す。</summary>
    /// <param name="text">判定する文字列。</param>
    /// <returns>含む場合は <see langword="true"/>。</returns>
    private static bool ContainsJapanese(string text)
    {
        foreach (var c in text)
        {
            if (c is >= '\u2E80' and <= '\u9FFF'
                or >= '\uF900' and <= '\uFAFF'
                or >= '\uFF00' and <= '\uFFEF')
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>閉じ括弧・句読点かを返す。</summary>
    /// <param name="c">判定する文字。</param>
    /// <returns>閉じ括弧・句読点の場合は <see langword="true"/>。</returns>
    private static bool IsClosingPunctuation(char c)
        => c is '。' or '、' or '，' or '．' or '・' or '：' or '；' or '！' or '？'
            or '）' or '］' or '｝' or '」' or '』' or '〉' or '》' or '】' or '〕'
            or ',' or '.' or ':' or ';' or '!' or '?' or ')' or ']' or '}' or '”' or '’';

    /// <summary>開き括弧かを返す。</summary>
    /// <param name="c">判定する文字。</param>
    /// <returns>開き括弧の場合は <see langword="true"/>。</returns>
    private static bool IsOpeningPunctuation(char c)
        => c is '（' or '［' or '｛' or '「' or '『' or '〈' or '《' or '【' or '〔'
            or '(' or '[' or '{' or '“' or '‘';
}
