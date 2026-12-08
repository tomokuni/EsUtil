using System.Collections.Immutable;
using EsUtil.Platform.Core.Caching;
using EsUtil.Platform.Core.Geometry;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace EsUtil.Ui.WinUI3.TextRecognition;

/// <summary>重ねて描く文字列の実寸と文字の境界の位置を、XAML の <see cref="TextBlock"/> の実測で測る。</summary>
/// <remarks>
/// <b>描画と同じ要素で測る</b>: 測った位置と描いた位置がずれると、重ねた文字と選択の範囲が一致しない。<br/>
/// <b>文字の幅は 1 文字ずつ測り、合計を文字列の実寸へ合わせる</b>: XAML には文字ごとの位置を返す API が無いため、
/// 同じ文字の幅を覚えて足し合わせ、最後に実寸の幅との比で均す（両端は実寸と一致する）。<br/>
/// <b>結果は文字列と大きさごとに覚える</b>（選択のドラッグ中に同じ行を何度も測らない）。
/// </remarks>
internal sealed class TextRecognitionTextMeasurer : ITextRecognitionTextMeasurer
{
    private static readonly CapacityLimitedCache<(string Text, double FontSize), TextRecognitionTextMetrics> s_cache =
        new(static key => MeasureCore(key.Text, key.FontSize));

    /// <summary>共有の実測を取得する。</summary>
    internal static TextRecognitionTextMeasurer Instance { get; } = new();

    /// <inheritdoc />
    public TextRecognitionTextMetrics Measure(string text, double fontSize)
    {
        if (string.IsNullOrEmpty(text) || !(fontSize > 0))
        {
            return TextRecognitionTextMetrics.Empty;
        }

        return s_cache.GetOrAdd((text, fontSize));
    }

    /// <summary>文字列を 1 行で組んだときの実寸と文字の境界の位置を測る。</summary>
    /// <param name="text">測る文字列。</param>
    /// <param name="fontSize">文字の大きさ（DIP）。</param>
    /// <returns>実寸と文字の境界の位置。</returns>
    private static TextRecognitionTextMetrics MeasureCore(string text, double fontSize)
    {
        var probe = new TextBlock
        {
            FontSize = fontSize,
            TextWrapping = TextWrapping.NoWrap,
            TextTrimming = TextTrimming.None,
            Text = text,
        };

        probe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var size = probe.DesiredSize;

        var widths = new Dictionary<char, double>();
        var offsets = ImmutableArray.CreateBuilder<double>(text.Length + 1);
        var total = 0.0;
        for (var i = 0; i < text.Length; i++)
        {
            var character = text[i];
            if (!widths.TryGetValue(character, out var width))
            {
                probe.Text = character.ToString();
                probe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                width = probe.DesiredSize.Width;
                widths[character] = width;
            }

            offsets.Add(total);
            total += width;
        }

        offsets.Add(total);

        // 文字の幅の合計を実寸の幅へ合わせる（文字の間の詰めの差を均し、両端を一致させる）
        var scale = total > 0 && size.Width > 0 ? size.Width / total : 1;
        for (var i = 0; i < offsets.Count; i++)
        {
            offsets[i] *= scale;
        }

        return new TextRecognitionTextMetrics(new EsSize(size.Width, size.Height), offsets.ToImmutable());
    }
}
