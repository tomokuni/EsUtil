using Xunit;

namespace EsUtil.Feature.ZenHan.Tests;

/// <summary><see cref="ZenHanConversionEngine"/> の変換動作を検証します。</summary>
public class ZenHanConversionEngineTests
{
    [Fact]
    internal void Constructor_nullなら例外を送出する()
    {
        Assert.Throws<ArgumentNullException>(() => new ZenHanConversionEngine(null!));
    }

    [Fact]
    internal void Constructor_置換ルールがnullなら例外を送出する()
    {
        var options = new ZenHanConversionOptions { ReplacementRules = null! };

        Assert.Throws<ArgumentNullException>(() => new ZenHanConversionEngine(options));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    internal void Constructor_正規表現のタイムアウトが正の値でなければ例外を送出する(int seconds)
    {
        var options = new ZenHanConversionOptions { RegexMatchTimeout = TimeSpan.FromSeconds(seconds) };

        Assert.Throws<ArgumentOutOfRangeException>(() => new ZenHanConversionEngine(options));
    }

    [Fact]
    internal void Convert_nullは空文字を返す()
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions());

        Assert.Equal(string.Empty, engine.Convert(null!));
    }

    [Fact]
    internal void Convert_空文字はそのまま返す()
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions());

        Assert.Equal(string.Empty, engine.Convert(string.Empty));
    }

    [Fact]
    internal void Convert_正規化を常に適用する()
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions());

        Assert.Equal("ガ -", engine.Convert("カ゛\u00A0\u2010"));
    }

    [Theory]
    [InlineData(ZenHanConversionMode.ToHan, "０１２３４５６７８９", "0123456789")]
    [InlineData(ZenHanConversionMode.ToZen, "0123456789", "０１２３４５６７８９")]
    [InlineData(ZenHanConversionMode.None, "０１２３４５６７８９", "０１２３４５６７８９")]
    internal void Convert_数字変換モードに応じた変換を行う(ZenHanConversionMode mode, string input, string expected)
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions { NumberMode = mode });

        Assert.Equal(expected, engine.Convert(input));
    }

    [Theory]
    [InlineData(ZenHanConversionMode.ToHan, "ＡＢＣａｂｃ", "ABCabc")]
    [InlineData(ZenHanConversionMode.ToZen, "ABCabc", "ＡＢＣａｂｃ")]
    [InlineData(ZenHanConversionMode.None, "ＡＢＣａｂｃ", "ＡＢＣａｂｃ")]
    internal void Convert_英字変換モードに応じた変換を行う(ZenHanConversionMode mode, string input, string expected)
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions { AlphabetMode = mode });

        Assert.Equal(expected, engine.Convert(input));
    }

    [Theory]
    [InlineData(ZenHanConversionMode.ToHan, "（）", "()")]
    [InlineData(ZenHanConversionMode.ToZen, "()", "（）")]
    internal void Convert_丸括弧変換モードに応じた変換を行う(ZenHanConversionMode mode, string input, string expected)
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions { SymbolParenthesisMode = mode });

        Assert.Equal(expected, engine.Convert(input));
    }

    [Theory]
    [InlineData(ZenHanConversionMode.ToHan, "［］｛｝", "[]{}")]
    [InlineData(ZenHanConversionMode.ToZen, "[]{}", "［］｛｝")]
    internal void Convert_角括弧と波括弧変換モードに応じた変換を行う(ZenHanConversionMode mode, string input, string expected)
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions
        {
            SymbolSquareBracketMode = mode,
            SymbolCurlyBracketMode = mode,
        });

        Assert.Equal(expected, engine.Convert(input));
    }

    [Theory]
    [InlineData(ZenHanConversionMode.ToHan, "！", "!")]
    [InlineData(ZenHanConversionMode.ToZen, "!", "！")]
    internal void Convert_感嘆符変換モードに応じた変換を行う(ZenHanConversionMode mode, string input, string expected)
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions { SymbolExclamationMode = mode });

        Assert.Equal(expected, engine.Convert(input));
    }

    [Theory]
    [InlineData(ZenHanConversionMode.ToHan, "　", " ")]
    [InlineData(ZenHanConversionMode.ToZen, " ", "　")]
    internal void Convert_スペース変換モードに応じた変換を行う(ZenHanConversionMode mode, string input, string expected)
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions { SymbolSpaceMode = mode });

        Assert.Equal(expected, engine.Convert(input));
    }

    [Fact]
    internal void Convert_複数の記号変換を同時に適用する()
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions
        {
            SymbolCommaMode = ZenHanConversionMode.ToHan,
            SymbolPeriodMode = ZenHanConversionMode.ToHan,
            SymbolColonMode = ZenHanConversionMode.ToHan,
            SymbolSemicolonMode = ZenHanConversionMode.ToHan,
        });

        Assert.Equal(",.:;", engine.Convert("，．：；"));
    }

    [Fact]
    internal void Convert_並行して同じ変換を実行する()
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions
        {
            NumberMode = ZenHanConversionMode.ToHan,
            AlphabetMode = ZenHanConversionMode.ToHan,
            KanaHanMode = ZenHanKanaConversionMode.ToZenKatakana,
        });
        var results = new string[16];
        using var start = new Barrier(results.Length);

        var threads = new Thread[results.Length];
        for (var index = 0; index < threads.Length; index++)
        {
            var slot = index;
            threads[slot] = new Thread(() =>
            {
                start.SignalAndWait();
                results[slot] = engine.Convert("ＡＢＣ１２３ｱｲｳ");
            })
            {
                IsBackground = true,
            };
            threads[slot].Start();
        }

        foreach (var thread in threads)
        {
            thread.Join();
        }

        Assert.All(results, result => Assert.Equal("ABC123アイウ", result));
    }

    [Theory]
    [InlineData(ZenHanKanaConversionMode.ToZenKatakana, "ｱｲｳｴｵ", "アイウエオ")]
    [InlineData(ZenHanKanaConversionMode.ToZenHiragana, "ｱｲｳｴｵ", "あいうえお")]
    internal void Convert_半角カナ変換モードに応じた変換を行う(ZenHanKanaConversionMode mode, string input, string expected)
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions { KanaHanMode = mode });

        Assert.Equal(expected, engine.Convert(input));
    }

    [Theory]
    [InlineData(ZenHanKanaConversionMode.ToHan, "アイウエオ", "ｱｲｳｴｵ")]
    [InlineData(ZenHanKanaConversionMode.ToZenHiragana, "アイウエオ", "あいうえお")]
    internal void Convert_全角カタカナ変換モードに応じた変換を行う(ZenHanKanaConversionMode mode, string input, string expected)
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions { KanaZenKatakanaMode = mode });

        Assert.Equal(expected, engine.Convert(input));
    }

    [Theory]
    [InlineData(ZenHanKanaConversionMode.ToHan, "あいうえお", "ｱｲｳｴｵ")]
    [InlineData(ZenHanKanaConversionMode.ToZenHiragana, "あいうえお", "アイウエオ")]
    internal void Convert_全角ひらがな変換モードに応じた変換を行う(ZenHanKanaConversionMode mode, string input, string expected)
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions { KanaZenHiraganaMode = mode });

        Assert.Equal(expected, engine.Convert(input));
    }

    [Theory]
    [InlineData(ZenHanConversionMode.ToHan, "゛゜・「」", "ﾞﾟ･｢｣")]
    [InlineData(ZenHanConversionMode.ToZen, "ﾞﾟ･｢｣", "゛゜・「」")]
    internal void Convert_かな記号変換モードに応じた変換を行う(ZenHanConversionMode mode, string input, string expected)
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions
        {
            KanaVoiceMode = mode,
            KanaSemiVoiceMode = mode,
            KanaMiddleDotMode = mode,
            KanaLeftCornerBracketMode = mode,
            KanaRightCornerBracketMode = mode,
        });

        Assert.Equal(expected, engine.Convert(input));
    }

    [Theory]
    [InlineData(ZenHanPunctuationMode.ToHan, "ー。、", "ｰ｡､")]
    [InlineData(ZenHanPunctuationMode.ToZen, "ｰ｡､", "ー。、")]
    [InlineData(ZenHanPunctuationMode.ToAscii, "ーｰ。｡、､", "--..,,")]
    internal void Convert_かな約物変換モードに応じた変換を行う(ZenHanPunctuationMode mode, string input, string expected)
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions
        {
            KanaProlongMode = mode,
            KanaPeriodMode = mode,
            KanaCommaMode = mode,
        });

        Assert.Equal(expected, engine.Convert(input));
    }

    [Theory]
    [InlineData(ZenHanSpecialConversionMode.ToHanSpace, "A\tB", "A B")]
    [InlineData(ZenHanSpecialConversionMode.ToZenSpace, "A\tB", "A　B")]
    [InlineData(ZenHanSpecialConversionMode.Remove, "A\tB", "AB")]
    [InlineData(ZenHanSpecialConversionMode.None, "A\tB", "A\tB")]
    internal void Convert_タブ変換モードに応じた変換を行う(ZenHanSpecialConversionMode mode, string input, string expected)
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions { TabSpaceMode = mode });

        Assert.Equal(expected, engine.Convert(input));
    }

    [Theory]
    [InlineData(ZenHanSpecialConversionMode.ToHanSpace, "A\r\nB\nC\rD", "A B C D")]
    [InlineData(ZenHanSpecialConversionMode.ToZenSpace, "A\r\nB", "A　B")]
    [InlineData(ZenHanSpecialConversionMode.Remove, "A\r\nB", "AB")]
    [InlineData(ZenHanSpecialConversionMode.None, "A\r\nB", "A\r\nB")]
    internal void Convert_改行変換モードに応じた変換を行う(ZenHanSpecialConversionMode mode, string input, string expected)
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions { NewlineMode = mode });

        Assert.Equal(expected, engine.Convert(input));
    }

    [Theory]
    [InlineData(ZenHanSpecialConversionMode.ToHanSpace, "A   B", "A B")]
    [InlineData(ZenHanSpecialConversionMode.ToHanSpace, "A 　B", "A B")]
    [InlineData(ZenHanSpecialConversionMode.ToZenSpace, "A   B", "A　B")]
    [InlineData(ZenHanSpecialConversionMode.Remove, "A   B", "AB")]
    [InlineData(ZenHanSpecialConversionMode.None, "A   B", "A   B")]
    internal void Convert_連続スペース変換モードに応じた変換を行う(ZenHanSpecialConversionMode mode, string input, string expected)
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions { MultiSpaceMode = mode });

        Assert.Equal(expected, engine.Convert(input));
    }

    [Theory]
    [InlineData(ZenHanYenConversionMode.ToHanBackslash, "\\", "\\")]
    [InlineData(ZenHanYenConversionMode.ToZenBackslash, "\\", "＼")]
    [InlineData(ZenHanYenConversionMode.ToHanYen, "\\", "¥")]
    [InlineData(ZenHanYenConversionMode.ToZenYen, "\\", "￥")]
    [InlineData(ZenHanYenConversionMode.None, "\\", "\\")]
    internal void Convert_半角バックスラッシュ変換モードに応じた変換を行う(ZenHanYenConversionMode mode, string input, string expected)
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions { BackslashHanMode = mode });

        Assert.Equal(expected, engine.Convert(input));
    }

    [Theory]
    [InlineData(ZenHanYenConversionMode.ToHanBackslash, "＼", "\\")]
    [InlineData(ZenHanYenConversionMode.ToZenBackslash, "＼", "＼")]
    [InlineData(ZenHanYenConversionMode.ToHanYen, "＼", "¥")]
    [InlineData(ZenHanYenConversionMode.ToZenYen, "＼", "￥")]
    internal void Convert_全角バックスラッシュ変換モードに応じた変換を行う(ZenHanYenConversionMode mode, string input, string expected)
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions { BackslashZenMode = mode });

        Assert.Equal(expected, engine.Convert(input));
    }

    [Theory]
    [InlineData(ZenHanYenConversionMode.ToHanBackslash, "¥", "\\")]
    [InlineData(ZenHanYenConversionMode.ToZenBackslash, "¥", "＼")]
    [InlineData(ZenHanYenConversionMode.ToHanYen, "¥", "¥")]
    [InlineData(ZenHanYenConversionMode.ToZenYen, "¥", "￥")]
    internal void Convert_半角円記号変換モードに応じた変換を行う(ZenHanYenConversionMode mode, string input, string expected)
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions { YenHanMode = mode });

        Assert.Equal(expected, engine.Convert(input));
    }

    [Theory]
    [InlineData(ZenHanYenConversionMode.ToHanBackslash, "￥", "\\")]
    [InlineData(ZenHanYenConversionMode.ToZenBackslash, "￥", "＼")]
    [InlineData(ZenHanYenConversionMode.ToHanYen, "￥", "¥")]
    [InlineData(ZenHanYenConversionMode.ToZenYen, "￥", "￥")]
    internal void Convert_全角円記号変換モードに応じた変換を行う(ZenHanYenConversionMode mode, string input, string expected)
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions { YenZenMode = mode });

        Assert.Equal(expected, engine.Convert(input));
    }

    [Fact]
    internal void Convert_ユーザー定義の通常置換を適用する()
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions
        {
            ReplacementRules = [new ZenHanReplacementRule("aaa", "bbb")],
        });

        Assert.Equal("bbb", engine.Convert("aaa"));
    }

    [Fact]
    internal void Convert_ユーザー定義の正規表現置換を適用する()
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions
        {
            ReplacementRules = [new ZenHanReplacementRule(@"\d+", "NUM", IsRegex: true)],
        });

        Assert.Equal("NUM", engine.Convert("123"));
    }

    [Fact]
    internal void Convert_ユーザー定義の正規表現置換でキャプチャを使う()
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions
        {
            ReplacementRules = [new ZenHanReplacementRule(@"(\d+)", "[$1]", IsRegex: true)],
        });

        Assert.Equal("A[12]B[34]", engine.Convert("A12B34"));
    }

    [Fact]
    internal void Convert_検索文字列が空の置換ルールはスキップする()
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions
        {
            ReplacementRules = [new ZenHanReplacementRule("", "bbb")],
        });

        Assert.Equal("aaa", engine.Convert("aaa"));
    }

    [Fact]
    internal void Convert_不正な正規表現の置換ルールは無視して処理を継続する()
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions
        {
            ReplacementRules =
            [
                new ZenHanReplacementRule("[invalid", "bbb", IsRegex: true),
                new ZenHanReplacementRule("aaa", "ccc"),
            ],
        });

        Assert.Equal("ccc", engine.Convert("aaa"));
        Assert.Equal("ccc", engine.Convert("aaa"));
    }

    [Fact]
    internal void Convert_置換ルールは定義順に逐次適用する()
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions
        {
            ReplacementRules =
            [
                new ZenHanReplacementRule("aaa", "bbb"),
                new ZenHanReplacementRule("bbb", "ccc"),
            ],
        });

        Assert.Equal("ccc", engine.Convert("aaa"));
    }

    [Fact]
    internal void Convert_モード変換の後に置換ルールを適用する()
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions
        {
            NumberMode = ZenHanConversionMode.ToHan,
            ReplacementRules = [new ZenHanReplacementRule("123", "NUM")],
        });

        Assert.Equal("NUM", engine.Convert("１２３"));
    }

    [Fact]
    internal void Convert_複数の変換設定を同時に適用する()
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions
        {
            NumberMode = ZenHanConversionMode.ToHan,
            AlphabetMode = ZenHanConversionMode.ToHan,
        });

        Assert.Equal("123ABC", engine.Convert("１２３ＡＢＣ"));
    }

    [Fact]
    internal void Convert_変換対象外の文字は変更しない()
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions { NumberMode = ZenHanConversionMode.ToHan });

        Assert.Equal("漢字とひらがな123", engine.Convert("漢字とひらがな１２３"));
    }

    [Fact]
    internal void Convert_複合設定で処理順に変換する()
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions
        {
            NumberMode = ZenHanConversionMode.ToHan,
            AlphabetMode = ZenHanConversionMode.ToHan,
            KanaHanMode = ZenHanKanaConversionMode.ToZenKatakana,
            SymbolParenthesisMode = ZenHanConversionMode.ToHan,
            MultiSpaceMode = ZenHanSpecialConversionMode.ToHanSpace,
            ReplacementRules = [new ZenHanReplacementRule("旧", "新")],
        });

        Assert.Equal("2024年ABC(アイウ) 新", engine.Convert("２０２４年ＡＢＣ（ｱｲｳ）  旧"));
    }

    [Fact]
    internal void GetConvertPairs_同一設定では同じインスタンスを返す()
    {
        var engine = new ZenHanConversionEngine(new ZenHanConversionOptions());

        Assert.Same(engine.GetConvertPairs(), engine.GetConvertPairs());
    }

    [Fact]
    internal void GetConvertPairs_設定が異なれば別のインスタンスを返す()
    {
        var first = new ZenHanConversionEngine(new ZenHanConversionOptions());
        var second = new ZenHanConversionEngine(new ZenHanConversionOptions { NumberMode = ZenHanConversionMode.ToHan });

        Assert.NotSame(first.GetConvertPairs(), second.GetConvertPairs());
    }
}
