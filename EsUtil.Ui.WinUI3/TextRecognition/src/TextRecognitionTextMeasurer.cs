using EsUtil.Platform.Core.Caching;
using EsUtil.Platform.Core.Geometry;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace EsUtil.Ui.WinUI3.TextRecognition;

/// <summary>重ねて描く文字列の実寸と文字の境界の位置を、XAML の <see cref="TextBlock"/> の実測で測る。</summary>
/// <remarks>
/// <b>描画と同じ要素で測る</b>: 測った位置と描いた位置がずれると、重ねた文字と選択の範囲が一致しない。<br/>
/// <b>文字の境界は「後ろ側の文字列の幅」から求める</b>: XAML には文字ごとの位置を返す API が無い。
/// 1 文字ずつ測った幅を合計する方法は、文字の間の詰め・空白の幅・文字列全体の幅との差が<b>積み上がり</b>、
/// 行の途中で選択の端が文字の中央に落ちる（実測 2026-12-09: 選択の端が字の途中で切れた）。
/// 境界 <c>i</c> は <c>全体の幅 - text[i..] の幅</c> で求める（先頭と末尾は必ず全体の幅と一致し、
/// 文字の間の詰めも実物の組版のまま反映される。 後ろ側を測るため、末尾の空白が測れない問題も避けられる）。<br/>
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

        // 境界 i は「全体の幅 - text[i..] の幅」。 後ろから測るため、先頭ほど幅の大きい文字列になる
        var offsets = new double[text.Length + 1];
        offsets[text.Length] = size.Width;
        for (var i = text.Length - 1; i >= 0; i--)
        {
            probe.Text = text[i..];
            probe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var offset = size.Width - probe.DesiredSize.Width;

            // 丸めでわずかに戻ることがあるため、単調に進むようにする
            offsets[i] = Math.Min(offset, offsets[i + 1]);
        }

        return new TextRecognitionTextMetrics(new EsSize(size.Width, size.Height), [.. offsets]);
    }
}
