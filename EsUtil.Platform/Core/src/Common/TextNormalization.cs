namespace EsUtil.Platform.Core.Common;

/// <summary>テキストの改行表記を正規化する共通処理。</summary>
public static class TextNormalization
{
    /// <summary><c>\r\n</c> と <c>\r</c> を <c>\n</c>へ揃える。</summary>
    /// <param name="text">正規化するテキスト。</param>
    /// <returns>改行を <c>\n</c>へ揃えたテキスト。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> が null の場合。</exception>
    public static string NormalizeLineEndings(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
    }
}
