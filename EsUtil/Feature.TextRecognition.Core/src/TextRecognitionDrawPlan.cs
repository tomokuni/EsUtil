using System.Collections.Immutable;
using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.TextRecognition;

/// <summary>文字認識の重ね表示の描画計画（フレーム 1 枚分）。</summary>
/// <remarks>
/// <b>矩形は表示座標（DIP）</b>である（画像の表示矩形から解決済み）。 UI は自前の描画 API で矩形を塗り・描くだけにする。<br/>
/// <b>文字の位置以外は覆わない</b>: 画像の上へ重ねるのは角丸ハイライトと文字だけにする
/// （全面を半透明で覆うと画像が灰色になるため）。<br/>
/// <b>選択は文字の下へ描く</b>（<see cref="SelectionRects"/> を文字より先に塗る）。
/// </remarks>
/// <param name="Lines">行の位置と描く文字（表示座標）。</param>
/// <param name="SelectionRects">選択した文字を覆う矩形（表示座標）。 選択が無い場合は空。</param>
/// <param name="BorderThickness">枠線の太さ（DIP）。 0 の場合は描かない。</param>
public sealed record TextRecognitionDrawPlan(
    ImmutableArray<TextRecognitionDrawLine> Lines,
    ImmutableArray<EsRect> SelectionRects,
    double BorderThickness)
{
    /// <summary>何も描かない計画を取得する。</summary>
    public static TextRecognitionDrawPlan Empty { get; } = new([], [], 0);

    /// <summary>描画を行う順序付きの項目を解決する。</summary>
    /// <returns>行の下地 → 選択 → 枠線 → 文字の順の項目。</returns>
    public ImmutableArray<TextRecognitionDrawItem> DrawItems
        => ResolveDrawItems();

    /// <summary>描画を行う順序付きの項目を解決する。</summary>
    /// <returns>行の下地 → 選択 → 枠線 → 文字の順の項目。</returns>
    public ImmutableArray<TextRecognitionDrawItem> ResolveDrawItems()
    {
        if (Lines.IsDefaultOrEmpty)
        {
            return [];
        }

        var items = ImmutableArray.CreateBuilder<TextRecognitionDrawItem>();
        foreach (var line in Lines)
        {
            items.Add(new(TextRecognitionDrawItemKind.LineBackground, line.Bounds));
        }

        foreach (var rect in SelectionRects)
        {
            items.Add(new(TextRecognitionDrawItemKind.Selection, rect));
        }

        if (BorderThickness > 0)
        {
            foreach (var line in Lines)
            {
                items.Add(new(TextRecognitionDrawItemKind.Border, line.Bounds));
            }
        }

        foreach (var line in Lines)
        {
            if (string.IsNullOrEmpty(line.Text))
            {
                continue;
            }

            items.Add(new(
                TextRecognitionDrawItemKind.Text,
                line.Bounds,
                line.Text,
                line.FontSize,
                line.TextX,
                line.TextY));
        }

        return items.ToImmutable();
    }
}
