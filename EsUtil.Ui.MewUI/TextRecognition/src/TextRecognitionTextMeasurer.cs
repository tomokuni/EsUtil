using System.Collections.Immutable;
using Aprillz.MewUI;
using Aprillz.MewUI.Text;
using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Ui.MewUI.TextRecognition;

/// <summary>重ねて描く文字列の実寸と文字の境界の位置を、MewUI の文字の仕組みで測る。</summary>
/// <remarks>
/// <b>描画と同じレイアウトで測る</b>: 測った位置と描いた位置がずれると、重ねた文字と選択の範囲が一致しない
/// （<see cref="ITextLayout.GetCaretBounds(CharacterHit)"/> は描画に使うレイアウトの文字の位置を返す）。<br/>
/// <b>結果は文字列・大きさ・DPI ごとに覚える</b>（選択のドラッグ中に同じ行を何度も測らない）。
/// </remarks>
internal sealed class TextRecognitionTextMeasurer : ITextRecognitionTextMeasurer
{
    /// <summary>覚えておく実測の上限。</summary>
    private const int CacheLimit = 128;

    /// <summary>描画に使うフォントの名前。</summary>
    private const string FontFamilyName = "Segoe UI";

    private static readonly Dictionary<(string Text, double FontSize, uint Dpi), TextRecognitionTextMetrics> s_cache = [];

    private static readonly Lock s_gate = new();

    /// <summary>共有の実測を取得する。</summary>
    internal static TextRecognitionTextMeasurer Instance { get; } = new();

    /// <summary>直近の描画の DPI を取得または設定する。</summary>
    /// <value>描画に使った DPI。 描く前は 96。</value>
    /// <remarks><b>描画と実測で同じ DPI を使う</b>（文字の実寸は DPI で変わる）。</remarks>
    internal static uint Dpi { get; set; } = 96;

    /// <inheritdoc />
    public TextRecognitionTextMetrics Measure(string text, double fontSize)
    {
        if (string.IsNullOrEmpty(text) || !(fontSize > 0))
        {
            return TextRecognitionTextMetrics.Empty;
        }

        var key = (text, fontSize, Dpi);
        lock (s_gate)
        {
            if (s_cache.TryGetValue(key, out var cached))
            {
                return cached;
            }
        }

        var metrics = MeasureCore(text, fontSize, Dpi);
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

    /// <summary>文字列を 1 行で組んだレイアウトを作る（描画と実測で同じものを使う）。</summary>
    /// <param name="text">組む文字列。</param>
    /// <param name="fontSize">文字の大きさ（DIP）。</param>
    /// <param name="dpi">DPI。</param>
    /// <returns>レイアウト。</returns>
    internal static ITextLayout CreateLayout(string text, double fontSize, uint dpi)
    {
        var request = new TextLayoutRequest
        {
            Text = text.AsMemory(),
            Dpi = dpi,
            DefaultStyle = new TextRunStyle
            {
                FontFamily = FontFamilyName,
                FontSize = fontSize,
                Weight = FontWeight.Normal,
            },
        };

        return Application.DefaultGraphicsFactory.TextEngine.CreateLayout(request);
    }

    /// <summary>文字列を 1 行で組んだときの実寸と文字の境界の位置を測る。</summary>
    /// <param name="text">測る文字列。</param>
    /// <param name="fontSize">文字の大きさ（DIP）。</param>
    /// <param name="dpi">DPI。</param>
    /// <returns>実寸と文字の境界の位置。</returns>
    private static TextRecognitionTextMetrics MeasureCore(string text, double fontSize, uint dpi)
    {
        var layout = CreateLayout(text, fontSize, dpi);
        var offsets = ImmutableArray.CreateBuilder<double>(text.Length + 1);
        for (var i = 0; i <= text.Length; i++)
        {
            offsets.Add(layout.GetCaretBounds(new CharacterHit(i, 0)).X);
        }

        return new TextRecognitionTextMetrics(
            new EsSize(layout.MeasuredSize.Width, layout.MeasuredSize.Height),
            offsets.ToImmutable());
    }
}
