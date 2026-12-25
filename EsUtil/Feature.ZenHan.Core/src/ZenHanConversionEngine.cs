using System.Text.RegularExpressions;

using EsUtil.Feature.ZenHan.Core.Internal;

namespace EsUtil.Feature.ZenHan;

/// <summary>モード設定に従って文字列の全角・半角・かな変換を行う変換エンジンです。</summary>
public sealed class ZenHanConversionEngine
{
    private readonly ZenHanConversionOptions _options;
    private readonly ZenHanReplacementRule[] _replacementRules;
    private readonly Regex?[] _replacementRegexes;
    private readonly Lazy<ConvertPairs> _pairs;

    /// <summary><see cref="ZenHanConversionEngine"/> の新しいインスタンスを初期化します。</summary>
    /// <param name="options">変換のモード設定。</param>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> が null の場合、または <see cref="ZenHanConversionOptions.ReplacementRules"/> が null の場合。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><see cref="ZenHanConversionOptions.RegexMatchTimeout"/> が正の値でない場合。</exception>
    public ZenHanConversionEngine(ZenHanConversionOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(options.ReplacementRules);

        ZenHanReplacementRule.ValidateRegexMatchTimeout(options.RegexMatchTimeout);

        _options = options;
        _replacementRules = options.ReplacementRules is ZenHanReplacementRule[] array
            ? (ZenHanReplacementRule[])array.Clone()
            : [.. options.ReplacementRules];
        _replacementRegexes = new Regex?[_replacementRules.Length];

        for (var index = 0; index < _replacementRules.Length; index++)
        {
            var rule = _replacementRules[index];
            if (!rule.IsRegex || string.IsNullOrEmpty(rule.Search))
            {
                continue;
            }

            try
            {
                _replacementRegexes[index] = new Regex(
                    rule.Search,
                    RegexOptions.CultureInvariant,
                    options.RegexMatchTimeout);
            }
            catch (ArgumentException)
            {
                // 不正な正規表現は無視し、ほかの置換ルールと変換処理を継続する。
            }
        }

        _pairs = new Lazy<ConvertPairs>(() => ConversionPairBuilder.Build(_options));
    }

    /// <summary>現在の設定に基づく変換ペアを取得します。</summary>
    internal ConvertPairs GetConvertPairs() => _pairs.Value;

    /// <summary>設定に基づいて文字列を変換します。</summary>
    /// <param name="text">変換対象の文字列。空文字の場合はそのまま返します。</param>
    /// <returns>変換後の文字列。null の場合は空文字を返します。</returns>
    public string Convert(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text ?? string.Empty;
        }

        var result = ZenHanConverter.ToNormalize(text);
        result = GetConvertPairs().Convert(result);
        result = ApplyMultiSpace(result, _options.MultiSpaceMode);
        return ApplyReplacements(result);
    }

    /// <summary>連続するスペースを指定モードで整形します。</summary>
    private static string ApplyMultiSpace(string text, ZenHanSpecialConversionMode mode)
    {
        if (mode is ZenHanSpecialConversionMode.None
            or not (ZenHanSpecialConversionMode.ToHanSpace
                or ZenHanSpecialConversionMode.ToZenSpace
                or ZenHanSpecialConversionMode.Remove))
        {
            return text;
        }

        var outputLength = text.Length;
        var changed = false;
        var position = 0;
        while (position < text.Length)
        {
            if (text[position] is not (' ' or '　'))
            {
                position++;
                continue;
            }

            var end = position + 1;
            while (end < text.Length && text[end] is ' ' or '　')
            {
                end++;
            }

            if (end - position >= 2)
            {
                changed = true;
                var replacementLength = mode switch
                {
                    ZenHanSpecialConversionMode.ToHanSpace or ZenHanSpecialConversionMode.ToZenSpace => 1,
                    ZenHanSpecialConversionMode.Remove => 0,
                    _ => end - position,
                };
                outputLength += replacementLength - (end - position);
            }

            position = end;
        }

        if (!changed)
        {
            return text;
        }

        return string.Create(
            outputLength,
            (Text: text, Mode: mode),
            static (span, state) =>
            {
                var position = 0;
                var textPosition = 0;
                while (textPosition < state.Text.Length)
                {
                    if (state.Text[textPosition] is not (' ' or '　'))
                    {
                        span[position++] = state.Text[textPosition++];
                        continue;
                    }

                    var end = textPosition + 1;
                    while (end < state.Text.Length && state.Text[end] is ' ' or '　')
                    {
                        end++;
                    }

                    if (end - textPosition >= 2)
                    {
                        if (state.Mode == ZenHanSpecialConversionMode.ToHanSpace)
                        {
                            span[position++] = ' ';
                        }
                        else if (state.Mode == ZenHanSpecialConversionMode.ToZenSpace)
                        {
                            span[position++] = '　';
                        }
                    }
                    else
                    {
                        while (textPosition < end)
                        {
                            span[position++] = state.Text[textPosition++];
                        }
                        continue;
                    }

                    textPosition = end;
                }
            });
    }

    /// <summary>ユーザー定義の置換ルールを定義順に適用します。</summary>
    private string ApplyReplacements(string text)
    {
        for (var index = 0; index < _replacementRules.Length; index++)
        {
            var rule = _replacementRules[index];
            if (string.IsNullOrEmpty(rule.Search))
            {
                continue;
            }

            var replacement = rule.Replace ?? string.Empty;
            if (!rule.IsRegex)
            {
                text = text.Replace(rule.Search, replacement, StringComparison.Ordinal);
                continue;
            }

            var regex = _replacementRegexes[index];
            if (regex is not null)
            {
                text = regex.Replace(text, replacement);
            }
        }

        return text;
    }
}
