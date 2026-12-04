using System.Collections.Immutable;
using System.Drawing.Text;
using EsUtil.Platform.Core.Caching;
using EsUtil.Platform.Core.Geometry;
using DrawingBitmap = System.Drawing.Bitmap;
using DrawingFont = System.Drawing.Font;
using DrawingStringFormat = System.Drawing.StringFormat;
using DrawingStringTrimming = System.Drawing.StringTrimming;

namespace EsUtil.Ui.WinForms.TextRecognition;

/// <summary>重ねて描く文字列の実寸と文字の境界の位置を、GDI+ の文字の仕組みで測る。</summary>
/// <remarks>
/// <b>描画と同じ書式で測る</b>: 測った位置と描いた位置がずれると、重ねた文字と選択の範囲が一致しない
/// （<c>Graphics.MeasureCharacterRanges</c> は描画に使うフォントと書式の文字の位置を返す）。<br/>
/// <b>結果は文字列と大きさごとに覚える</b>（選択のドラッグ中に同じ行を何度も測らない）。
/// </remarks>
internal sealed class TextRecognitionTextMeasurer : ITextRecognitionTextMeasurer
{
    /// <summary>1 回の測定で指定できる文字の範囲の上限（GDI+ の制限）。</summary>
    private const int MaxRangesPerCall = 32;

    /// <summary>文字の範囲を測るための面の大きさ（折り返さないため十分に広く取る）。</summary>
    private const float MeasureExtent = 100000;

    private readonly Func<double, DrawingFont> _resolveFont;
    private readonly CapacityLimitedCache<(string Text, double FontSize, string Family, bool Bold, bool Italic), TextRecognitionTextMetrics> _cache;

    private static readonly DrawingBitmap s_placeholder = new(1, 1);

    /// <summary>文字の実寸を測る仕組みを初期化する。</summary>
    /// <param name="resolveFont">フォントサイズから描画に使うフォントを解決する処理。</param>
    public TextRecognitionTextMeasurer(Func<double, DrawingFont> resolveFont)
    {
        ArgumentNullException.ThrowIfNull(resolveFont);
        _resolveFont = resolveFont;
        _cache = new CapacityLimitedCache<(string Text, double FontSize, string Family, bool Bold, bool Italic), TextRecognitionTextMetrics>(
            key => MeasureCore(key.Text, _resolveFont(key.FontSize)));
    }

    /// <inheritdoc />
    public TextRecognitionTextMetrics Measure(string text, double fontSize)
    {
        if (string.IsNullOrEmpty(text) || !(fontSize > 0))
        {
            return TextRecognitionTextMetrics.Empty;
        }

        var font = _resolveFont(fontSize);
        var key = (text, fontSize, font.FontFamily.Name, font.Bold, font.Italic);
        return _cache.GetOrAdd(key);
    }

    /// <summary>描画と同じ書式を作る。</summary>
    /// <param name="measurable">文字の範囲を測るための書式にする場合は <see langword="true"/>。</param>
    /// <returns>書式。</returns>
    internal static DrawingStringFormat CreateFormat(bool measurable)
    {
        var format = new DrawingStringFormat
        {
            Trimming = DrawingStringTrimming.None,
            FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces,
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Near,
        };

        if (!measurable)
        {
            format.FormatFlags = StringFormatFlags.NoWrap;
        }

        return format;
    }

    /// <summary>文字列を 1 行で組んだときの実寸と文字の境界の位置を測る。</summary>
    /// <param name="text">測る文字列。</param>
    /// <param name="font">文字のフォント。</param>
    /// <returns>実寸と文字の境界の位置。</returns>
    private static TextRecognitionTextMetrics MeasureCore(string text, DrawingFont font)
    {
        using var graphics = Graphics.FromImage(s_placeholder);
        graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
        using var format = CreateFormat(measurable: true);
        var size = graphics.MeasureString(text, font, new PointF(0, 0), format);

        var offsets = ImmutableArray.CreateBuilder<double>(text.Length + 1);
        offsets.Add(0);
        for (var start = 0; start < text.Length; start += MaxRangesPerCall)
        {
            var count = Math.Min(MaxRangesPerCall, text.Length - start);
            var ranges = new CharacterRange[count];
            for (var i = 0; i < count; i++)
            {
                ranges[i] = new CharacterRange(start + i, 1);
            }

            format.SetMeasurableCharacterRanges(ranges);
            var regions = graphics.MeasureCharacterRanges(
                text, font, new RectangleF(0, 0, MeasureExtent, MeasureExtent), format);
            for (var i = 0; i < count; i++)
            {
                offsets.Add(regions[i].GetBounds(graphics).Left);
            }
        }

        // 末尾は文字列の実寸の幅にする（最後の文字の右側の送りを含める）
        offsets[text.Length] = Math.Max(offsets[text.Length], size.Width);
        return new TextRecognitionTextMetrics(new EsSize(size.Width, size.Height), offsets.ToImmutable());
    }
}
