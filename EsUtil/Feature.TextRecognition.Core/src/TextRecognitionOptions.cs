namespace EsUtil.Feature.TextRecognition;

/// <summary>文字認識の調整値（開発者が部品へ渡す不変の値）。</summary>
/// <remarks>
/// <b>利用者が決める設定ではない</b>（設定画面の項目と 1 対 1 にならない）。 値は PowerToys の Text Extractor と
/// 同じ既定にしてある（小さい文字の認識率を上げる拡大・最小寸法の埋め）。<br/>
/// <b>失敗したときに緩めるための値を持つ</b>: 値を変えれば同じ手順で別の結果になる（手順は <see cref="TextRecognitionCore"/> が単一所有する）。
/// </remarks>
public sealed record TextRecognitionOptions
{
    /// <summary>優先する言語タグの既定値（日本語 → 英語の順）。</summary>
    private static readonly string[] s_defaultLanguageTags = ["ja", "en"];

    /// <summary>優先する言語タグの並びを取得する。</summary>
    /// <value>先頭ほど優先される。 一致する言語が無い場合は取得できた先頭の言語を使う。</value>
    public IReadOnlyList<string> PreferredLanguageTags { get; init; } = s_defaultLanguageTags;

    /// <summary>小さい文字のための拡大率を取得する。</summary>
    /// <value>既定は <c>1.5</c>。 1 以下にすると拡大しない。</value>
    /// <remarks>
    /// <b>画面上の小さいフォントの認識率に最も効く</b>（PowerToys と同じ値）。 長辺の上限に収まる場合だけ拡大する。<br/>
    /// 位置は拡大率で割って元画像の座標へ戻す。
    /// </remarks>
    public double EnhancedScale { get; init; } = 1.5;

    /// <summary>拡大したあとの輪郭の強調の強さを取得する。</summary>
    /// <value>既定は <c>0</c>（強調しない）。 0〜2 で、1 は輪郭の差を 2 倍にする。</value>
    /// <remarks>
    /// <b>拡大でぼけた細い線を戻す</b>（3×3 の平均との差を足すアンシャープ マスク）。 実測では Windows の OCR が
    /// 小さい文字で大きく改善し（13 ピクセルの文字で 76.5% → 82.6%）、OneOCR と RapidOCR は変わらなかったため、
    /// <b>エンジンごとの既定は <c>IOcrEngine.PreferredSharpenAmount</c> が決める</b>（本値はその既定が無いときの値）。
    /// 拡大しない場合（倍率が 1）は適用しない。
    /// </remarks>
    public double SharpenAmount { get; init; }

    /// <summary>認識へ渡す画像の最小の辺の長さ（ピクセル）を取得する。</summary>
    /// <value>既定は <c>64</c>。</value>
    /// <remarks>これ未満の辺は余白で埋める（極端に小さい画像はエンジンの精度が落ちるため）。</remarks>
    public int MinimumDimension { get; init; } = 64;

    /// <summary>最小寸法へ埋めるときの余白（ピクセル）を取得する。</summary>
    /// <value>既定は <c>8</c>。</value>
    public int Padding { get; init; } = 8;

    /// <summary>表として組み立てるときに列とみなす隙間の倍率を取得する。</summary>
    /// <value>既定は <c>1.0</c>（文字の高さの 1 倍を超える隙間で列を分ける）。</value>
    public double TableColumnGapRatio { get; init; } = 1.0;

    /// <summary>既定の調整値を取得する。</summary>
    public static TextRecognitionOptions Default { get; } = new();

    /// <summary>値を安全域へ補正した調整値を取得する。</summary>
    /// <returns>拡大率・最小寸法・余白・列の隙間を安全域へ収めた調整値。</returns>
    public TextRecognitionOptions Normalize() => this with
    {
        EnhancedScale = double.IsFinite(EnhancedScale) ? Math.Clamp(EnhancedScale, 1, 4) : 1.5,
        SharpenAmount = double.IsFinite(SharpenAmount) ? Math.Clamp(SharpenAmount, 0, 2) : 0,
        MinimumDimension = Math.Clamp(MinimumDimension, 0, 4096),
        Padding = Math.Clamp(Padding, 0, 256),
        TableColumnGapRatio = double.IsFinite(TableColumnGapRatio) ? Math.Clamp(TableColumnGapRatio, 0.1, 8) : 1.0,
    };
}