using System.Collections.Immutable;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Ocr;
using Xunit;

namespace EsUtil.Feature.TextRecognition.Core.Tests;

/// <summary><see cref="TextRecognitionPresenter"/> の検証。</summary>
public sealed class TextRecognitionPresenterTests
{
    private static TextRecognitionDocument CreateDocument(params EsRectInt[] lineBounds)
    {
        var lines = ImmutableArray.CreateBuilder<TextRecognitionDocumentLine>(lineBounds.Length);
        foreach (var bounds in lineBounds)
        {
            lines.Add(new TextRecognitionDocumentLine(
                "text",
                bounds,
                ImmutableArray.Create(new TextRecognitionWord("text", bounds)),
                "text"));
        }

        return new TextRecognitionDocument(100, 100, "ja", "test", lines.ToImmutable());
    }

    /// <summary>行の位置を表示矩形へ写すことを確認する。</summary>
    [Fact]
    internal void ResolveDrawPlan_maps_lines_to_display_rect()
    {
        var presenter = new TextRecognitionPresenter();
        var document = CreateDocument(new EsRectInt(10, 20, 30, 10));

        var plan = presenter.ResolveDrawPlan(document, new EsRect(0, 0, 200, 200));

        // 余白 2 ピクセル・倍率 2 倍（100 → 200）
        var line = Assert.Single(plan.Lines);
        var rect = line.Bounds;
        Assert.Equal(16, rect.X, 3);
        Assert.Equal(36, rect.Y, 3);
        Assert.Equal(68, rect.Width, 3);
        Assert.Equal(28, rect.Height, 3);
        Assert.Equal("text", line.Text);
        Assert.Equal(presenter.Appearance.BorderThickness, plan.BorderThickness, 3);
    }

    /// <summary>文字の大きさが行の高さから決まることを確認する。</summary>
    [Fact]
    internal void ResolveDrawPlan_sizes_font_from_line_height()
    {
        var presenter = new TextRecognitionPresenter();
        var document = CreateDocument(new EsRectInt(10, 20, 30, 10));

        var plan = presenter.ResolveDrawPlan(document, new EsRect(0, 0, 200, 200));

        Assert.Equal(14.4, Assert.Single(plan.Lines).FontSize, 3);
    }

    /// <summary>画像の表示位置の分だけずらすことを確認する。</summary>
    [Fact]
    internal void ResolveDrawPlan_offsets_by_display_origin()
    {
        var presenter = new TextRecognitionPresenter();
        var document = CreateDocument(new EsRectInt(0, 0, 10, 10));

        var plan = presenter.ResolveDrawPlan(document, new EsRect(50, 60, 100, 100));

        var rect = Assert.Single(plan.Lines).Bounds;
        Assert.Equal(50, rect.X, 3);
        Assert.Equal(60, rect.Y, 3);
        Assert.Equal(12, rect.Width, 3);
        Assert.Equal(12, rect.Height, 3);
    }

    /// <summary>行が無い場合は空の計画を返すことを確認する。</summary>
    [Fact]
    internal void ResolveDrawPlan_returns_empty_without_lines()
    {
        var presenter = new TextRecognitionPresenter();

        var plan = presenter.ResolveDrawPlan(CreateDocument(), new EsRect(0, 0, 100, 100));

        Assert.Empty(plan.Lines);
        Assert.Empty(plan.SelectionRects);
    }

    /// <summary>表示矩形が不正な場合は空の計画を返すことを確認する。</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    internal void ResolveDrawPlan_returns_empty_for_invalid_display(double width)
    {
        var presenter = new TextRecognitionPresenter();

        var plan = presenter.ResolveDrawPlan(CreateDocument(new EsRectInt(0, 0, 10, 10)), new EsRect(0, 0, width, 100));

        Assert.Empty(plan.Lines);
    }

    /// <summary>行の下地と文字だけを計画し、画像の位置以外を覆わないことを確認する。</summary>
    /// <remarks>全面を半透明で覆うと画像が灰色になるため、覆う矩形を持たない。</remarks>
    [Fact]
    internal void ResolveDrawPlan_does_not_cover_image()
    {
        var presenter = new TextRecognitionPresenter();
        var document = CreateDocument(new EsRectInt(40, 40, 20, 20));

        var plan = presenter.ResolveDrawPlan(document, new EsRect(0, 0, 100, 100));

        var line = Assert.Single(plan.Lines);
        Assert.Equal(24, line.Bounds.Width, 3);
        Assert.Equal(24, line.Bounds.Height, 3);
    }

    /// <summary>選択の矩形が表示座標で返ることを確認する。</summary>
    [Fact]
    internal void ResolveDrawPlan_returns_selection_rects()
    {
        var presenter = new TextRecognitionPresenter();
        var document = CreateDocument(new EsRectInt(10, 20, 30, 10));
        var range = new TextRecognitionTextRange(
            new TextRecognitionTextPosition(0, 0),
            new TextRecognitionTextPosition(0, 4));

        var plan = presenter.ResolveDrawPlan(document, new EsRect(0, 0, 200, 200), range);

        var selection = Assert.Single(plan.SelectionRects);
        Assert.Equal(16, selection.X, 3);
        Assert.True(selection.Width > 0);
    }

    /// <summary>表示座標の位置から文字の間を求めることを確認する。</summary>
    [Fact]
    internal void HitTest_maps_display_point_to_source()
    {
        var document = CreateDocument(new EsRectInt(10, 20, 30, 10));
        // 表示は 2 倍。 元画像の (12, 25) は表示の (24, 50)
        var position = TextRecognitionPresenter.HitTest(document, new EsRect(0, 0, 200, 200), new EsPoint(24, 50));

        Assert.Equal(0, position.Line);
    }

    /// <summary>行の矩形の内側を指したときだけ true を返すことを確認する。</summary>
    [Fact]
    internal void TryHitTest_returns_true_inside_line()
    {
        var document = CreateDocument(new EsRectInt(10, 20, 30, 10));
        // 表示は 2 倍。 元画像の (12, 25) は表示の (24, 50)
        var hit = TextRecognitionPresenter.TryHitTest(
            document, new EsRect(0, 0, 200, 200), new EsPoint(24, 50), out var position);

        Assert.True(hit);
        Assert.Equal(0, position.Line);
    }

    /// <summary>文字の無い余白を指したときは false を返すことを確認する。</summary>
    [Fact]
    internal void TryHitTest_returns_false_outside_line()
    {
        var document = CreateDocument(new EsRectInt(10, 20, 30, 10));
        // 元画像の (90, 90) は表示の (180, 180)。 どの行にも入らない
        var hit = TextRecognitionPresenter.TryHitTest(
            document, new EsRect(0, 0, 200, 200), new EsPoint(180, 180), out var position);

        Assert.False(hit);
        Assert.Equal(default, position);
    }

    /// <summary>外観を安全域へ補正することを確認する。</summary>
    [Fact]
    internal void Appearance_is_normalized()
    {
        var presenter = new TextRecognitionPresenter(
            TextRecognitionAppearance.Default with { BorderThickness = 100, LinePadding = -5, FontScale = 5 });

        Assert.Equal(8, presenter.Appearance.BorderThickness, 3);
        Assert.Equal(0, presenter.Appearance.LinePadding, 3);
        Assert.Equal(1.2, presenter.Appearance.FontScale, 3);
    }

    /// <summary>文字の実寸を測れたときは、描き始めの位置をコアが決めることを確認する。</summary>
    /// <remarks>UI が自分の実測で中央へ寄せると、選択の矩形（同じ実測から作る）とずれる。</remarks>
    [Fact]
    internal void ResolveDrawPlan_places_text_from_measured_size()
    {
        var presenter = new TextRecognitionPresenter();
        var document = CreateDocument(new EsRectInt(10, 20, 30, 10));

        var plan = presenter.ResolveDrawPlan(document, new EsRect(0, 0, 200, 200), null, new FixedWidthMeasurer());

        var line = Assert.Single(plan.Lines);
        Assert.Equal(16, line.TextX, 3);
        // 行の領域の高さ 28 の中央へ 14.4 の文字を寄せる
        Assert.Equal(42.8, line.TextY, 3);
    }

    /// <summary>選択の矩形が測った文字の位置と一致することを確認する。</summary>
    /// <remarks>文字と選択の範囲が一致しない不具合（実測 2026-12-03）の再発を防ぐ。</remarks>
    [Fact]
    internal void ResolveDrawPlan_aligns_selection_with_measured_characters()
    {
        var presenter = new TextRecognitionPresenter();
        var document = CreateDocument(new EsRectInt(10, 20, 30, 10));
        var range = new TextRecognitionTextRange(
            new TextRecognitionTextPosition(0, 1),
            new TextRecognitionTextPosition(0, 3));

        var plan = presenter.ResolveDrawPlan(document, new EsRect(0, 0, 200, 200), range, new FixedWidthMeasurer());

        var selection = Assert.Single(plan.SelectionRects);
        Assert.Equal(26, selection.X, 3);
        Assert.Equal(20, selection.Width, 3);
        Assert.Equal(42.8, selection.Y, 3);
        Assert.Equal(14.4, selection.Height, 3);
    }

    /// <summary>測った文字の位置で押した文字の間を求めることを確認する。</summary>
    [Fact]
    internal void TryHitTest_uses_measured_characters()
    {
        var document = CreateDocument(new EsRectInt(10, 20, 30, 10));
        var measurer = new FixedWidthMeasurer();

        // 1 文字目（16〜26）の左寄りは手前
        Assert.True(TextRecognitionPresenter.TryHitTest(
            document, new EsRect(0, 0, 200, 200), new EsPoint(20, 50), out var first, measurer));
        Assert.Equal(new TextRecognitionTextPosition(0, 0), first);

        // 2 文字目（26〜36）の左寄りは 1
        Assert.True(TextRecognitionPresenter.TryHitTest(
            document, new EsRect(0, 0, 200, 200), new EsPoint(27, 50), out var second, measurer));
        Assert.Equal(new TextRecognitionTextPosition(0, 1), second);

        // 行の右外は末尾
        Assert.True(TextRecognitionPresenter.TryHitTest(
            document, new EsRect(0, 0, 200, 200), new EsPoint(70, 50), out var last, measurer));
        Assert.Equal(new TextRecognitionTextPosition(0, 4), last);
    }

    /// <summary>測った文字の位置でも、行の外を指したときは false を返すことを確認する。</summary>
    [Fact]
    internal void TryHitTest_with_measurer_returns_false_outside_line()
    {
        var document = CreateDocument(new EsRectInt(10, 20, 30, 10));

        var hit = TextRecognitionPresenter.TryHitTest(
            document, new EsRect(0, 0, 200, 200), new EsPoint(180, 180), out var position, new FixedWidthMeasurer());

        Assert.False(hit);
        Assert.Equal(default, position);
    }

    /// <summary>文字の実寸を文字数で按分することを確認する（測る仕組みが無いときの近似）。</summary>
    [Fact]
    internal void Estimate_distributes_offsets_evenly()
    {
        var metrics = TextRecognitionTextMetrics.Estimate(4, new EsSize(40, 10));

        Assert.Equal(4, metrics.Length);
        Assert.Equal(0, metrics.ResolveOffset(0), 3);
        Assert.Equal(10, metrics.ResolveOffset(1), 3);
        Assert.Equal(40, metrics.ResolveOffset(4), 3);
        Assert.Equal(40, metrics.ResolveOffset(99), 3);
    }

    /// <summary>文字の幅をすべて同じにして測る偽の実測（UI の実装を使わずに位置を確かめる）。</summary>
    private sealed class FixedWidthMeasurer : ITextRecognitionTextMeasurer
    {
        /// <summary>文字の幅（DIP）。</summary>
        private const double CharacterWidth = 10;

        /// <inheritdoc />
        public TextRecognitionTextMetrics Measure(string text, double fontSize)
        {
            var offsets = ImmutableArray.CreateBuilder<double>(text.Length + 1);
            for (var i = 0; i <= text.Length; i++)
            {
                offsets.Add(CharacterWidth * i);
            }

            return new TextRecognitionTextMetrics(new EsSize(CharacterWidth * text.Length, fontSize), offsets.ToImmutable());
        }
    }
}