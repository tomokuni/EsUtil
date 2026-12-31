using EsUtil.Platform.Core.Geometry;
using Xunit;

namespace EsUtil.Feature.TextRecognition.MewUI.Tests;

/// <summary>重ねて描く文字の実測（<see cref="TextRecognitionControl.Measure"/>）の検証。</summary>
/// <remarks>
/// <b>文字の境界が文字数ぶん返る</b>ことを確かめる（選択の矩形と押した位置の判定がこの位置だけを使うため、
/// 数が足りないと選択が行の端へ張り付く）。
/// </remarks>
[Collection("MewUiControl")]
public sealed class TextRecognitionTextMeasurerTests
{
    /// <summary>文字の境界が文字数 + 1 個返り、右へ単調に進むことを確認する。</summary>
    [Fact]
    internal void Measure_returns_monotonic_offsets()
    {
        var overlay = new TextRecognitionControl();
        const string text = "abcあい";

        var metrics = overlay.Measure(text, 20);

        Assert.Equal(text.Length, metrics.Length);
        Assert.Equal(0, metrics.ResolveOffset(0), 3);
        Assert.True(metrics.Size.Height > 0, $"height={metrics.Size.Height}");
        for (var i = 0; i < metrics.Length; i++)
        {
            Assert.True(
                metrics.ResolveOffset(i + 1) >= metrics.ResolveOffset(i),
                $"offset[{i}]={metrics.ResolveOffset(i)} offset[{i + 1}]={metrics.ResolveOffset(i + 1)}");
        }

        // 末尾は文字列の幅の近く（字の送りだけを持つため、実寸の幅とほぼ一致する）
        Assert.True(metrics.ResolveOffset(metrics.Length) > 0);
        Assert.True(
            Math.Abs(metrics.Size.Width - metrics.ResolveOffset(metrics.Length)) <= 2,
            $"width={metrics.Size.Width} end={metrics.ResolveOffset(metrics.Length)}");
    }

    /// <summary>空の文字列は空の実測になることを確認する。</summary>
    [Fact]
    internal void Measure_returns_empty_for_empty_text()
        => Assert.Equal(0, new TextRecognitionControl().Measure("", 20).Length);
    /// <summary>選択の範囲（幅）が、実際に描いた文字の幅と一致することを確認する。</summary>
    /// <remarks>
    /// 文字の字幅は UI のフォントで決まるため、認識した矩形のまま選択を描くと文字と枠がずれる。
    /// </remarks>
    [Fact]
    internal void 選択の範囲が描いた文字の幅と一致する()
    {
        const int width = 200;
        const int height = 60;
        var line = new TextRecognitionDocumentLine(
            "abc",
            new EsRectInt(10, 10, 80, 20),
            [new EsUtil.Platform.Core.Ocr.TextRecognitionWord("abc", new EsRectInt(10, 10, 80, 20))]);
        var document = new TextRecognitionDocument(width, height, "ja", "test", [line]);

        var presenter = new TextRecognitionPresenter();
        var measurer = new TextRecognitionControl { Appearance = presenter.Appearance };
        var range = new TextRecognitionTextRange(
            new TextRecognitionTextPosition(0, 0),
            new TextRecognitionTextPosition(0, 3));

        var plan = presenter.ResolveDrawPlan(document, new EsRect(0, 0, width, height), range, measurer);

        var drawn = Assert.Single(plan.Lines);
        var selection = Assert.Single(plan.SelectionRects);
        Assert.True(selection.Width < 40, $"selection width={selection.Width} textX={drawn.TextX}");
        Assert.True(selection.Width > 5, $"selection width={selection.Width}");
        Assert.True(Math.Abs(drawn.TextX - selection.X) <= 2, $"textX={drawn.TextX} selection.X={selection.X}");
    }
}
