namespace EsUtil.Feature.ZenHan;

/// <summary>変換後に適用するユーザー定義の置換ルールを表します。</summary>
/// <param name="Search">置換元の文字列です。 空文字または null のルールは変換時に無視されます。</param>
/// <param name="Replace">置換先の文字列です。</param>
/// <param name="IsRegex">正規表現として扱う場合は true です。</param>
public sealed record ZenHanReplacementRule(string Search, string Replace, bool IsRegex = false);
