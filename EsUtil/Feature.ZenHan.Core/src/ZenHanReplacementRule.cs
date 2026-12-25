using System.Text.RegularExpressions;

namespace EsUtil.Feature.ZenHan;

/// <summary>変換後に適用するユーザー定義の置換ルールを表します。</summary>
/// <param name="Search">置換元の文字列です。 空文字または null のルールは変換時に無視されます。</param>
/// <param name="Replace">置換先の文字列です。</param>
/// <param name="IsRegex">正規表現として扱う場合は true です。</param>
public readonly record struct ZenHanReplacementRule(string Search, string Replace, bool IsRegex = false)
{
    /// <summary>ユーザー定義の正規表現に許す既定の一致判定時間です。</summary>
    public static TimeSpan DefaultRegexMatchTimeout { get; } = TimeSpan.FromSeconds(1);

    /// <summary>置換ルールの空要素と正規表現を検証します。</summary>
    /// <param name="search">置換元の文字列。</param>
    /// <param name="replace">置換先の文字列。</param>
    /// <param name="isRegex">正規表現として扱う場合は true。</param>
    /// <param name="errorMessage">検証エラーの説明。成功時は null。</param>
    /// <returns>検証に成功した場合は true。</returns>
    public static bool TryValidate(
        string? search,
        string? replace,
        bool isRegex,
        out string? errorMessage)
        => TryValidate(search, replace, isRegex, DefaultRegexMatchTimeout, out errorMessage);

    /// <summary>置換ルールの空要素と正規表現を指定タイムアウトで検証します。</summary>
    /// <param name="search">置換元の文字列。</param>
    /// <param name="replace">置換先の文字列。</param>
    /// <param name="isRegex">正規表現として扱う場合は true。</param>
    /// <param name="matchTimeout">正規表現の一致判定に許す時間。</param>
    /// <param name="errorMessage">検証エラーの説明。成功時は null。</param>
    /// <returns>検証に成功した場合は true。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="matchTimeout"/> が正の値でない場合。</exception>
    public static bool TryValidate(
        string? search,
        string? replace,
        bool isRegex,
        TimeSpan matchTimeout,
        out string? errorMessage)
    {
        ValidateRegexMatchTimeout(matchTimeout);

        if (string.IsNullOrEmpty(search))
        {
            errorMessage = "検索文字列が空です";
            return false;
        }

        if (string.IsNullOrEmpty(replace))
        {
            errorMessage = "置換文字列が空です";
            return false;
        }

        if (isRegex && !TryValidate(search, true, matchTimeout, out _))
        {
            errorMessage = "正規表現の形式が正しくありません";
            return false;
        }

        errorMessage = null;
        return true;
    }

    /// <summary>置換元の文字列が正規表現として有効かを既定タイムアウトで検証します。</summary>
    /// <param name="search">置換元の文字列。</param>
    /// <param name="isRegex">正規表現として扱う場合は true。</param>
    /// <param name="error">検証で捕捉した例外。成功時は null。</param>
    /// <returns>検証に成功した場合は true。</returns>
    public static bool TryValidate(string? search, bool isRegex, out Exception? error)
        => TryValidate(search, isRegex, DefaultRegexMatchTimeout, out error);

    /// <summary>置換元の文字列が正規表現として有効かを指定タイムアウトで検証します。</summary>
    /// <param name="search">置換元の文字列。</param>
    /// <param name="isRegex">正規表現として扱う場合は true。</param>
    /// <param name="matchTimeout">正規表現の一致判定に許す時間。</param>
    /// <param name="error">検証で捕捉した例外。成功時は null。</param>
    /// <returns>検証に成功した場合は true。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="matchTimeout"/> が正の値でない場合。</exception>
    public static bool TryValidate(
        string? search,
        bool isRegex,
        TimeSpan matchTimeout,
        out Exception? error)
    {
        ValidateRegexMatchTimeout(matchTimeout);
        error = null;

        if (string.IsNullOrEmpty(search))
        {
            return false;
        }

        if (!isRegex)
        {
            return true;
        }

        try
        {
            _ = new Regex(search, RegexOptions.None, matchTimeout);
            return true;
        }
        catch (ArgumentException ex)
        {
            // パターンの検証失敗は例外ではなく false と例外情報へ翻訳し、利用側が文言や処理を選べる形にする。
            error = ex;
            return false;
        }
    }

    /// <summary>このルールの空要素と正規表現を既定タイムアウトで検証します。</summary>
    /// <param name="errorMessage">検証エラーの説明。成功時は null。</param>
    /// <returns>検証に成功した場合は true。</returns>
    public bool TryValidate(out string? errorMessage)
        => TryValidate(Search, Replace, IsRegex, out errorMessage);

    /// <summary>このルールの空要素と正規表現を指定タイムアウトで検証します。</summary>
    /// <param name="matchTimeout">正規表現の一致判定に許す時間。</param>
    /// <param name="errorMessage">検証エラーの説明。成功時は null。</param>
    /// <returns>検証に成功した場合は true。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="matchTimeout"/> が正の値でない場合。</exception>
    public bool TryValidate(TimeSpan matchTimeout, out string? errorMessage)
        => TryValidate(Search, Replace, IsRegex, matchTimeout, out errorMessage);

    /// <summary>正規表現のタイムアウトが正の値であることを検証します。</summary>
    /// <param name="matchTimeout">正規表現のタイムアウト。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="matchTimeout"/> が正の値でない場合。</exception>
    public static void ValidateRegexMatchTimeout(TimeSpan matchTimeout)
    {
        if (matchTimeout <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(matchTimeout),
                matchTimeout,
                "正規表現のタイムアウトは正の値である必要があります。");
        }
    }
}
