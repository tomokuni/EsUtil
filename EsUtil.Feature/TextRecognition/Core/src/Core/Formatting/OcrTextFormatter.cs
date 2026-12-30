using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Ocr;

namespace EsUtil.Feature.TextRecognition.Core.Formatting;

/// <summary>認識した単語から取り出す文字列を組み立てる（言語ごとの規則を単一所有する）。</summary>
/// <remarks>
/// <b>日本語・中国語以外はエンジンの行の文字列をそのまま使う</b>: エンジンは英語・コードの単語を正しい空白で
/// 区切って返すため、自前で連結するとかえって崩れる（PowerToys と同じ判断）。<br/>
/// <b>日本語・中国語は単語を Unicode の文字種で連結する</b>: エンジンは日本語の単語を空白で連結して返すため、
/// そのまま使うと「文 字 認 識」になる。 開き括弧の後・閉じ括弧の前・詰めの句読点・結合文字では空白を入れない。<br/>
/// <b>表は単語の位置から行・列を推定する</b>: Excel へ貼れるタブ区切り（TSV）にする。
/// </remarks>
internal static class OcrTextFormatter
{
    /// <summary>表の行・列の境界に使う許容差（ピクセル）。</summary>
    /// <remarks>小さな重なりで隣のセルが同じ行・列へ吸収されないよう、両端から半分ずつ詰める。</remarks>
    private const double BoundsTolerance = 6;

    /// <summary>許容差を適用する最小の辺の長さ（ピクセル）。</summary>
    private const double MinimumSizeForTolerance = 10;

    /// <summary>指定した言語が単語の空白区切りを使うかを返す。</summary>
    /// <param name="languageTag">言語のタグ（例: <c>ja-JP</c>）。</param>
    /// <returns>空白区切りを使う場合は <see langword="true"/>（日本語・中国語以外）。</returns>
    internal static bool UsesSpaces(string languageTag)
        => !languageTag.StartsWith("zh", StringComparison.OrdinalIgnoreCase)
            && !languageTag.StartsWith("ja", StringComparison.OrdinalIgnoreCase);

    /// <summary>行をそのまま取り出す（領域モード）。</summary>
    /// <param name="lines">認識した行。</param>
    /// <param name="languageTag">実際に使われた言語のタグ。</param>
    /// <returns>行を改行で連結した文字列。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="lines"/> が null の場合。</exception>
    internal static string FormatDocument(IReadOnlyList<TextRecognitionDocumentLine> lines, string languageTag)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var usesSpaces = UsesSpaces(languageTag);
        var isRightToLeft = IsRightToLeft(languageTag);
        var builder = new StringBuilder();
        for (var i = 0; i < lines.Count; i++)
        {
            if (i > 0)
            {
                builder.Append("\r\n");
            }

            var text = ResolveLineText(lines[i], usesSpaces);
            if (isRightToLeft)
            {
                text = ReverseWords(text);
            }

            builder.Append(text);
        }

        return builder.ToString().Trim();
    }

    /// <summary>改行を空白へ畳んで 1 行にする（1 行モード）。</summary>
    /// <param name="lines">認識した行。</param>
    /// <param name="languageTag">実際に使われた言語のタグ。</param>
    /// <returns>1 行にした文字列。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="lines"/> が null の場合。</exception>
    internal static string FormatSingleLine(IReadOnlyList<TextRecognitionDocumentLine> lines, string languageTag)
    {
        ArgumentNullException.ThrowIfNull(lines);

        if (UsesSpaces(languageTag))
        {
            return CollapseToSingleLine(FormatDocument(lines, languageTag));
        }

        var words = ImmutableArray.CreateBuilder<TextRecognitionWord>();
        foreach (var line in lines)
        {
            if (!line.Words.IsDefaultOrEmpty)
            {
                words.AddRange(line.Words);
            }
        }

        return JoinCjkAwareWords(words.ToImmutable()).Trim();
    }

    /// <summary>複数行の文字列を 1 行へ畳む。</summary>
    /// <param name="text">畳む文字列。</param>
    /// <returns>改行を空白にし、連続する空白を 1 つにした文字列。</returns>
    internal static string CollapseToSingleLine(string text)
    {
        var source = text.AsSpan().Trim();
        if (source.IsEmpty)
        {
            return string.Empty;
        }

        var outputLength = 0;
        var pendingSpace = false;
        foreach (var c in source)
        {
            if (c is '\r' or '\n' or ' ')
            {
                if (outputLength > 0 && !pendingSpace)
                {
                    outputLength++;
                    pendingSpace = true;
                }
            }
            else
            {
                outputLength++;
                pendingSpace = false;
            }
        }

        var start = text.AsSpan().IndexOf(source);
        return string.Create(
            outputLength,
            (Text: text, Start: start, Length: source.Length),
            static (span, state) =>
            {
                var position = 0;
                var pendingSpace = false;
                var source = state.Text.AsSpan(state.Start, state.Length);
                foreach (var c in source)
                {
                    if (c is '\r' or '\n' or ' ')
                    {
                        if (position > 0 && !pendingSpace)
                        {
                            span[position++] = ' ';
                            pendingSpace = true;
                        }
                    }
                    else
                    {
                        span[position++] = c;
                        pendingSpace = false;
                    }
                }
            });
    }

    /// <summary>表としてタブ区切りにする（表モード）。</summary>
    /// <param name="lines">認識した行（セル）。</param>
    /// <param name="languageTag">実際に使われた言語のタグ。</param>
    /// <returns>タブ区切りの文字列（行は改行で分ける）。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="lines"/> が null の場合。</exception>
    internal static string FormatTable(IReadOnlyList<TextRecognitionDocumentLine> lines, string languageTag)
    {
        ArgumentNullException.ThrowIfNull(lines);

        if (lines.Count == 0)
        {
            return string.Empty;
        }

        var bounds = lines[0].Bounds;
        foreach (var line in lines)
        {
            bounds = bounds.Union(line.Bounds);
        }

        var rows = BuildSegments(lines, bounds, horizontal: true);
        var columns = BuildSegments(lines, bounds, horizontal: false);
        var values = new string[rows.Count, columns.Count];
        var usesSpaces = UsesSpaces(languageTag);
        var separator = usesSpaces ? " " : string.Empty;

        foreach (var cell in lines)
        {
            var row = BestIntersection(rows, cell.Bounds);
            var column = BestIntersection(columns, cell.Bounds);
            var text = ResolveLineText(cell, usesSpaces);

            values[row, column] = string.IsNullOrEmpty(values[row, column])
                ? text
                : string.Concat(values[row, column], separator, text);
        }

        var output = new StringBuilder();
        for (var row = 0; row < rows.Count; row++)
        {
            if (row > 0)
            {
                output.Append("\r\n");
            }

            var lastFilled = -1;
            for (var column = 0; column < columns.Count; column++)
            {
                if (!string.IsNullOrEmpty(values[row, column]))
                {
                    lastFilled = column;
                }
            }

            for (var column = 0; column <= lastFilled; column++)
            {
                if (column > 0)
                {
                    output.Append('\t');
                }

                output.Append(values[row, column] ?? string.Empty);
            }
        }

        return output.ToString();
    }

    /// <summary>日本語・中国語の単語を、文字種に応じて空白を入れずに連結する。</summary>
    /// <param name="words">行を構成する単語（認識した順）。</param>
    /// <returns>連結した文字列。</returns>
    internal static string JoinCjkAwareWords(ImmutableArray<TextRecognitionWord> words)
    {
        var builder = new StringBuilder();
        WordBoundary? previous = null;
        foreach (var word in words)
        {
            if (string.IsNullOrEmpty(word.Text) || !TryGetWordBoundary(word.Text, out var current))
            {
                continue;
            }

            if (previous is { } last && ShouldInsertSpace(last, current))
            {
                builder.Append(' ');
            }

            builder.Append(word.Text);
            previous = current;
        }

        return builder.ToString();
    }

    /// <summary>2 つの単語の間に空白を入れるかを返す（行の連結と文字の地図で同じ規則を使う）。</summary>
    /// <param name="previous">前の単語。</param>
    /// <param name="current">次の単語。</param>
    /// <returns>空白を入れる場合は <see langword="true"/>。</returns>
    internal static bool NeedsSpaceBetween(TextRecognitionWord previous, TextRecognitionWord current)
    {
        if (string.IsNullOrEmpty(previous.Text) || string.IsNullOrEmpty(current.Text))
        {
            return false;
        }

        return TryGetWordBoundary(previous.Text, out var left)
            && TryGetWordBoundary(current.Text, out var right)
            && ShouldInsertSpace(left, right);
    }
    /// <summary>行の文字列を言語に応じて選ぶ。</summary>
    /// <param name="line">対象の行。</param>
    /// <param name="usesSpaces">空白区切りの言語かどうか。</param>
    /// <returns>取り出す文字列。</returns>
    private static string ResolveLineText(TextRecognitionDocumentLine line, bool usesSpaces)
        => usesSpaces && !string.IsNullOrEmpty(line.EngineText)
            ? line.EngineText
            : line.Text;

    /// <summary>右から左へ書く言語かを返す。</summary>
    /// <param name="languageTag">言語のタグ。</param>
    /// <returns>右から左へ書く言語の場合は <see langword="true"/>。</returns>
    private static bool IsRightToLeft(string languageTag)
    {
        try
        {
            return CultureInfo.GetCultureInfo(languageTag).TextInfo.IsRightToLeft;
        }
        catch (CultureNotFoundException)
        {
            // 解決できない言語タグ（エンジンの返す値の異常）は左から右として扱う
            return false;
        }
    }

    /// <summary>空白区切りの文字列の語順を逆にする（右から左へ書く言語）。</summary>
    /// <param name="text">対象の文字列。</param>
    /// <returns>語順を逆にした文字列。</returns>
    private static string ReverseWords(string text)
        => string.Join(' ', text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Reverse());

    /// <summary>2 つの単語の間に空白を入れるかを返す。</summary>
    /// <param name="left">前の単語の境界。</param>
    /// <param name="right">次の単語の境界。</param>
    /// <returns>空白を入れる場合は <see langword="true"/>。</returns>
    private static bool ShouldInsertSpace(WordBoundary left, WordBoundary right)
    {
        var leftCategory = Rune.GetUnicodeCategory(left.LastRune);
        var rightCategory = Rune.GetUnicodeCategory(right.FirstRune);

        // 先頭の '.' や '%' は語の一部（.gitignore / %PATH%）であるため、句読点だけの語を接尾辞として扱う
        if (IsOpeningPunctuation(leftCategory)
            || IsClosingPunctuation(rightCategory)
            || (right.IsPunctuationOnly && IsSuffixPunctuation(right.FirstRune))
            || IsCjkTightPunctuation(left.LastRune)
            || IsCjkTightPunctuation(right.FirstRune)
            || IsCombiningMark(rightCategory))
        {
            return false;
        }

        return left.UsesSpaces || right.UsesSpaces;
    }

    /// <summary>開き括弧・開き引用符かを返す。</summary>
    /// <param name="category">文字の種類。</param>
    /// <returns>開き括弧・開き引用符の場合は <see langword="true"/>。</returns>
    private static bool IsOpeningPunctuation(UnicodeCategory category)
        => category is UnicodeCategory.OpenPunctuation or UnicodeCategory.InitialQuotePunctuation;

    /// <summary>閉じ括弧・閉じ引用符かを返す。</summary>
    /// <param name="category">文字の種類。</param>
    /// <returns>閉じ括弧・閉じ引用符の場合は <see langword="true"/>。</returns>
    private static bool IsClosingPunctuation(UnicodeCategory category)
        => category is UnicodeCategory.ClosePunctuation or UnicodeCategory.FinalQuotePunctuation;

    /// <summary>語の末尾へ付く句読点かを返す。</summary>
    /// <param name="rune">判定する文字。</param>
    /// <returns>語の末尾へ付く句読点の場合は <see langword="true"/>。</returns>
    private static bool IsSuffixPunctuation(Rune rune)
        => rune.Value is ',' or '.' or ':' or ';' or '!' or '?' or '%'
            or 0x2025
            or 0x2026;

    /// <summary>詰めて書く日本語の句読点かを返す。</summary>
    /// <param name="rune">判定する文字。</param>
    /// <returns>詰めて書く句読点の場合は <see langword="true"/>。</returns>
    private static bool IsCjkTightPunctuation(Rune rune)
        => rune.Value is 0x3001 or 0x3002 or 0x30FB or 0xFF01 or 0xFF05 or 0xFF0C or 0xFF0E
            or 0xFF1A or 0xFF1B or 0xFF1F or 0xFF61 or 0xFF64 or 0xFF65;

    /// <summary>空白で区切る文字の種類かを返す。</summary>
    /// <param name="category">文字の種類。</param>
    /// <returns>空白で区切る文字の場合は <see langword="true"/>。</returns>
    private static bool IsSpaceJoiningCategory(UnicodeCategory category)
        => category is UnicodeCategory.UppercaseLetter
            or UnicodeCategory.LowercaseLetter
            or UnicodeCategory.TitlecaseLetter
            or UnicodeCategory.DecimalDigitNumber;

    /// <summary>結合文字かを返す。</summary>
    /// <param name="category">文字の種類。</param>
    /// <returns>結合文字の場合は <see langword="true"/>。</returns>
    private static bool IsCombiningMark(UnicodeCategory category)
        => category is UnicodeCategory.NonSpacingMark
            or UnicodeCategory.SpacingCombiningMark
            or UnicodeCategory.EnclosingMark;

    /// <summary>単語の先頭・末尾の文字と、空白区切りの語かを求める。</summary>
    /// <param name="text">対象の単語。</param>
    /// <param name="boundary">求めた境界。</param>
    /// <returns>文字を持つ場合は <see langword="true"/>。</returns>
    private static bool TryGetWordBoundary(string text, out WordBoundary boundary)
    {
        Rune first = default;
        Rune last = default;
        var found = false;
        var usesSpaces = false;
        var isPunctuationOnly = true;

        foreach (var rune in text.EnumerateRunes())
        {
            if (!found)
            {
                first = rune;
                found = true;
            }

            last = rune;
            usesSpaces |= IsSpaceJoiningCategory(Rune.GetUnicodeCategory(rune));
            isPunctuationOnly &= Rune.IsPunctuation(rune);
        }

        boundary = new WordBoundary(first, last, usesSpaces, isPunctuationOnly);
        return found;
    }

    /// <summary>表の行または列の境界を作る。</summary>
    /// <param name="lines">セル。</param>
    /// <param name="bounds">全体の矩形。</param>
    /// <param name="horizontal">行を作る場合は true（縦方向の区間）。</param>
    /// <returns>境界の矩形。</returns>
    private static List<EsRectInt> BuildSegments(
        IReadOnlyList<TextRecognitionDocumentLine> lines, EsRectInt bounds, bool horizontal)
    {
        var occupied = new List<(int Start, int End)>(lines.Count);
        foreach (var line in lines)
        {
            var start = horizontal ? line.Bounds.Y : line.Bounds.X;
            var end = horizontal ? line.Bounds.Bottom : line.Bounds.Right;
            if (end <= start)
            {
                continue;
            }

            var inset = (end - start) > MinimumSizeForTolerance ? BoundsTolerance / 2 : 0;
            occupied.Add(((int)Math.Round(start + inset), (int)Math.Round(end - inset)));
        }

        occupied.Sort((a, b) => a.Start != b.Start ? a.Start.CompareTo(b.Start) : a.End.CompareTo(b.End));

        var segments = new List<EsRectInt>();
        if (occupied.Count == 0)
        {
            segments.Add(bounds);
            return segments;
        }

        var segmentStart = occupied[0].Start;
        var segmentEnd = occupied[0].End;
        for (var i = 1; i < occupied.Count; i++)
        {
            var current = occupied[i];
            if (current.Start >= segmentEnd)
            {
                segments.Add(CreateSegment(bounds, horizontal, segmentStart, segmentEnd));
                segmentStart = current.Start;
                segmentEnd = current.End;
            }
            else
            {
                segmentEnd = Math.Max(segmentEnd, current.End);
            }
        }

        segments.Add(CreateSegment(bounds, horizontal, segmentStart, segmentEnd));
        return segments;
    }

    /// <summary>行または列の矩形を作る。</summary>
    /// <param name="bounds">全体の矩形。</param>
    /// <param name="horizontal">行を作る場合は true。</param>
    /// <param name="start">開始（行は Y、列は X）。</param>
    /// <param name="end">終了。</param>
    /// <returns>境界の矩形。</returns>
    private static EsRectInt CreateSegment(EsRectInt bounds, bool horizontal, int start, int end)
        => horizontal
            ? EsRectInt.FromLTRB(bounds.X, start, bounds.Right, end)
            : EsRectInt.FromLTRB(start, bounds.Y, end, bounds.Bottom);

    /// <summary>セルが最も重なる境界の位置を返す。</summary>
    /// <param name="segments">境界。</param>
    /// <param name="cell">セルの矩形。</param>
    /// <returns>最も重なる境界の添字。</returns>
    private static int BestIntersection(IReadOnlyList<EsRectInt> segments, EsRectInt cell)
    {
        var bestIndex = 0;
        var bestArea = double.MinValue;
        for (var i = 0; i < segments.Count; i++)
        {
            var area = IntersectionArea(segments[i], cell);
            if (area > bestArea)
            {
                bestArea = area;
                bestIndex = i;
            }
        }

        return bestIndex;
    }

    /// <summary>2 つの矩形の重なりの面積を求める。</summary>
    /// <param name="left">矩形。</param>
    /// <param name="right">矩形。</param>
    /// <returns>重なりの面積（重ならない場合は 0）。</returns>
    private static double IntersectionArea(EsRectInt left, EsRectInt right)
    {
        var area = left.Intersect(right);
        return (double)area.Width * area.Height;
    }

    /// <summary>単語の境界（先頭・末尾の文字と、空白区切りの語かどうか）。</summary>
    /// <param name="FirstRune">先頭の文字。</param>
    /// <param name="LastRune">末尾の文字。</param>
    /// <param name="UsesSpaces">英数字を含む語かどうか。</param>
    /// <param name="IsPunctuationOnly">句読点だけの語かどうか。</param>
    private readonly record struct WordBoundary(
        Rune FirstRune, Rune LastRune, bool UsesSpaces, bool IsPunctuationOnly);
}