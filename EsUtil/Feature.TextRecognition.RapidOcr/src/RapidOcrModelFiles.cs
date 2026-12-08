namespace EsUtil.Feature.TextRecognition.RapidOcr;

/// <summary>RapidOCR のモデルと辞書の置き場所と、その存在を表す。</summary>
/// <param name="Directory">モデルを置くフォルダー（絶対パス）。</param>
/// <param name="DetectionModel">文字を検出するモデルのパス。</param>
/// <param name="RecognitionModel">文字を認識するモデルのパス。</param>
/// <param name="Dictionary">認識の辞書（1 行 1 文字）のパス。</param>
/// <remarks>
/// <b>モデルは同梱しない</b>: 配布物へ含めるかはホストが決める（本クラスは置き場所の規則だけを持つ）。
/// ファイル名は RapidOCR の配布物と同じにしてある（差し替えはファイルを置き換えるだけで済む）。
/// </remarks>
public sealed record RapidOcrModelFiles(
    string Directory,
    string DetectionModel,
    string RecognitionModel,
    string Dictionary)
{
    /// <summary>検出モデルのファイル名を取得する。</summary>
    public const string DetectionModelFileName = "ch_PP-OCRv5_det_mobile.onnx";

    /// <summary>認識モデルのファイル名を取得する。</summary>
    public const string RecognitionModelFileName = "ch_PP-OCRv5_rec_mobile.onnx";

    /// <summary>辞書のファイル名を取得する。</summary>
    public const string DictionaryFileName = "ppocrv5_dict.txt";

    /// <summary>フォルダーからモデルの置き場所を求める。</summary>
    /// <param name="modelDirectory">モデルを置くフォルダー。</param>
    /// <returns>モデルの置き場所（存在は確かめない）。</returns>
    /// <exception cref="ArgumentException"><paramref name="modelDirectory"/> が空白の場合。</exception>
    public static RapidOcrModelFiles FromDirectory(string modelDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modelDirectory);

        return new RapidOcrModelFiles(
            modelDirectory,
            Path.Combine(modelDirectory, DetectionModelFileName),
            Path.Combine(modelDirectory, RecognitionModelFileName),
            Path.Combine(modelDirectory, DictionaryFileName));
    }

    /// <summary>モデルと辞書がすべて揃っているかを返す。</summary>
    /// <returns>揃っている場合は <see langword="true"/>。</returns>
    public bool Exists()
        => File.Exists(DetectionModel) && File.Exists(RecognitionModel) && File.Exists(Dictionary);
}