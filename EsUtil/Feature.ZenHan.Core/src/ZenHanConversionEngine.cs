using System.Text.RegularExpressions;

using EsUtil.Feature.ZenHan.Core.Internal;

namespace EsUtil.Feature.ZenHan;

/// <summary>モード設定に従って文字列の全角・半角・かな変換を行う変換エンジンです。</summary>
/// <remarks>
/// 変換は次の順序で行います。<br/>
/// 1. <see cref="ZenHanConverter.ToNormalize"/> による正規化<br/>
/// 2. モード設定から組み立てた変換ペアによる置換<br/>
/// 3. 連続するスペースの整形<br/>
/// 4. ユーザー定義の置換ルールの順次適用<br/>
/// <br/>
/// 変換ペアはインスタンス内で遅延生成して使い回します。<br/>
/// インスタンスのメソッドは複数スレッドから同時に呼び出せます。
/// </remarks>
public sealed partial class ZenHanConversionEngine
{
    /// <summary>正規表現のキャッシュに保持する最大件数です。</summary>
    private const int MaxCachedRegexes = 256;

    private readonly ZenHanConversionOptions _options;
    private readonly IReadOnlyList<ZenHanReplacementRule> _replacementRules;
    private readonly Lazy<ConvertPairs> _pairs;
    private readonly Dictionary<string, Regex?> _regexCache = new(StringComparer.Ordinal);
    private readonly Lock _regexCacheLock = new();

    /// <summary><see cref="ZenHanConversionEngine"/> の新しいインスタンスを初期化します。</summary>
    /// <param name="options">変換のモード設定。</param>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> が null の場合、またはその <see cref="ZenHanConversionOptions.ReplacementRules"/> が null の場合。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><see cref="ZenHanConversionOptions.RegexMatchTimeout"/> が正の値でない場合。</exception>
    public ZenHanConversionEngine(ZenHanConversionOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(options.ReplacementRules);

        if (options.RegexMatchTimeout <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.RegexMatchTimeout,
                "正規表現のタイムアウトは正の値である必要があります。");
        }

        _options = options;
        _replacementRules = [.. options.ReplacementRules];
        _pairs = new Lazy<ConvertPairs>(() => ConversionPairBuilder.Build(_options));
    }

    /// <summary>現在の設定に基づく変換ペアを取得します。</summary>
    /// <returns>設定から組み立てた変換ペア。 同じインスタンスでは同じインスタンスを返します。</returns>
    public ConvertPairs GetConvertPairs() => _pairs.Value;

    /// <summary>設定に基づいて文字列を変換します。</summary>
    /// <param name="text">変換対象の文字列。 空文字の場合はそのまま返します。</param>
    /// <returns>変換後の文字列。 null の場合は空文字を返します。</returns>
    public string Convert(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text ?? string.Empty;
        }

        var result = ZenHanConverter.ToNormalize(text);
        result = GetConvertPairs().Convert(result);
        result = _options.MultiSpaceMode switch
        {
            ZenHanSpecialConversionMode.ToHanSpace => MultiSpaceRegex().Replace(result, " "),
            ZenHanSpecialConversionMode.ToZenSpace => MultiSpaceRegex().Replace(result, "　"),
            ZenHanSpecialConversionMode.Remove => MultiSpaceRegex().Replace(result, ""),
            _ => result,
        };

        return ApplyReplacements(result);
    }

    /// <summary>ユーザー定義の置換ルールを定義順に適用します。</summary>
    /// <param name="text">置換対象の文字列。</param>
    /// <returns>置換後の文字列。</returns>
    private string ApplyReplacements(string text)
    {
        foreach (var rule in _replacementRules)
        {
            if (string.IsNullOrEmpty(rule.Search))
            {
                continue;
            }

            var replace = rule.Replace ?? string.Empty;
            if (!rule.IsRegex)
            {
                text = text.Replace(rule.Search, replace, StringComparison.Ordinal);
                continue;
            }

            var regex = GetOrAddRegex(rule.Search);
            if (regex is not null)
            {
                text = regex.Replace(text, replace);
            }
        }

        return text;
    }

    /// <summary>パターンに対応する正規表現を取得します（無ければ組み立てます）。</summary>
    /// <param name="pattern">正規表現のパターン。</param>
    /// <returns>組み立てた正規表現。 パターンが不正な場合は null。</returns>
    private Regex? GetOrAddRegex(string pattern)
    {
        lock (_regexCacheLock)
        {
            if (_regexCache.TryGetValue(pattern, out var cached))
            {
                return cached;
            }

            Regex? regex = null;
            try
            {
                regex = new Regex(pattern, RegexOptions.None, _options.RegexMatchTimeout);
            }
            catch (ArgumentException)
            {
                // 利用者が書いた正規表現が不正な場合は、そのルールを適用しないまま処理を続ける。
            }

            if (_regexCache.Count >= MaxCachedRegexes)
            {
                _regexCache.Clear();
            }

            _regexCache[pattern] = regex;
            return regex;
        }
    }

    /// <summary>連続するスペース（半角・全角混在）を検出する正規表現です。</summary>
    [GeneratedRegex("[ 　]{2,}", RegexOptions.None, 1000)]
    private static partial Regex MultiSpaceRegex();
}
