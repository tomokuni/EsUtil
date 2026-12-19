using System.Collections.Immutable;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Ocr;
using Xunit;
using DrawingColor = System.Drawing.Color;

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

    /// <summary>文字がハイライト矩形へ収まらない場合だけ文字を縮小することを確認する。</summary>
    [Fact]
    internal void ResolveDrawPlan_shrinks_text_but_never_enlarges_it()
    {
        var presenter = new TextRecognitionPresenter();
        var document = CreateDocument(new EsRectInt(10, 20, 30, 10));

        var fitted = presenter.ResolveDrawPlan(
            document,
            new EsRect(0, 0, 200, 200),
            null,
            new ScalableWideMeasurer());

        var line = Assert.Single(fitted.Lines);
        Assert.True(line.FontSize < 14.4);
        Assert.True(line.FontSize >= 0.1);

        var notFitted = presenter.ResolveDrawPlan(
            document,
            new EsRect(0, 0, 200, 200),
            null,
            new FixedWidthMeasurer());

        Assert.Equal(14.4, Assert.Single(notFitted.Lines).FontSize, 3);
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

        var line = Assert.Single(plan.Lines);
        var selection = Assert.Single(plan.SelectionRects);
        Assert.Equal(line.TextX, selection.X, 3);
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

    /// <summary>選択ハイライトの内側だけを右クリックの対象にすることを確認する。</summary>
    [Fact]
    internal void ContainsSelectionPoint_returns_true_only_inside_selection_rect()
    {
        var presenter = new TextRecognitionPresenter();
        var document = CreateDocument(new EsRectInt(10, 20, 30, 10));
        presenter.SetDocument(document);
        presenter.ImageDisplayRect = new EsRect(0, 0, 200, 200);
        presenter.Selection = new TextRecognitionTextRange(
            new TextRecognitionTextPosition(0, 0),
            new TextRecognitionTextPosition(0, 4));

        var plan = presenter.ResolveDrawPlan();
        var selection = Assert.Single(plan.SelectionRects);
        var inside = new EsPoint(selection.Center.X, selection.Center.Y);

        Assert.True(presenter.ContainsSelectionPoint(inside));
        Assert.False(presenter.ContainsSelectionPoint(new EsPoint(selection.Right + 100, selection.Bottom + 100)));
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
            TextRecognitionAppearance.Default with
            {
                BorderThickness = 100,
                HighlightPadding = -5,
                HighlightCornerRadius = 100,
            });

        Assert.Equal(8, presenter.Appearance.BorderThickness, 3);
        Assert.Equal(0, presenter.Appearance.HighlightPadding, 3);
        Assert.Equal(32, presenter.Appearance.HighlightCornerRadius, 3);
    }

    /// <summary>選択ハイライトの既定色と設定した色を共有外観へ保持することを確認する。</summary>
    [Fact]
    internal void Appearance_keeps_selection_color()
    {
        Assert.Equal(
            DrawingColor.FromArgb(153, 51, 153, 255),
            TextRecognitionAppearance.Default.SelectionColor);

        var color = DrawingColor.FromArgb(120, 10, 20, 30);
        var appearance = TextRecognitionAppearance.Default with
        {
            SelectionColor = color,
        };

        Assert.Equal(color, appearance.SelectionColor);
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
        Assert.Equal(20, line.TextX, 3);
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
        Assert.Equal(30, selection.X, 3);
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

        // 1 文字目（20〜30）の左寄りは手前
        Assert.True(TextRecognitionPresenter.TryHitTest(
            document, new EsRect(0, 0, 200, 200), new EsPoint(21, 50), out var first, measurer));
        Assert.Equal(new TextRecognitionTextPosition(0, 0), first);

        // 2 文字目（30〜40）の左寄りは 1
        Assert.True(TextRecognitionPresenter.TryHitTest(
            document, new EsRect(0, 0, 200, 200), new EsPoint(31, 50), out var second, measurer));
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

    /// <summary>ハイライト余白を押したときは文字の選択を始めないことを確認する。</summary>
    [Fact]
    internal void TryHitTest_余白を文字として扱わない()
    {
        var presenter = new TextRecognitionPresenter(
            TextRecognitionAppearance.Default with
            {
                HighlightPadding = 10,
            });
        var document = CreateDocument(new EsRectInt(10, 20, 30, 10));
        presenter.Measurer = new FixedWidthMeasurer();
        presenter.SetDocument(document);
        presenter.ImageDisplayRect = new EsRect(0, 0, 200, 200);

        // 表示矩形の外側（元の行の上20 DIP）は余白であり、文字の上ではない
        Assert.False(presenter.TryHitTest(new EsPoint(50, 34), out _));
    }

    /// <summary>複数行の選択矩形を行ごとに解決することを確認する。</summary>
    [Fact]
    internal void ResolveDrawPlan_複数行の選択矩形を行ごとに作る()
    {
        var presenter = new TextRecognitionPresenter();
        var document = CreateDocument(
            new EsRectInt(10, 20, 30, 10),
            new EsRectInt(10, 40, 30, 10));
        var range = new TextRecognitionTextRange(
            new TextRecognitionTextPosition(0, 1),
            new TextRecognitionTextPosition(1, 3));

        var plan = presenter.ResolveDrawPlan(
            document,
            new EsRect(0, 0, 200, 200),
            range,
            new FixedWidthMeasurer());

        Assert.Equal(2, plan.SelectionRects.Length);
    }

    /// <summary>ドラッグ中に行の帯の外へ出ても、選択がポインターへ付いてくることを確認する。</summary>
    /// <remarks>
    /// 行の内側だけを対象にすると、斜めにドラッグしたときに選択が途中で止まり、
    /// ポインターの位置と選択の範囲が食い違う（実測 2026-12-09: 行の高さ 14 DIP の帯を
    /// 4 DIP 外れただけで選択が止まった）。
    /// </remarks>
    [Fact]
    internal void ExtendSelection_follows_pointer_outside_line_band()
    {
        var presenter = new TextRecognitionPresenter();
        var document = CreateDocument(new EsRectInt(10, 20, 30, 10));
        presenter.Measurer = new FixedWidthMeasurer();
        presenter.SetDocument(document);
        presenter.ImageDisplayRect = new EsRect(0, 0, 200, 200);

        // 行の内側（表示 X 20〜80・Y 40〜60 の中央）から選択を始める
        Assert.True(presenter.TryBeginSelection(new EsPoint(25, 50)));

        // 文字の帯（Y 40〜60）から下へ 20 DIP 外れた位置でも、近い行へ寄せて広げる
        presenter.ExtendSelection(new EsPoint(65, 75));

        Assert.Equal(new TextRecognitionTextPosition(0, 4), presenter.Selection.GetValueOrDefault().End);
    }

    /// <summary>実測が無い場合も、ドラッグ中は行の帯の外で最寄り行へ寄せることを確認する。</summary>
    /// <remarks>
    /// 実測（<see cref="TextRecognitionPresenter.Measurer"/>）を設定しない利用者でも、行の帯を外れた時点で
    /// 選択が止まらないようにする（実測ありのドラッグと同じ仕様へ揃える）。
    /// </remarks>
    [Fact]
    internal void ExtendSelection_follows_pointer_outside_line_band_without_measurer()
    {
        var presenter = new TextRecognitionPresenter();
        var document = CreateDocument(new EsRectInt(10, 20, 30, 10));
        presenter.SetDocument(document);
        presenter.ImageDisplayRect = new EsRect(0, 0, 200, 200);

        Assert.True(presenter.TryBeginSelection(new EsPoint(25, 50)));

        // 文字の帯（Y 40〜60）から下へ 20 DIP 外れた位置でも、近い行へ寄せて広げる
        presenter.ExtendSelection(new EsPoint(65, 75));

        var selection = presenter.Selection.GetValueOrDefault();
        Assert.Equal(0, selection.End.Line);
        Assert.True(selection.End.Offset > 0);
    }

    /// <summary>ドラッグ中に行の左右の外へ出たときは、行の端へ丸めることを確認する。</summary>
    [Fact]
    internal void ExtendSelection_clamps_at_line_edges()
    {
        var presenter = new TextRecognitionPresenter();
        var document = CreateDocument(new EsRectInt(10, 20, 30, 10));
        presenter.Measurer = new FixedWidthMeasurer();
        presenter.SetDocument(document);
        presenter.ImageDisplayRect = new EsRect(0, 0, 200, 200);

        Assert.True(presenter.TryBeginSelection(new EsPoint(25, 50)));

        // 行の右外（表示 X 150）
        presenter.ExtendSelection(new EsPoint(150, 50));
        Assert.Equal(new TextRecognitionTextPosition(0, 4), presenter.Selection.GetValueOrDefault().End);

        // 行の左外（表示 X 0）
        presenter.ExtendSelection(new EsPoint(0, 50));
        Assert.Equal(new TextRecognitionTextPosition(0, 0), presenter.Selection.GetValueOrDefault().Start);
    }

    /// <summary>画像の表示矩形の外へ出たときは選択を広げないことを確認する。</summary>
    [Fact]
    internal void ExtendSelection_keeps_range_outside_image()
    {
        var presenter = new TextRecognitionPresenter();
        var document = CreateDocument(new EsRectInt(10, 20, 30, 10));
        presenter.Measurer = new FixedWidthMeasurer();
        presenter.SetDocument(document);
        presenter.ImageDisplayRect = new EsRect(0, 0, 200, 200);

        Assert.True(presenter.TryBeginSelection(new EsPoint(25, 50)));
        presenter.ExtendSelection(new EsPoint(65, 50));
        var before = presenter.Selection;

        presenter.ExtendSelection(new EsPoint(65, 400));

        Assert.Equal(before, presenter.Selection);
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

    /// <summary>文字幅がハイライトより広い実測を作る偽の実測。</summary>
    private sealed class ScalableWideMeasurer : ITextRecognitionTextMeasurer
    {
        /// <inheritdoc />
        public TextRecognitionTextMetrics Measure(string text, double fontSize)
        {
            var scale = fontSize / 14.4;
            var characterWidth = 100 * scale;
            var offsets = ImmutableArray.CreateBuilder<double>(text.Length + 1);
            for (var i = 0; i <= text.Length; i++)
            {
                offsets.Add(characterWidth * i);
            }

            return new TextRecognitionTextMetrics(
                new EsSize(characterWidth * text.Length, fontSize),
                offsets.ToImmutable());
        }
    }
}