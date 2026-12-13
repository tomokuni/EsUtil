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

    private readonly Func<double, double, DrawingFont> _resolveFont;
    private readonly CapacityLimitedCache<(string Text, double FontSize, double Scaling), TextRecognitionTextMetrics> _cache;

    private static readonly DrawingBitmap s_placeholder = new(1, 1);

    /// <summary>文字の実寸を測る仕組みを初期化する。</summary>
    /// <param name="resolveFont">フォントサイズとスケーリング係数から描画に使うフォントを解決する処理。</param>
    public TextRecognitionTextMeasurer(Func<double, double, DrawingFont> resolveFont)
    {
        ArgumentNullException.ThrowIfNull(resolveFont);
        _resolveFont = resolveFont;
        _cache = new CapacityLimitedCache<(string Text, double FontSize, double Scaling), TextRecognitionTextMetrics>(
            key =>
            {
                using var font = _resolveFont(key.FontSize, key.Scaling);
                return MeasureCore(key.Text, font, key.Scaling);
            });
    }

    /// <inheritdoc />
    public TextRecognitionTextMetrics Measure(string text, double fontSize)
        => Measure(text, fontSize, 1);

    /// <summary>DPI を含めて文字列を 1 行で組んだときの実寸と文字の境界を測る。</summary>
    /// <param name="text">測る文字列。</param>
    /// <param name="fontSize">フォントサイズ（DIP）。</param>
    /// <param name="scaling">DIP から物理ピクセルへ写す倍率。</param>
    /// <returns>実寸と文字の境界（DIP）。</returns>
    public TextRecognitionTextMetrics Measure(string text, double fontSize, double scaling)
    {
        if (string.IsNullOrEmpty(text) || !(fontSize > 0))
        {
            return TextRecognitionTextMetrics.Empty;
        }

        var resolvedScaling = EsUtil.Platform.Core.Coord.DpiScaler.NormalizeScaling(scaling);
        return _cache.GetOrAdd((text, fontSize, resolvedScaling));
    }

    /// <summary>描画と同じ書式を作る。</summary>
    /// <param name="measurable">文字の範囲を測るための書式にする場合は <see langword="true"/>。</param>
    /// <returns>書式。</returns>
    /// <remarks>
    /// <b>余白を持たない書式（<see cref="StringFormat.GenericTypographic"/>）を基にする</b>: 既定の書式で
    /// <c>DrawString</c> すると文字の前後に 1/6 em の余白が入り、描いた文字の位置と測った境界が<b>同時に</b>ずれる
    /// （実測 2026-12-09: 文字の前の余白 3 DIP。 さらに境界を 1 文字ずらして取っていた）。
    /// 余白を持たない書式なら、コアが決めた位置（<c>TextX</c>）がそのまま先頭の文字の左端になる。
    /// </remarks>
    internal static DrawingStringFormat CreateFormat(bool measurable)
    {
        var format = new DrawingStringFormat(DrawingStringFormat.GenericTypographic)
        {
            Trimming = DrawingStringTrimming.None,
            FormatFlags = DrawingStringFormat.GenericTypographic.FormatFlags
                | StringFormatFlags.NoWrap
                | StringFormatFlags.MeasureTrailingSpaces,
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Near,
        };

        if (!measurable)
        {
            format.FormatFlags &= ~StringFormatFlags.MeasureTrailingSpaces;
        }

        return format;
    }

    /// <summary>文字列を 1 行で組んだときの実寸と文字の境界の位置を測る。</summary>
    /// <param name="text">測る文字列。</param>
    /// <param name="font">文字のフォント。</param>
    /// <param name="scaling">物理ピクセルへ写す倍率。</param>
    /// <returns>実寸と文字の境界の位置。</returns>
    /// <remarks>
    /// <b>境界 <c>i</c> は文字 <c>i</c> の左端（末尾だけは最後の文字の右端）</b>にする。 文字 <c>i</c> の矩形の
    /// 左端をそのまま境界 <c>i</c> にすると、1 文字ぶん手前の境界になり、選択の端が 1 文字ずれる（実測 2026-12-09）。
    /// </remarks>
    private static TextRecognitionTextMetrics MeasureCore(string text, DrawingFont font, double scaling)
    {
        using var graphics = Graphics.FromImage(s_placeholder);
        graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
        using var format = CreateFormat(measurable: true);
        var size = graphics.MeasureString(text, font, new PointF(0, 0), format);

        var bounds = new RectangleF[text.Length];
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
                bounds[start + i] = regions[i].GetBounds(graphics);
            }
        }

        var offsets = ImmutableArray.CreateBuilder<double>(text.Length + 1);
        for (var i = 0; i < text.Length; i++)
        {
            offsets.Add(bounds[i].Left / scaling);
        }

        // 末尾は最後の文字の右端にする（文字列の実寸の幅は右側の余白を含むことがある）
        offsets.Add(Math.Max(bounds[text.Length - 1].Right / scaling, offsets[text.Length - 1]));

        return new TextRecognitionTextMetrics(
            new EsSize(size.Width / scaling, size.Height / scaling),
            offsets.ToImmutable());
    }
}
