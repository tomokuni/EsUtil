using static EsUtil.Feature.ZenHan.Core.Internal.Define;

namespace EsUtil.Feature.ZenHan.Core.Internal;

/// <summary>変換のモード設定から <see cref="ConvertPairs"/> を組み立てます。</summary>
/// <remarks>設定のカテゴリごとに定義の集まりを選び、1 つの変換ペア集合へまとめます。</remarks>
internal static class ConversionPairBuilder
{
    /// <summary>モード設定に従って変換ペアを組み立てます。</summary>
    /// <param name="options">変換のモード設定。</param>
    /// <returns>組み立てた変換ペア。</returns>
    public static ConvertPairs Build(ZenHanConversionOptions options)
    {
        List<(string Source, string Target)> pairs = [];

        AddMode(pairs, options.NumberMode, GroupOf.Ascii.Numeric);
        AddMode(pairs, options.AlphabetMode, GroupOf.Ascii.Alphabet);

        AddMode(pairs, options.SymbolParenthesisMode, NameOf.Ascii.ParenthesisLeft);
        AddMode(pairs, options.SymbolParenthesisMode, NameOf.Ascii.ParenthesisRight);
        AddMode(pairs, options.SymbolSquareBracketMode, NameOf.Ascii.SquareBracketLeft);
        AddMode(pairs, options.SymbolSquareBracketMode, NameOf.Ascii.SquareBracketRight);
        AddMode(pairs, options.SymbolCurlyBracketMode, NameOf.Ascii.CurlyBracketLeft);
        AddMode(pairs, options.SymbolCurlyBracketMode, NameOf.Ascii.CurlyBracketRight);
        AddMode(pairs, options.SymbolDoubleQuoteMode, NameOf.Ascii.DoubleQuote);
        AddMode(pairs, options.SymbolSingleQuoteMode, NameOf.Ascii.SingleQuote);
        AddMode(pairs, options.SymbolCommaMode, NameOf.Ascii.Comma);
        AddMode(pairs, options.SymbolPeriodMode, NameOf.Ascii.Period);
        AddMode(pairs, options.SymbolColonMode, NameOf.Ascii.Colon);
        AddMode(pairs, options.SymbolSemicolonMode, NameOf.Ascii.Semicolon);
        AddMode(pairs, options.SymbolLessThanMode, NameOf.Ascii.LessThan);
        AddMode(pairs, options.SymbolEqualMode, NameOf.Ascii.Equal);
        AddMode(pairs, options.SymbolGreaterThanMode, NameOf.Ascii.GreaterThan);
        AddMode(pairs, options.SymbolPlusMode, NameOf.Ascii.Plus);
        AddMode(pairs, options.SymbolHyphenMinusMode, NameOf.Ascii.HyphenMinus);
        AddMode(pairs, options.SymbolExclamationMode, NameOf.Ascii.Exclamation);
        AddMode(pairs, options.SymbolSharpMode, NameOf.Ascii.Sharp);
        AddMode(pairs, options.SymbolDollarMode, NameOf.Ascii.Dollar);
        AddMode(pairs, options.SymbolPercentMode, NameOf.Ascii.Percent);
        AddMode(pairs, options.SymbolAmpersandMode, NameOf.Ascii.Ampersand);
        AddMode(pairs, options.SymbolAsteriskMode, NameOf.Ascii.Asterisk);
        AddMode(pairs, options.SymbolSlashMode, NameOf.Ascii.Slash);
        AddMode(pairs, options.SymbolQuestionMode, NameOf.Ascii.Question);
        AddMode(pairs, options.SymbolAtMode, NameOf.Ascii.At);
        AddMode(pairs, options.SymbolCaretMode, NameOf.Ascii.Caret);
        AddMode(pairs, options.SymbolUnderBarMode, NameOf.Ascii.UnderBar);
        AddMode(pairs, options.SymbolBackquoteMode, NameOf.Ascii.Backquote);
        AddMode(pairs, options.SymbolVerticalBarMode, NameOf.Ascii.VerticalBar);
        AddMode(pairs, options.SymbolTildeMode, NameOf.Ascii.Tilde);
        AddMode(pairs, options.SymbolSpaceMode, NameOf.Ascii.Space);

        AddMode(pairs, options.KanaVoiceMode, NameOf.Kana.Voice);
        AddMode(pairs, options.KanaSemiVoiceMode, NameOf.Kana.SemiVoice);
        AddMode(pairs, options.KanaMiddleDotMode, NameOf.Kana.MiddleDot);
        AddMode(pairs, options.KanaLeftCornerBracketMode, NameOf.Kana.LeftCornerBracket);
        AddMode(pairs, options.KanaRightCornerBracketMode, NameOf.Kana.RightCornerBracket);

        AddPunctuation(pairs, options.KanaProlongMode, NameOf.Kana.Prolong);
        AddPunctuation(pairs, options.KanaPeriodMode, NameOf.Kana.Period);
        AddPunctuation(pairs, options.KanaCommaMode, NameOf.Kana.Comma);

        AddKanaSequences(pairs, options);
        AddYen(pairs, options.BackslashHanMode, "\\");
        AddYen(pairs, options.BackslashZenMode, "＼");
        AddYen(pairs, options.YenHanMode, "¥");
        AddYen(pairs, options.YenZenMode, "￥");
        AddSpecialCharacters(pairs, options);

        return new ConvertPairs(pairs);
    }

    /// <summary>全角・半角の方向に応じた定義の集まりを追加します。</summary>
    /// <param name="pairs">追加先の変換ペア。</param>
    /// <param name="mode">変換方向。</param>
    /// <param name="entry">全角・半角の双方向の定義。</param>
    private static void AddMode(
        List<(string Source, string Target)> pairs,
        ZenHanConversionMode mode,
        IZenHanConverterToHanToZen entry)
    {
        switch (mode)
        {
            case ZenHanConversionMode.ToHan:
                pairs.AddRange(entry.ToHanMap);
                break;
            case ZenHanConversionMode.ToZen:
                pairs.AddRange(entry.ToZenMap);
                break;
        }
    }

    /// <summary>かな約物の方向に応じた定義の集まりを追加します。</summary>
    /// <param name="pairs">追加先の変換ペア。</param>
    /// <param name="mode">変換方向。</param>
    /// <param name="entry">かな約物の定義。</param>
    private static void AddPunctuation(
        List<(string Source, string Target)> pairs,
        ZenHanPunctuationMode mode,
        IZenHanConverterToHanToZen entry)
    {
        switch (mode)
        {
            case ZenHanPunctuationMode.ToHan:
                pairs.AddRange(entry.ToHanMap);
                break;
            case ZenHanPunctuationMode.ToZen:
                pairs.AddRange(entry.ToZenMap);
                break;
            case ZenHanPunctuationMode.ToAscii when entry is IZenHanConverterToAscii ascii:
                pairs.AddRange(ascii.ToAsciiMap);
                break;
        }
    }

    /// <summary>かな（半角カナ・全角カタカナ・全角ひらがな）の定義の集まりを追加します。</summary>
    /// <param name="pairs">追加先の変換ペア。</param>
    /// <param name="options">変換のモード設定。</param>
    private static void AddKanaSequences(List<(string Source, string Target)> pairs, ZenHanConversionOptions options)
    {
        switch (options.KanaHanMode)
        {
            case ZenHanKanaConversionMode.ToZenKatakana:
                pairs.AddRange(GroupOf.Kana.Kata.ToZenMap);
                break;
            case ZenHanKanaConversionMode.ToZenHiragana:
                pairs.AddRange(GroupOf.Kana.Hira.ToZenMap);
                break;
        }

        switch (options.KanaZenKatakanaMode)
        {
            case ZenHanKanaConversionMode.ToHan:
                pairs.AddRange(GroupOf.Kana.Kata.ToHanMap);
                break;
            case ZenHanKanaConversionMode.ToZenHiragana:
                pairs.AddRange(GroupOf.Kana.ToHiraMap);
                break;
        }

        switch (options.KanaZenHiraganaMode)
        {
            case ZenHanKanaConversionMode.ToHan:
                pairs.AddRange(GroupOf.Kana.Hira.ToHanMap);
                break;
            case ZenHanKanaConversionMode.ToZenHiragana:
                pairs.AddRange(GroupOf.Kana.ToKataMap);
                break;
        }
    }

    /// <summary>バックスラッシュ・円記号の変換ペアを追加します。</summary>
    /// <param name="pairs">追加先の変換ペア。</param>
    /// <param name="mode">変換先。</param>
    /// <param name="source">変換元の文字。</param>
    private static void AddYen(List<(string Source, string Target)> pairs, ZenHanYenConversionMode mode, string source)
    {
        var target = mode switch
        {
            ZenHanYenConversionMode.ToHanBackslash => "\\",
            ZenHanYenConversionMode.ToZenBackslash => "＼",
            ZenHanYenConversionMode.ToHanYen => "¥",
            ZenHanYenConversionMode.ToZenYen => "￥",
            _ => null,
        };

        if (target is not null)
        {
            pairs.Add((source, target));
        }
    }

    /// <summary>タブと改行の変換ペアを追加します。</summary>
    /// <param name="pairs">追加先の変換ペア。</param>
    /// <param name="options">変換のモード設定。</param>
    private static void AddSpecialCharacters(List<(string Source, string Target)> pairs, ZenHanConversionOptions options)
    {
        switch (options.TabSpaceMode)
        {
            case ZenHanSpecialConversionMode.ToHanSpace:
                pairs.Add(("\t", " "));
                break;
            case ZenHanSpecialConversionMode.ToZenSpace:
                pairs.Add(("\t", "　"));
                break;
            case ZenHanSpecialConversionMode.Remove:
                pairs.Add(("\t", ""));
                break;
        }

        var newline = options.NewlineMode switch
        {
            ZenHanSpecialConversionMode.ToHanSpace => " ",
            ZenHanSpecialConversionMode.ToZenSpace => "　",
            ZenHanSpecialConversionMode.Remove => "",
            _ => null,
        };

        if (newline is not null)
        {
            pairs.Add(("\r\n", newline));
            pairs.Add(("\n", newline));
            pairs.Add(("\r", newline));
        }
    }
}
