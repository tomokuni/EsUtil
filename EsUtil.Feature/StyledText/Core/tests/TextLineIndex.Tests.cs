using Xunit;

using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.StyledText.Core.Tests;

/// <summary><see cref="TextLineIndex"/> の仕様テスト（キャレット・選択範囲・位置の対応）。</summary>
/// <remarks>
/// 実寸の測定は固定の計測関数（<see cref="FixedTextMetrics"/>。 1 文字 = 文字サイズ × 0.5）で行い、
/// 位置の計算だけを検証する（フォント固有の寸法に依存させない）。
/// </remarks>
public class TextLineIndexTests
{
    /// <summary>明示改行を含む本文で、各行の開始位置が改行を 1 文字として進むことを検証する。</summary>
    [Fact]
    internal void 行の開始位置は改行を1文字として進む()
    {
        var index = CreateIndex("1行目\n2行目");

        Assert.Equal(0, index.GetLineStart(0));
        Assert.Equal(4, index.GetLineStart(1));
        Assert.Equal(7, index.TextLength);
    }

    /// <summary>文字位置から行を特定できることを検証する（行末はその行に属する）。</summary>
    [Fact]
    internal void 文字位置から行を特定できる()
    {
        var index = CreateIndex("1行目\n2行目");

        Assert.Equal(0, index.GetLineIndex(0));
        Assert.Equal(0, index.GetLineIndex(3));
        Assert.Equal(1, index.GetLineIndex(4));
        Assert.Equal(1, index.GetLineIndex(7));
    }

    /// <summary>キャレットの位置が行の先頭からの送り幅になることを検証する。</summary>
    [Fact]
    internal void キャレットの位置は行の先頭からの送り幅になる()
    {
        var index = CreateIndex("1行目\n2行目");
        var line = index.Lines[1];

        var caret = index.ResolveCaret(6, FixedTextMetrics.Measure);

        Assert.NotNull(caret);
        Assert.Equal(line.Bounds.X + (2 * 20 * FixedTextMetrics.CharacterWidthRatio), caret.Value.X, 3);
        Assert.Equal(line.Bounds.Y, caret.Value.Y, 3);
        Assert.Equal(line.Bounds.Height, caret.Value.Height, 3);
    }

    /// <summary>位置から最も近い文字位置を求めることを検証する。</summary>
    [Fact]
    internal void 位置から最も近い文字位置を求める()
    {
        var index = CreateIndex("1行目\n2行目");
        var line = index.Lines[1];

        var found = index.IndexAt(new EsPoint(line.Bounds.X + (2 * 10), line.Bounds.Y + 1), FixedTextMetrics.Measure);

        Assert.Equal(6, found);
    }

    /// <summary>選択範囲が行ごとの矩形へ分解されることを検証する。</summary>
    [Fact]
    internal void 選択範囲は行ごとの矩形へ分解される()
    {
        var index = CreateIndex("1行目\n2行目");

        var rects = index.ResolveSelectionRects(1, 6, FixedTextMetrics.Measure);

        Assert.Equal(2, rects.Count);
        Assert.Equal(index.Lines[0].Bounds.Y, rects[0].Y, 3);
        Assert.Equal(index.Lines[1].Bounds.Y, rects[1].Y, 3);
    }

    /// <summary>同じ選択範囲を繰り返し解決しても矩形の一覧を作り直さないことを検証する。</summary>
    [Fact]
    internal void 同じ選択範囲を繰り返し解決しても一覧を再利用する()
    {
        var index = CreateIndex("1行目\n2行目");

        var first = index.ResolveSelectionRects(1, 6, FixedTextMetrics.Measure);
        var repeated = index.ResolveSelectionRects(1, 6, FixedTextMetrics.Measure);

        Assert.Same(first, repeated);
    }

    /// <summary>クロージャの測定関数が静的測定関数の選択矩形キャッシュを上書きしないことを検証する。</summary>
    [Fact]
    internal void クロージャ呼び出しの後も静的測定関数の一覧を再利用する()
    {
        var index = CreateIndex("1行目\n2行目");

        var staticFirst = index.ResolveSelectionRects(1, 6, FixedTextMetrics.Measure);
        _ = index.ResolveSelectionRects(
            1,
            6,
            (text, style) => FixedTextMetrics.Measure(text, style));
        var staticRepeated = index.ResolveSelectionRects(1, 6, FixedTextMetrics.Measure);

        Assert.Same(staticFirst, staticRepeated);
    }

    /// <summary>行が無い場合は対応を解決しないことを検証する。</summary>
    [Fact]
    internal void 行が無ければ解決しない()
    {
        Assert.Null(TextLineIndex.Create([], string.Empty));
    }

    /// <summary>本文の行を持つ対応を作る。</summary>
    /// <param name="text">本文。</param>
    /// <returns>解決した対応。</returns>
    private static TextLineIndex CreateIndex(string text)
    {
        var style = TextDefaults.DefaultStyle with { FontSize = 20 };
        var lines = TextLayout.ResolveLines(
            RichText.Create(text, style),
            new EsRect(0, 0, 600, 300),
            FixedTextMetrics.Measure,
            lineHeightFactor: 1.0);

        return TextLineIndex.Create(lines, text)!;
    }
}
