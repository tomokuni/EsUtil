namespace EsUtil.Feature.TextRecognition.RapidOcr;

/// <summary>RapidOCR の調整値（開発者が部品へ渡す不変の値）。</summary>
/// <remarks>
/// <b>利用者が決める設定ではない</b>。 既定は RapidOCR（PP-OCRv5）の推奨値に合わせてある。<br/>
/// <b>モデルは同梱しない</b>: <see cref="ModelDirectory"/> に置かれた ONNX と辞書を読む（配布物へ含めるかはホストが決める）。
/// </remarks>
public sealed record RapidOcrOptions
{
    /// <summary>モデルと辞書を置くフォルダーの既定の名前を取得する。</summary>
    /// <value>アプリのフォルダーからの相対パス（<c>models/rapidocr</c>）。</value>
    public const string DefaultModelDirectoryName = "models/rapidocr";

    /// <summary>モデルと辞書を置くフォルダーを取得する。</summary>
    /// <value>絶対パス。 既定はアプリのフォルダー配下の <see cref="DefaultModelDirectoryName"/>。</value>
    public string ModelDirectory { get; init; } =
        Path.Combine(AppContext.BaseDirectory, "models", "rapidocr");

    /// <summary>ONNX Runtime のネイティブ DLL を置くフォルダーを取得する。</summary>
    /// <value>絶対パス。 既定は <see cref="ModelDirectory"/> の下の <c>runtime</c>。</value>
    /// <remarks>
    /// <b>要求されたときに取得する</b>（<see cref="RapidOcrAssets.DownloadAsync"/>）。 空の場合は
    /// <see cref="ModelDirectory"/> から決める（<see cref="Normalize"/> が補う）。
    /// </remarks>
    public string RuntimeDirectory { get; init; } = string.Empty;

    /// <summary>検出へ渡す画像の長辺の上限（ピクセル）を取得する。</summary>
    /// <value>既定は <c>1280</c>。</value>
    /// <remarks>
    /// <b>大きい画像ほど効く</b>（実測 2026/12/02: 4K の画面で 960 は 88〜89%、1280 は 95%。 1080p と 1440p では
    /// 差なし）。 推論の時間は 4K で約 0.3 秒増える（0.86 秒 → 1.15 秒）。
    /// </remarks>
    public int DetectionInputLimit { get; init; } = 1280;

    /// <summary>文字らしさのしきい値を取得する。</summary>
    /// <value>既定は <c>0.3</c>（0〜1）。</value>
    public double DetectionThreshold { get; init; } = 0.3;

    /// <summary>検出した領域を広げる比率を取得する。</summary>
    /// <value>既定は <c>1.5</c>。</value>
    /// <remarks>
    /// 検出のモデルは文字の領域を縮めて返すため、面積と周長から広げて実際の文字の大きさへ戻す
    /// （PaddleOCR の <c>unclip_ratio</c> と同じ計算）。 狭いままだと端の文字が欠ける。
    /// </remarks>
    public double UnclipRatio { get; init; } = 1.5;

    /// <summary>認識へ渡す行の高さ（ピクセル）を取得する。</summary>
    /// <value>既定は <c>48</c>（PP-OCRv5 の入力の高さ）。</value>
    public int RecognitionHeight { get; init; } = 48;

    /// <summary>認識へ渡す行の幅の上限（ピクセル）を取得する。</summary>
    /// <value>既定は <c>1600</c>。</value>
    public int MaxRecognitionWidth { get; init; } = 1600;

    /// <summary>行として残す認識の確信度の下限を取得する。</summary>
    /// <value>既定は <c>0.5</c>（0〜1）。 これ未満の行は結果から除く。</value>
    public double MinimumTextScore { get; init; } = 0.5;

    /// <summary>行の最小の高さ（元画像ピクセル）を取得する。</summary>
    /// <value>既定は <c>3</c>。 これ未満の領域は文字として扱わない。</value>
    public int MinimumLineHeight { get; init; } = 3;

    /// <summary>既定の調整値を取得する。</summary>
    public static RapidOcrOptions Default { get; } = new();

    /// <summary>値を安全域へ補正した調整値を取得する。</summary>
    /// <returns>しきい値・倍率・寸法を安全域へ収めた調整値。</returns>
    public RapidOcrOptions Normalize()
    {
        static double ClampRatio(double value, double fallback, double min, double max)
            => double.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;

        return this with
        {
            ModelDirectory = string.IsNullOrWhiteSpace(ModelDirectory)
                ? Path.Combine(AppContext.BaseDirectory, "models", "rapidocr")
                : ModelDirectory,
            RuntimeDirectory = string.IsNullOrWhiteSpace(RuntimeDirectory)
                ? Path.Combine(
                    string.IsNullOrWhiteSpace(ModelDirectory)
                        ? Path.Combine(AppContext.BaseDirectory, "models", "rapidocr")
                        : ModelDirectory,
                    "runtime")
                : RuntimeDirectory,
            DetectionInputLimit = Math.Clamp(DetectionInputLimit, 32, 4096),
            DetectionThreshold = ClampRatio(DetectionThreshold, 0.3, 0.05, 0.95),
            UnclipRatio = ClampRatio(UnclipRatio, 1.5, 1.0, 3.0),
            RecognitionHeight = Math.Clamp(RecognitionHeight, 16, 128),
            MaxRecognitionWidth = Math.Clamp(MaxRecognitionWidth, 64, 8192),
            MinimumTextScore = ClampRatio(MinimumTextScore, 0.5, 0, 1),
            MinimumLineHeight = Math.Clamp(MinimumLineHeight, 1, 64),
        };
    }
}