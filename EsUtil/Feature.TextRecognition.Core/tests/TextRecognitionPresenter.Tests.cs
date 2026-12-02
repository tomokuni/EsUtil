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
}