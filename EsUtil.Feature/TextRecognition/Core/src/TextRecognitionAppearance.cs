using DrawingColor = System.Drawing.Color;

namespace EsUtil.Feature.TextRecognition;

/// <summary>文字認識の重ね表示の外観（認識ハイライト・選択ハイライト・文字・枠線・余白・角丸）。</summary>
/// <remarks>
/// <b>画像の上へ重ねる装飾であるため明暗で変えない</b>（下の画像が何でも読める必要がある。
/// テーマ非依存の固定色を使う）。<br/>
/// <b>不透明度は色のアルファに統合する</b>（別の不透明度の項目を持たない）。<br/>
/// <b>画像の位置以外を覆う色は持たない</b>（全面を半透明で覆うと画像が灰色になる。 行の下地だけを塗る）。
/// </remarks>
/// <param name="HighlightColor">認識した行を角丸矩形でハイライトする色（不透明度を含む）。</param>
/// <param name="TextColor">重ねて描く文字の色（不透明度を含む）。</param>
/// <param name="BorderColor">行を囲む枠線の色（不透明度を含む）。</param>
/// <param name="BorderThickness">枠線の太さ（DIP）。 0 の場合は描かない。</param>
/// <param name="HighlightPadding">ハイライト矩形を囲む余白（元画像ピクセル）。</param>
/// <param name="HighlightCornerRadius">ハイライト矩形の角丸半径（DIP）。</param>
public sealed record TextRecognitionAppearance(
    DrawingColor HighlightColor,
    DrawingColor TextColor,
    DrawingColor BorderColor,
    double BorderThickness,
    double HighlightPadding,
    double HighlightCornerRadius)
{
    /// <summary>枠線の太さの下限（DIP）。</summary>
    private const double MinBorderThickness = 0;

    /// <summary>枠線の太さの上限（DIP）。</summary>
    private const double MaxBorderThickness = 8;

    /// <summary>行の領域の余白の上限（元画像ピクセル）。</summary>
    private const double MaxLinePadding = 24;

    /// <summary>ハイライトの角丸半径の上限（DIP）。</summary>
    private const double MaxHighlightCornerRadius = 32;

    /// <summary>選択ハイライトの色を取得する。</summary>
    /// <value>アルファを含む色。 既定は薄い紫（<c>#993399FF</c>）。</value>
    public DrawingColor SelectionColor { get; init; }
        = DrawingColor.FromArgb(153, 51, 153, 255);

    /// <summary>既定の外観を取得する。</summary>
    /// <value>白のハイライト・薄い紫の選択・濃い灰色の文字・枠線なし・余白 2 ピクセル・角丸 4 DIP。</value>
    public static TextRecognitionAppearance Default { get; } = new(
        DrawingColor.FromArgb(255, 255, 255, 255),
        DrawingColor.FromArgb(255, 31, 31, 31),
        DrawingColor.FromArgb(255, 15, 108, 189),
        0,
        2,
        4);

    /// <summary>安全域へ補正した外観を取得する。</summary>
    /// <returns>枠線の太さ・余白・角丸を安全域へ補正した外観。</returns>
    public TextRecognitionAppearance Normalize() => this with
    {
        BorderThickness = Math.Clamp(BorderThickness, MinBorderThickness, MaxBorderThickness),
        HighlightPadding = Math.Clamp(HighlightPadding, 0, MaxLinePadding),
        HighlightCornerRadius = Math.Clamp(HighlightCornerRadius, 0, MaxHighlightCornerRadius),
    };
}
