using System.Drawing.Text;
using EsUtil.Platform.Core.Caching;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.WinForms.Imaging;

namespace EsUtil.Feature.StyledText.WinForms;

/// <summary>書式付き文字列の描画と実寸の計測（GDI+ への写し）。</summary>
/// <remarks>
/// <b>位置は決めない</b>: 折り返しと行の配置は <see cref="TextLayout"/> が、行の中の文字位置は
/// <see cref="TextLineLayout"/> が単一所有する。 本クラスは解決済みの行を GDI+ へ写すだけである。<br/>
/// <b>行の高さは斜体で変えない</b>: 斜体は字を傾けるだけであり、行の高さ・ベースラインを変えると 1 行ごとに
/// 間隔が変わる（UI 版で同じ規則）。<br/>
/// <b>測る面は使い回す</b>: 画面に依存しない測面を 1 つだけ持つ。
/// </remarks>
internal static class RichTextPainter
{
    /// <summary>文字の描画に使うブラシ（スレッドごとに共有）。</summary>
    [ThreadStatic]
    private static SolidBrush? s_textBrush;

    /// <summary>行の実寸を再利用する。</summary>
    private static readonly CapacityLimitedCache<TextStyle, TextLineMetrics> s_lineMetrics =
        new(static style => MeasureLineMetricsCore(style), 128);

    /// <summary>文字列の送り幅を再利用する。</summary>
    private static readonly CapacityLimitedCache<(string Text, TextStyle Style), double> s_widths =
        new(static key => MeasureWidthCore(key.Text, key.Style), 128);

    /// <summary>描画に使う文字の書式。</summary>
    private static readonly StringFormat s_drawFormat = new(StringFormat.GenericTypographic)
    {
        FormatFlags = StringFormatFlags.NoWrap,
    };

    /// <summary>文字列と書式から実寸を測る。</summary>
    /// <param name="text">文字列。</param>
    /// <param name="style">書式。</param>
    /// <returns>実寸（元画像ピクセル）。 高さは斜体を外した書式で測る。</returns>
    internal static EsSize Measure(string text, TextStyle style)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(style);

        var width = text.Length == 0 ? 0 : MeasureWidth(text, style);
        return new EsSize(width, MeasureLineMetrics(style).Height);
    }

    /// <summary>行の実寸（高さとベースライン）を測る（斜体を外した書式で測る）。</summary>
    /// <param name="style">書式。</param>
    /// <returns>行の実寸。</returns>
    internal static TextLineMetrics MeasureLineMetrics(TextStyle style)
        => s_lineMetrics.GetOrAdd(style);

    /// <summary>行の実寸を生成する。</summary>
    private static TextLineMetrics MeasureLineMetricsCore(TextStyle style)
    {
        ArgumentNullException.ThrowIfNull(style);

        var measureStyle = style with { IsItalic = false };
        using var family = new FontFamily(measureStyle.FontFamily);
        var font = GdiText.GetFont(
            family,
            (float)measureStyle.FontSize,
            measureStyle.IsBold ? FontStyle.Bold : FontStyle.Regular,
            GraphicsUnit.Pixel);
        var lineSpacing = font.FontFamily.GetLineSpacing(font.Style);
        var emHeight = font.FontFamily.GetEmHeight(font.Style);
        var ascent = font.FontFamily.GetCellAscent(font.Style);
        if (lineSpacing <= 0 || emHeight <= 0)
        {
            return new TextLineMetrics(style.FontSize * 1.2, style.FontSize);
        }

        return new TextLineMetrics(
            style.FontSize * lineSpacing / emHeight,
            style.FontSize * ascent / emHeight);
    }

    /// <summary>行を描く（ベースラインを 1 本に決める）。</summary>
    /// <param name="graphics">描画先。</param>
    /// <param name="line">行。</param>
    internal static void DrawLine(Graphics graphics, TextLinePlan line)
    {
        ArgumentNullException.ThrowIfNull(graphics);
        ArgumentNullException.ThrowIfNull(line);

        var baseline = TextLineLayout.ResolveBaseline(line, MeasureLineMetrics);
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        foreach (var segment in line.Segments)
        {
            DrawSegment(graphics, segment, baseline);
        }
    }

    /// <summary>区間を描く（下線・取り消し線を含む）。</summary>
    /// <param name="graphics">描画先。</param>
    /// <param name="segment">区間。</param>
    /// <param name="baseline">行のベースライン。</param>
    private static void DrawSegment(Graphics graphics, TextSegmentPlan segment, double baseline)
    {
        var style = segment.Style;
        var fontStyle = FontStyle.Regular;
        if (style.IsBold)
        {
            fontStyle |= FontStyle.Bold;
        }
        if (style.IsItalic)
        {
            fontStyle |= FontStyle.Italic;
        }

        using var family = new FontFamily(style.FontFamily);
        var font = GdiText.GetFont(family, (float)style.FontSize, fontStyle, GraphicsUnit.Pixel);

        // 文字の上端はベースラインから自分のベースラインを引いて決める（区間ごとに縦位置を決めない）
        var metrics = MeasureLineMetrics(style);
        var top = (float)(baseline - metrics.Baseline);
        graphics.DrawString(
            segment.Text,
            font,
            ResolveTextBrush(style.Color),
            new PointF((float)segment.Bounds.X, top),
            s_drawFormat);

        if (!style.IsUnderline && !style.IsStrike)
        {
            return;
        }

        var width = (float)(segment.Bounds.Width > 0 ? segment.Bounds.Width : Measure(segment.Text, style).Width);
        var thickness = (float)Math.Max(1.0, style.FontSize * TextDrawingAppearance.DecorationThicknessRatio);
        var height = (float)metrics.Height;
        if (style.IsUnderline)
        {
            var y = top + height - (thickness * 2);
            GdiFill.FillRect(
                graphics,
                new EsRect(segment.Bounds.X, y, width, thickness),
                style.Color);
        }

        if (style.IsStrike)
        {
            var y = top + (height / 2);
            GdiFill.FillRect(
                graphics,
                new EsRect(segment.Bounds.X, y, width, thickness),
                style.Color);
        }
    }

    /// <summary>文字列の送り幅を測る。</summary>
    /// <param name="text">文字列。</param>
    /// <param name="style">書式。</param>
    /// <returns>送り幅（元画像ピクセル）。</returns>
    private static double MeasureWidth(string text, TextStyle style)
        => s_widths.GetOrAdd((text, style));

    /// <summary>文字のブラシを取得する（色だけを書き換える）。</summary>
    /// <param name="color">文字色。</param>
    /// <returns>スレッドごとのブラシ。</returns>
    private static SolidBrush ResolveTextBrush(Color color)
    {
        var brush = s_textBrush ??= new SolidBrush(color);
        brush.Color = color;
        return brush;
    }

    /// <summary>文字列の送り幅を生成する。</summary>
    private static double MeasureWidthCore(string text, TextStyle style)
    {
        var fontStyle = FontStyle.Regular;
        if (style.IsBold)
        {
            fontStyle |= FontStyle.Bold;
        }
        if (style.IsItalic)
        {
            fontStyle |= FontStyle.Italic;
        }

        using var family = new FontFamily(style.FontFamily);
        return GdiText.Measure(text, family, style.FontSize, fontStyle).Width;
    }
}
