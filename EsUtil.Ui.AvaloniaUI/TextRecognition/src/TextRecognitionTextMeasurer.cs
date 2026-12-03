using System.Collections.Immutable;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Ui.AvaloniaUI.TextRecognition;

/// <summary>重ねて描く文字列の実寸と文字の境界の位置を、Avalonia の文字の仕組みで測る。</summary>
/// <remarks>
/// <b>描画と同じレイアウトで測る</b>: 測った位置と描いた位置がずれると、重ねた文字と選択の範囲が一致しない
/// （<see cref="TextLayout.HitTestTextPosition"/> は描画に使うレイアウトの文字の位置を返す）。<br/>
/// <b>結果は文字列と大きさごとに覚える</b>（選択のドラッグ中に同じ行を何度も測らない）。
/// </remarks>
internal sealed class TextRecognitionTextMeasurer : ITextRecognitionTextMeasurer
{
    /// <summary>覚えておく実測の上限。</summary>
    private const int CacheLimit = 256;

    /// <summary>描画と実測で共通に使う書体（UI の既定のフォント）。</summary>
    internal static Typeface Typeface { get; } = new(FontFamily.Default);

    private static readonly Dictionary<(string Text, double FontSize), TextRecognitionTextMetrics> s_cache = [];

    private static readonly Lock s_gate = new();

    /// <summary>共有の実測を取得する。</summary>
    internal static TextRecognitionTextMeasurer Instance { get; } = new();

    /// <inheritdoc />
    public TextRecognitionTextMetrics Measure(string text, double fontSize)
    {
        if (string.IsNullOrEmpty(text) || !(fontSize > 0))
        {
            return TextRecognitionTextMetrics.Empty;
        }

        var key = (text, fontSize);
        lock (s_gate)
        {
            if (s_cache.TryGetValue(key, out var cached))
            {
                return cached;
            }
        }

        var metrics = MeasureCore(text, fontSize);
        lock (s_gate)
        {
            if (s_cache.Count >= CacheLimit)
            {
                s_cache.Clear();
            }

            s_cache[key] = metrics;
        }

        return metrics;
    }

    /// <summary>文字列を 1 行で組んだときの実寸と文字の境界の位置を測る。</summary>
    /// <param name="text">測る文字列。</param>
    /// <param name="fontSize">文字の大きさ（DIP）。</param>
    /// <returns>実寸と文字の境界の位置。</returns>
    private static TextRecognitionTextMetrics MeasureCore(string text, double fontSize)
    {
        using var layout = new TextLayout(
            text,
            Typeface,
            fontSize,
            Brushes.Black,
            TextAlignment.Left,
            TextWrapping.NoWrap);

        var offsets = ImmutableArray.CreateBuilder<double>(text.Length + 1);
        for (var i = 0; i <= text.Length; i++)
        {
            offsets.Add(layout.HitTestTextPosition(i).X);
        }

        return new TextRecognitionTextMetrics(new EsSize(layout.Width, layout.Height), offsets.ToImmutable());
    }
}
