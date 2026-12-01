using DrawingColor = System.Drawing.Color;

namespace EsUtil.Feature.TextRecognition;

/// <summary>文字認識の重ね表示の外観（マスク・文字・選択・枠線・余白）。</summary>
/// <remarks>
/// <b>画像の上へ重ねる装飾であるため明暗で変えない</b>（下の画像が何でも読める必要がある。
/// テーマ非依存の固定色を使う）。<br/>
/// <b>不透明度は色のアルファに統合する</b>（別の不透明度の項目を持たない）。
/// </remarks>
/// <param name="MaskColor">文字の位置以外を覆う色（不透明度を含む。 既定は白の 70%）。</param>
/// <param name="LineBackgroundColor">文字を描く行の下地の色（不透明度を含む）。</param>
/// <param name="TextColor">重ねて描く文字の色（不透明度を含む）。</param>
/// <param name="SelectionColor">選択した文字を覆う色（不透明度を含む。 文字の下へ描く）。</param>
/// <param name="BorderColor">行を囲む枠線の色（不透明度を含む）。</param>
/// <param name="BorderThickness">枠線の太さ（DIP）。 0 の場合は描かない。</param>
/// <param name="LinePadding">行の領域を囲む余白（元画像ピクセル）。</param>
/// <param name="FontScale">行の高さに対する文字の大きさの比。</param>
public sealed record TextRecognitionAppearance(
    DrawingColor MaskColor,
    DrawingColor LineBackgroundColor,
    DrawingColor TextColor,
    DrawingColor SelectionColor,
    DrawingColor BorderColor,
    double BorderThickness,
    double LinePadding,
    double FontScale)
{
    /// <summary>枠線の太さの下限（DIP）。</summary>
    private const double MinBorderThickness = 0;

    /// <summary>枠線の太さの上限（DIP）。</summary>
    private const double MaxBorderThickness = 8;

    /// <summary>行の領域の余白の上限（元画像ピクセル）。</summary>
    private const double MaxLinePadding = 24;

    /// <summary>文字の大きさの比の下限。</summary>
    private const double MinFontScale = 0.3;

    /// <summary>文字の大きさの比の上限。</summary>
    private const double MaxFontScale = 1.2;

    /// <summary>既定の外観を取得する。</summary>
    /// <value>白 70% のマスク・白の行の下地・濃い灰色の文字・青 30% の選択・枠線なし・余白 2 ピクセル・文字の比 0.72。</value>
    public static TextRecognitionAppearance Default { get; } = new(
        DrawingColor.FromArgb(178, 255, 255, 255),
        DrawingColor.FromArgb(255, 255, 255, 255),
        DrawingColor.FromArgb(255, 31, 31, 31),
        DrawingColor.FromArgb(76, 15, 108, 189),
        DrawingColor.FromArgb(255, 15, 108, 189),
        0,
        2,
        0.72);

    /// <summary>安全域へ補正した外観を取得する。</summary>
    /// <returns>枠線の太さ・余白・文字の比を安全域へ補正した外観。</returns>
    public TextRecognitionAppearance Normalize() => this with
    {
        BorderThickness = Math.Clamp(BorderThickness, MinBorderThickness, MaxBorderThickness),
        LinePadding = Math.Clamp(LinePadding, 0, MaxLinePadding),
        FontScale = Math.Clamp(FontScale, MinFontScale, MaxFontScale),
    };
}