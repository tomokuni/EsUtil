using System.Globalization;
using System.Text;

namespace EsUtil.Feature.ZenHan.Core.Internal;


/// <summary>ユーティリティ系の補助メソッドをまとめて提供する静的ユーティリティクラスです。</summary>
internal static class Helper
{
    /// <summary>"U+XXXX" 形式の文字列を対応する Unicode 文字列に変換します。</summary>
    /// <param name="s">変換対象の文字列（例: "U+3042" または "U+3042 U+3044"）。</param>
    /// <returns>変換後の文字列。不正な定義はそのまま保持します。</returns>
    public static string DecodeUnicodeNotation(string s)
    {
        if (string.IsNullOrEmpty(s))
        {
            return s;
        }

        StringBuilder? builder = null;
        var unchangedStart = 0;
        var position = 0;
        while (position < s.Length)
        {
            if ((s[position] is 'U' or 'u')
                && position + 2 < s.Length
                && s[position + 1] == '+')
            {
                var hexStart = position + 2;
                var hexLength = 0;
                while (hexLength < 6
                    && hexStart + hexLength < s.Length
                    && IsHexDigit(s[hexStart + hexLength]))
                {
                    hexLength++;
                }

                if (hexLength >= 4)
                {
                    var following = hexStart + hexLength;
                    if (following == s.Length || s[following] == ' ')
                    {
                        builder ??= new StringBuilder(s.Length);
                        builder.Append(s, unchangedStart, position - unchangedStart);

                        var isValid = int.TryParse(
                            s.AsSpan(hexStart, hexLength),
                            NumberStyles.HexNumber,
                            CultureInfo.InvariantCulture,
                            out var codePoint)
                            && codePoint <= 0x10FFFF
                            && (codePoint < 0xD800 || codePoint > 0xDFFF);

                        if (isValid)
                        {
                            builder.Append(char.ConvertFromUtf32(codePoint));
                            position = following;
                            if (position < s.Length && s[position] == ' ')
                            {
                                position++;
                            }
                        }
                        else
                        {
                            var matchEnd = following;
                            if (matchEnd < s.Length && s[matchEnd] == ' ')
                            {
                                matchEnd++;
                            }

                            builder.Append(s, position, matchEnd - position);
                            position = matchEnd;
                        }

                        unchangedStart = position;
                        continue;
                    }
                }
            }

            position++;
        }

        if (builder is null)
        {
            return s;
        }

        builder.Append(s, unchangedStart, s.Length - unchangedStart);
        return builder.ToString();
    }

    private static bool IsHexDigit(char c)
        => c is >= '0' and <= '9'
            or >= 'A' and <= 'F'
            or >= 'a' and <= 'f';
}
