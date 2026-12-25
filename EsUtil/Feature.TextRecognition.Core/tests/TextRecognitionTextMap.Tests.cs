using System.Collections.Immutable;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Ocr;
using Xunit;

namespace EsUtil.Feature.TextRecognition.Core.Tests;

/// <summary><see cref="TextRecognitionTextMap"/> の検証（文字の選択）。</summary>
public sealed class TextRecognitionTextMapTests
{
    /// <summary>押した位置から最も近い文字の間を求めることを確認する。</summary>
    [Fact]
    internal void HitTest_resolves_character_boundary()
    {
        var map = CreateMap();

        // 1 文字目（0〜20）の左寄りは手前、右寄りは後ろ
        Assert.Equal(new TextRecognitionTextPosition(0, 0), map.HitTest(new EsPointInt(3, 15)));
        Assert.Equal(new TextRecognitionTextPosition(0, 1), map.HitTest(new EsPointInt(18, 15)));

        // 行の右外は行の末尾
        Assert.Equal(new TextRecognitionTextPosition(0, 7), map.HitTest(new EsPointInt(500, 15)));
    }

    /// <summary>行の外（下）を押したときは最も近い行を選ぶことを確認する。
    /// </summary>
    [Fact]
    internal void HitTest_uses_nearest_line()
    {
        var map = CreateMap();

        var position = map.HitTest(new EsPointInt(3, 200));

        Assert.Equal(1, position.Line);
    }

    /// <summary>ダブルクリック相当で語を選ぶことを確認する。</summary>
    [Fact]
    internal void SelectWord_selects_word_run()
    {
        var map = CreateMap();

        var range = map.SelectWord(new TextRecognitionTextPosition(0, 2));

        Assert.Equal(0, range.Start.Line);
        Assert.Equal(0, range.Start.Offset);
        Assert.Equal(3, range.End.Offset);
        Assert.Equal("abc", map.GetText(range));
    }

    /// <summary>複数の行にまたがる範囲の文字列を取り出すことを確認する。</summary>
    [Fact]
    internal void GetText_spans_multiple_lines()
    {
        var map = CreateMap();

        var range = new TextRecognitionTextRange(
            new TextRecognitionTextPosition(0, 4),
            new TextRecognitionTextPosition(1, 2));

        Assert.Equal("def\r\nあい", map.GetText(range));
    }

    /// <summary>選択の矩形が選択した文字の範囲を覆うことを確認する。</summary>
    [Fact]
    internal void Resolve_returns_segment_bounds()
    {
        var map = CreateMap();

        var range = map.SelectAll();
        var segments = map.Resolve(range);

        Assert.Equal(2, segments.Length);
        Assert.Equal("abc def", map.GetText(new TextRecognitionTextRange(
            new TextRecognitionTextPosition(0, 0), new TextRecognitionTextPosition(0, 7))));
        Assert.True(segments[0].Bounds.Width > 0);
        Assert.Equal(0, segments[0].Bounds.Y);
    }

    /// <summary>すべてを選択すると先頭から末尾までになることを確認する。</summary>
    [Fact]
    internal void SelectAll_covers_every_line()
    {
        var map = CreateMap();

        var range = map.SelectAll();

        Assert.Equal(new TextRecognitionTextPosition(0, 0), range.Start);
        Assert.Equal(new TextRecognitionTextPosition(1, 2), range.End);
        Assert.Equal("abc def\r\nあい", map.GetText(range));
    }

    /// <summary>表の組み立てと文字の地図が同じ位置を使うことを確認する（行の文字列が連結の結果と一致する）。</summary>
    [Fact]
    internal void Line_text_matches_composition()
    {
        var map = CreateMap();

        Assert.Equal("abc def", map.GetLineText(0));
        Assert.Equal("あい", map.GetLineText(1));
    }

    /// <summary>矩形選択は矩形と少しでも重なる文字を文字単位で選ぶことを確認する。</summary>
    [Fact]
    internal void ResolveRectangle_selects_overlapping_characters_by_character()
    {
        var map = CreateMap();
        // b（20〜40）の右端 1 ピクセルだけに重なる矩形
        var rectangle = new EsRectInt(39, 5, 1, 10);

        var segment = Assert.Single(map.ResolveRectangle(rectangle));

        Assert.Equal(0, segment.Line);
        Assert.Equal(1, segment.Start);
        Assert.Equal(2, segment.End);
        Assert.Equal("b", map.GetText(rectangle));
    }

    /// <summary>矩形選択は単語の間の空白も矩形と重なる場合は選択とコピーに含めることを確認する。</summary>
    [Fact]
    internal void ResolveRectangle_includes_space_inside_rectangle()
    {
        var map = CreateMap();
        // c（40〜60）・空白（60〜80）・d（80〜100）の先頭に重なる矩形
        var rectangle = new EsRectInt(45, 5, 40, 10);

        Assert.Equal("c d", map.GetText(rectangle));
    }

    /// <summary>矩形選択が複数の行にまたがることを確認する。</summary>
    [Fact]
    internal void ResolveRectangle_spans_multiple_lines()
    {
        var map = CreateMap();
        var rectangle = new EsRectInt(0, 0, 200, 200);

        var segments = map.ResolveRectangle(rectangle);

        Assert.Equal(2, segments.Length);
        Assert.Equal("abc def\r\nあい", map.GetText(rectangle));
    }

    /// <summary>矩形がどの文字とも重ならない場合は何も選択しないことを確認する。</summary>
    [Fact]
    internal void ResolveRectangle_returns_empty_when_no_character_overlaps()
    {
        var map = CreateMap();
        var rectangle = new EsRectInt(0, 60, 200, 20);

        Assert.Empty(map.ResolveRectangle(rectangle));
        Assert.Equal(string.Empty, map.GetText(rectangle));
    }

    /// <summary>テスト用の結果を作る（1 行目は英単語、2 行目は日本語）。</summary>
    /// <returns>文字の地図。</returns>
    private static TextRecognitionTextMap CreateMap()
    {
        var line1 = new TextRecognitionDocumentLine(
            "abc def",
            new EsRectInt(0, 0, 140, 30),
            ImmutableArray.Create(
                new TextRecognitionWord("abc", new EsRectInt(0, 0, 60, 30)),
                new TextRecognitionWord("def", new EsRectInt(80, 0, 60, 30))),
            "abc def");

        var line2 = new TextRecognitionDocumentLine(
            "あい",
            new EsRectInt(0, 100, 60, 30),
            ImmutableArray.Create(
                new TextRecognitionWord("あ", new EsRectInt(0, 100, 30, 30)),
                new TextRecognitionWord("い", new EsRectInt(30, 100, 30, 30))));

        var document = new TextRecognitionDocument(200, 200, "ja-JP", "test", [line1, line2]);
        return new TextRecognitionTextMap(document);
    }
}