using System.Collections.Immutable;
using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.TextRecognition;

/// <summary>文字認識の重ね表示の描画計画（フレーム 1 枚分）。</summary>
/// <remarks>
/// <b>矩形は表示座標（DIP）</b>である（画像の表示矩形から解決済み）。 UI は自前の描画 API で矩形を塗り・描くだけにする。<br/>
/// <b>マスクは「文字の位置を除いた領域」の一覧</b>である（穴あきの図形を持たない。 4 つの UI で同じ見た目にする）。<br/>
/// <b>文字はマスクの穴の内側へ描く</b>（Snipping Tool と同じく、認識した文字を画像の上の同じ位置へ重ねる）。<br/>
/// <b>選択は文字の下へ描く</b>（<see cref="SelectionRects"/> を文字より先に塗る）。
/// </remarks>
/// <param name="MaskRects">文字の位置以外を覆う矩形（表示座標）。</param>
/// <param name="Lines">行の位置と描く文字（表示座標）。 穴の位置でもある。</param>
/// <param name="SelectionRects">選択した文字を覆う矩形（表示座標）。 選択が無い場合は空。</param>
/// <param name="BorderThickness">枠線の太さ（DIP）。 0 の場合は描かない。</param>
public sealed record TextRecognitionDrawPlan(
    ImmutableArray<EsRect> MaskRects,
    ImmutableArray<TextRecognitionDrawLine> Lines,
    ImmutableArray<EsRect> SelectionRects,
    double BorderThickness)
{
    /// <summary>何も描かない計画を取得する。</summary>
    public static TextRecognitionDrawPlan Empty { get; } = new([], [], [], 0);
}