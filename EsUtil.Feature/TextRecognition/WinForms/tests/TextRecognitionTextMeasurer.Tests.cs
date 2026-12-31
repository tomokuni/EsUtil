using EsUtil.Platform.Core.Geometry;
using Xunit;

namespace EsUtil.Feature.TextRecognition.WinForms.Tests;

/// <summary>重ねて描く文字の実測（<see cref="TextRecognitionControl.Measure"/>）の検証。</summary>
/// <remarks>
/// <b>文字の境界が文字数ぶん返る</b>ことを確かめる（選択の矩形と押した位置の判定がこの位置だけを使うため、
/// 数が足りないと選択が行の端へ張り付く）。
/// </remarks>
[Collection("TextRecognitionGdi")]
public sealed class TextRecognitionTextMeasurerTests
{
    /// <summary>文字の境界が文字数 + 1 個返り、右へ単調に進むことを確認する。</summary>
    [Fact]
    internal void Measure_returns_monotonic_offsets()
    {
        using var overlay = new TextRecognitionControl();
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

        // 末尾は文字列の実寸の幅（文字の送りの合計）
        Assert.True(metrics.ResolveOffset(metrics.Length) > 0);
        Assert.True(
            Math.Abs(metrics.Size.Width - metrics.ResolveOffset(metrics.Length)) <= 2,
            $"width={metrics.Size.Width} end={metrics.ResolveOffset(metrics.Length)}");
    }

    /// <summary>空の文字列は空の実測になることを確認する。</summary>
    [Fact]
    internal void Measure_returns_empty_for_empty_text()
    {
        using var overlay = new TextRecognitionControl();
        Assert.Equal(0, overlay.Measure("", 20).Length);
    }

    /// <summary>文字の境界が「先頭からの幅」と一致することを確認する。</summary>
    /// <remarks>
    /// 文字 <c>i</c> の矩形の左端をそのまま境界 <c>i</c> にすると 1 文字ぶん手前になり、選択の端が 1 文字ずれる
    /// 同じ書式で測った先頭からの幅と比べれば、そのずれは検出できる。
    /// </remarks>
    [Fact]
    internal void Measure_offsets_match_prefix_widths()
    {
        using var overlay = new TextRecognitionControl();
        const string text = "Avalonia の選択と文字";
        const float fontSize = 16;

        var metrics = overlay.Measure(text, fontSize);

        using var bitmap = new System.Drawing.Bitmap(1, 1);
        using var graphics = System.Drawing.Graphics.FromImage(bitmap);
        using var font = new System.Drawing.Font(
            "Segoe UI", fontSize, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
        using var format = TextRecognitionTextMeasurer.CreateFormat(measurable: true);

        for (var i = 1; i < text.Length; i++)
        {
            var prefix = graphics.MeasureString(text[..i], font, new System.Drawing.PointF(0, 0), format).Width;

            // GDI+ の文字の矩形は画素へ丸められるため 2 画素ほどずれる（1 文字ぶんのずれは 8 画素以上になる）
            Assert.True(
                Math.Abs(metrics.ResolveOffset(i) - prefix) <= 4,
                $"i={i} offset={metrics.ResolveOffset(i)} prefix={prefix}");
        }
    }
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
        Assert.Equal(drawn.TextX, selection.X, 3);
    }
}
