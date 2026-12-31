using System.Collections.Immutable;
using System.Text;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Ocr;

using EsUtil.Feature.TextRecognition.Core.Formatting;

namespace EsUtil.Feature.TextRecognition;

/// <summary>認識した文字の位置を文字単位で持ち、選択（点の判定・語の選択・範囲の文字列）を解決する。</summary>
/// <remarks>
/// <b>文字単位の矩形は単語の矩形を文字数で按分する</b>: エンジンは単語の矩形しか返さないため、
/// 文字ごとの厳密な位置は持てない。 按分でも「行のどこを押したか」「どこからどこまで選んだか」は十分に定まり、
/// 選択の見た目（Snipping Tool の文字選択）には足りる。<br/>
/// <b>行の文字列は連結の規則と同じ手順で作る</b>: <see cref="OcrTextFormatter.JoinCjkAwareWords"/> と
/// 同じ規則（単語の間に入れる空白）で作り、文字の添字と矩形を対応させる。<br/>
/// <b>選択の端は「文字の間」</b>を指す（<see cref="TextRecognitionTextPosition"/>）。
/// </remarks>
public sealed class TextRecognitionTextMap
{
    /// <summary>行ごとの文字と矩形。</summary>
    private readonly ImmutableArray<LineMap> _lines;

    /// <summary>結果から文字の位置の地図を作る。</summary>
    /// <param name="document">対象の結果。</param>
    /// <exception cref="ArgumentNullException"><paramref name="document"/> が null の場合。</exception>
    public TextRecognitionTextMap(TextRecognitionDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        Document = document;

        var lines = ImmutableArray.CreateBuilder<LineMap>(document.Lines.Length);
        foreach (var line in document.Lines)
        {
            lines.Add(CreateLine(line));
        }

        _lines = lines.ToImmutable();
    }

    /// <summary>元の結果を取得する。</summary>
    public TextRecognitionDocument Document { get; }

    /// <summary>行の数を取得する。</summary>
    public int LineCount => _lines.Length;

    /// <summary>行の文字列を取得する。</summary>
    /// <param name="line">行の添字。</param>
    /// <returns>行の文字列。 範囲外の場合は空文字。</returns>
    public string GetLineText(int line)
        => line >= 0 && line < _lines.Length ? _lines[line].Text : string.Empty;

    /// <summary>行の長さ（文字数）を取得する。</summary>
    /// <param name="line">行の添字。</param>
    /// <returns>文字数。 範囲外の場合は 0。</returns>
    public int GetLineLength(int line)
        => line >= 0 && line < _lines.Length ? _lines[line].Text.Length : 0;

    /// <summary>文字の矩形を取得する。</summary>
    /// <param name="line">行の添字。</param>
    /// <param name="offset">行の先頭からの文字の添字。</param>
    /// <returns>文字の矩形（元画像ピクセル）。 範囲外の場合は <see cref="EsRectInt.Empty"/>。</returns>
    public EsRectInt GetCharacterBounds(int line, int offset)
        => line >= 0 && line < _lines.Length && offset >= 0 && offset < _lines[line].Characters.Length
            ? _lines[line].Characters[offset]
            : EsRectInt.Empty;

    /// <summary>行の矩形を取得する。</summary>
    /// <param name="line">行の添字。</param>
    /// <returns>行の矩形（元画像ピクセル）。 範囲外の場合は <see cref="EsRectInt.Empty"/>。</returns>
    public EsRectInt GetLineBounds(int line)
        => line >= 0 && line < _lines.Length ? _lines[line].Bounds : EsRectInt.Empty;

    /// <summary>画像ピクセルの位置から、最も近い文字の間を求める。</summary>
    /// <param name="point">画像ピクセルの位置。</param>
    /// <returns>その位置を指す文字の間（行が見つからない場合は先頭）。</returns>
    public TextRecognitionTextPosition HitTest(EsPointInt point)
    {
        if (_lines.IsDefaultOrEmpty)
        {
            return default;
        }

        var lineIndex = FindLine(point.Y);
        var line = _lines[lineIndex];
        if (line.Characters.IsDefaultOrEmpty || line.Text.Length == 0)
        {
            return new TextRecognitionTextPosition(lineIndex, 0);
        }

        if (point.X <= line.Characters[0].X)
        {
            return new TextRecognitionTextPosition(lineIndex, 0);
        }

        for (var i = 0; i < line.Characters.Length; i++)
        {
            var bounds = line.Characters[i];
            if (point.X < bounds.X)
            {
                return new TextRecognitionTextPosition(lineIndex, i);
            }

            if (point.X <= bounds.Right)
            {
                // 文字の中央より左なら手前、右なら後ろ（文字の間を選ぶ）
                var center = bounds.X + (bounds.Width / 2);
                return new TextRecognitionTextPosition(lineIndex, point.X < center ? i : i + 1);
            }
        }

        return new TextRecognitionTextPosition(lineIndex, line.Text.Length);
    }

    /// <summary>指定した位置の語の範囲を求める（ダブルクリック相当）。</summary>
    /// <param name="position">位置。</param>
    /// <returns>語の範囲。 空の行の場合は空の範囲。</returns>
    public TextRecognitionTextRange SelectWord(TextRecognitionTextPosition position)
    {
        if (_lines.IsDefaultOrEmpty)
        {
            return TextRecognitionTextRange.Empty;
        }

        var lineIndex = Math.Clamp(position.Line, 0, _lines.Length - 1);
        var text = _lines[lineIndex].Text;
        if (text.Length == 0)
        {
            return new TextRecognitionTextRange(
                new TextRecognitionTextPosition(lineIndex, 0),
                new TextRecognitionTextPosition(lineIndex, 0));
        }

        var offset = Math.Clamp(position.Offset, 0, text.Length);
        var index = offset >= text.Length ? text.Length - 1 : offset;
        if (char.IsWhiteSpace(text[index]) && index > 0)
        {
            index--;
        }

        var kind = GetCharacterKind(text[index]);
        var start = index;
        while (start > 0 && GetCharacterKind(text[start - 1]) == kind)
        {
            start--;
        }

        var end = index + 1;
        while (end < text.Length && GetCharacterKind(text[end]) == kind)
        {
            end++;
        }

        return new TextRecognitionTextRange(
            new TextRecognitionTextPosition(lineIndex, start),
            new TextRecognitionTextPosition(lineIndex, end));
    }

    /// <summary>すべてを選択する範囲を取得する。</summary>
    /// <returns>先頭から末尾までの範囲。 行が無い場合は空の範囲。</returns>
    public TextRecognitionTextRange SelectAll()
    {
        if (_lines.IsDefaultOrEmpty)
        {
            return TextRecognitionTextRange.Empty;
        }

        var last = _lines.Length - 1;
        return new TextRecognitionTextRange(
            new TextRecognitionTextPosition(0, 0),
            new TextRecognitionTextPosition(last, _lines[last].Text.Length));
    }

    /// <summary>範囲の文字列を取り出す。</summary>
    /// <param name="range">取り出す範囲。</param>
    /// <returns>範囲の文字列（行は改行で分ける）。</returns>
    public string GetText(TextRecognitionTextRange range)
        => _lines.IsDefaultOrEmpty || range.IsEmpty ? string.Empty : GetTextCore(Resolve(range));

    /// <summary>矩形と重なる文字の文字列を取り出す（矩形選択方式）。</summary>
    /// <param name="rectangle">選択の矩形（元画像ピクセル）。</param>
    /// <returns>矩形と重なる文字の文字列（行は改行で分ける）。</returns>
    public string GetText(EsRectInt rectangle)
        => _lines.IsDefaultOrEmpty || rectangle.IsEmpty ? string.Empty : GetTextCore(ResolveRectangle(rectangle));

    /// <summary>行ごとの選択（文字の添字の範囲）から文字列を取り出す。</summary>
    /// <param name="segments">行ごとの選択（描いた文字の実寸で求めた範囲など）。</param>
    /// <returns>連結した文字列（行は改行で分ける）。</returns>
    public string GetText(ImmutableArray<TextRecognitionTextSegment> segments)
        => _lines.IsDefaultOrEmpty || segments.IsDefaultOrEmpty ? string.Empty : GetTextCore(segments);

    /// <summary>行ごとの選択を文字列へ連結する。</summary>
    /// <param name="segments">行ごとの選択。</param>
    /// <returns>連結した文字列（行は改行で分ける）。</returns>
    private string GetTextCore(ImmutableArray<TextRecognitionTextSegment> segments)
    {
        var builder = new StringBuilder();
        var first = true;
        foreach (var segment in segments)
        {
            if (segment.Line < 0 || segment.Line >= _lines.Length)
            {
                continue;
            }

            var text = _lines[segment.Line].Text;
            var start = Math.Clamp(segment.Start, 0, text.Length);
            var end = Math.Clamp(segment.End, start, text.Length);
            if (end <= start)
            {
                continue;
            }

            if (!first)
            {
                builder.Append("\r\n");
            }

            builder.Append(text, start, end - start);
            first = false;
        }

        return builder.ToString();
    }

    /// <summary>矩形と重なる文字の範囲を行ごとに求める（矩形選択方式）。</summary>
    /// <param name="rectangle">選択の矩形（元画像ピクセル）。</param>
    /// <returns>行ごとの選択（重なる文字が無い行は含まない）。</returns>
    /// <remarks>
    /// <b>文字の矩形と少しでも重なる文字を含める</b>（文字単位。 語単位ではない）。<br/>
    /// <b>単語の間の空白も文字として扱う</b>: 空白の矩形が選択の矩形と重なる場合は、選択とコピーに含める。<br/>
    /// <b>文字は行の中で連続している</b>ため、重なる文字の先頭から末尾までを 1 つの範囲とする。
    /// </remarks>
    public ImmutableArray<TextRecognitionTextSegment> ResolveRectangle(EsRectInt rectangle)
    {
        if (rectangle.IsEmpty || _lines.IsDefaultOrEmpty)
        {
            return [];
        }

        var segments = ImmutableArray.CreateBuilder<TextRecognitionTextSegment>();
        for (var line = 0; line < _lines.Length; line++)
        {
            var map = _lines[line];
            if (map.Characters.IsDefaultOrEmpty || !map.Bounds.Intersects(rectangle))
            {
                continue;
            }

            var start = -1;
            var end = -1;
            var length = Math.Min(map.Text.Length, map.Characters.Length);
            for (var i = 0; i < length; i++)
            {
                if (!map.Characters[i].Intersects(rectangle))
                {
                    continue;
                }

                if (start < 0)
                {
                    start = i;
                }

                end = i + 1;
            }

            if (start < 0 || end <= start)
            {
                continue;
            }

            segments.Add(new TextRecognitionTextSegment(line, start, end, ResolveSegmentBounds(line, start, end)));
        }

        return segments.ToImmutable();
    }

    /// <summary>範囲を 1 行ずつの選択へ分解する。</summary>
    /// <param name="range">分解する範囲。</param>
    /// <returns>行ごとの選択（空の範囲の場合は空）。</returns>
    public ImmutableArray<TextRecognitionTextSegment> Resolve(TextRecognitionTextRange range)
    {
        if (range.IsEmpty || _lines.IsDefaultOrEmpty)
        {
            return [];
        }

        var startLine = Math.Clamp(range.Start.Line, 0, _lines.Length - 1);
        var endLine = Math.Clamp(range.End.Line, 0, _lines.Length - 1);
        var segments = ImmutableArray.CreateBuilder<TextRecognitionTextSegment>(endLine - startLine + 1);

        for (var line = startLine; line <= endLine; line++)
        {
            var length = _lines[line].Text.Length;
            var start = line == startLine ? Math.Clamp(range.Start.Offset, 0, length) : 0;
            var end = line == endLine ? Math.Clamp(range.End.Offset, 0, length) : length;
            if (end <= start)
            {
                continue;
            }

            segments.Add(new TextRecognitionTextSegment(line, start, end, ResolveSegmentBounds(line, start, end)));
        }

        return segments.ToImmutable();
    }

    /// <summary>行の文字の範囲を覆う矩形を求める。</summary>
    /// <param name="line">行の添字。</param>
    /// <param name="start">開始の文字。</param>
    /// <param name="end">終了の文字（含まない）。</param>
    /// <returns>行の高さを持ち、選択した文字を覆う矩形。</returns>
    private EsRectInt ResolveSegmentBounds(int line, int start, int end)
    {
        var map = _lines[line];
        var left = map.Bounds.X;
        var right = map.Bounds.Right;

        if (!map.Characters.IsDefaultOrEmpty)
        {
            var first = Math.Clamp(start, 0, map.Characters.Length - 1);
            var last = Math.Clamp(end - 1, 0, map.Characters.Length - 1);
            left = map.Characters[first].X;
            right = Math.Max(left, map.Characters[last].Right);
        }

        var top = map.Bounds.Y;
        var bottom = map.Bounds.Bottom;
        return bottom > top && right > left
            ? EsRectInt.FromLTRB(left, top, right, bottom)
            : EsRectInt.Empty;
    }

    /// <summary>Y 座標に最も近い行の添字を求める。</summary>
    /// <param name="y">画像ピクセルの Y 座標。</param>
    /// <returns>行の添字。</returns>
    private int FindLine(int y)
    {
        var best = 0;
        var bestDistance = double.MaxValue;
        for (var i = 0; i < _lines.Length; i++)
        {
            var bounds = _lines[i].Bounds;
            if (bounds.Height <= 0)
            {
                continue;
            }

            if (y >= bounds.Y && y <= bounds.Bottom)
            {
                return i;
            }

            var distance = y < bounds.Y ? bounds.Y - y : y - bounds.Bottom;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = i;
            }
        }

        return best;
    }

    /// <summary>文字の種類（語の区切りに使う）を求める。</summary>
    /// <param name="c">判定する文字。</param>
    /// <returns>語の種類。</returns>
    private static CharacterKind GetCharacterKind(char c)
    {
        if (char.IsWhiteSpace(c))
        {
            return CharacterKind.Space;
        }

        if (IsCjk(c))
        {
            return CharacterKind.Cjk;
        }

        if (char.IsLetterOrDigit(c) || c == '_')
        {
            return CharacterKind.Word;
        }

        return CharacterKind.Punctuation;
    }

    /// <summary>日本語・中国語の文字かを返す。</summary>
    /// <param name="c">判定する文字。</param>
    /// <returns>日本語・中国語の文字の場合は <see langword="true"/>。</returns>
    private static bool IsCjk(char c)
        => c is >= '\u2E80' and <= '\u9FFF'
            or >= '\uF900' and <= '\uFAFF'
            or >= '\uFF00' and <= '\uFFEF';

    /// <summary>1 行分の文字と矩形を作る。</summary>
    /// <param name="line">対象の行。</param>
    /// <returns>行の地図。</returns>
    private static LineMap CreateLine(TextRecognitionDocumentLine line)
    {
        var text = new StringBuilder();
        var characters = ImmutableArray.CreateBuilder<EsRectInt>();
        TextRecognitionWord? previous = null;

        foreach (var word in line.Words)
        {
            if (string.IsNullOrEmpty(word.Text))
            {
                continue;
            }

            if (previous is { } last && OcrTextFormatter.NeedsSpaceBetween(last, word))
            {
                // 単語の間の空白は文字として持つ（選択したときに空白もコピーされる）。
                // 矩形選択で空白が矩形と重なるかを判定できるよう、単語の間の位置に矩形を与える
                text.Append(' ');
                var left = last.Bounds.Right;
                var right = Math.Max(left, word.Bounds.X);
                var top = Math.Min(last.Bounds.Y, word.Bounds.Y);
                var bottom = Math.Max(last.Bounds.Bottom, word.Bounds.Bottom);
                characters.Add(right > left && bottom > top
                    ? EsRectInt.FromLTRB(left, top, right, bottom)
                    : EsRectInt.Empty);
            }

            var bounds = word.Bounds;
            var count = word.Text.Length;
            for (var i = 0; i < count; i++)
            {
                var left = bounds.X + (int)Math.Round(bounds.Width * (double)i / count);
                var right = bounds.X + (int)Math.Round(bounds.Width * (double)(i + 1) / count);
                characters.Add(EsRectInt.FromLTRB(left, bounds.Y, Math.Max(left, right), bounds.Bottom));
            }

            text.Append(word.Text);
            previous = word;
        }

        // 文字列が空でも行の矩形は残す（クリックしても何も選ばれないだけにする）
        var content = line.Text ?? string.Empty;
        var joined = text.ToString();
        if (content.Length > 0 && !string.Equals(content, joined, StringComparison.Ordinal))
        {
            // 連結の結果が保存した行の文字列と一致しない場合は、行の矩形へ比例配分する
            // （文字の添字と選択・コピーの対象を、重ねて描く文字列と必ず一致させる）
            characters.Clear();
            for (var i = 0; i < content.Length; i++)
            {
                var left = line.Bounds.X + (int)Math.Round(line.Bounds.Width * (double)i / content.Length);
                var right = line.Bounds.X + (int)Math.Round(line.Bounds.Width * (double)(i + 1) / content.Length);
                characters.Add(EsRectInt.FromLTRB(left, line.Bounds.Y, Math.Max(left, right), line.Bounds.Bottom));
            }
        }

        while (characters.Count < content.Length)
        {
            characters.Add(line.Bounds);
        }

        return new LineMap(line.Bounds, content, characters.ToImmutable());
    }

    /// <summary>1 行分の文字と矩形（行の地図）。</summary>
    /// <param name="Bounds">行の矩形。</param>
    /// <param name="Text">行の文字列。</param>
    /// <param name="Characters">文字ごとの矩形（文字列と同じ長さ）。</param>
    private sealed record LineMap(EsRectInt Bounds, string Text, ImmutableArray<EsRectInt> Characters);

    /// <summary>語の区切りに使う文字の種類。</summary>
    private enum CharacterKind
    {
        /// <summary>空白。</summary>
        Space,

        /// <summary>英数字（語）。</summary>
        Word,

        /// <summary>日本語・中国語（1 文字ずつではなく連続を語とする）。</summary>
        Cjk,

        /// <summary>句読点（1 文字で区切る）。</summary>
        Punctuation,
    }
}