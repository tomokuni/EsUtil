namespace EsUtil.Feature.TextRecognition.RapidOcr;

/// <summary>RapidOCR のモデルとネイティブ DLL が揃っているかを表す。</summary>
/// <param name="HasModels">モデルと辞書が揃っている場合に <see langword="true"/>。</param>
/// <param name="HasRuntime">ONNX Runtime のネイティブ DLL が見つかる場合に <see langword="true"/>。</param>
/// <param name="ModelDirectory">モデルを置くフォルダー。</param>
/// <param name="RuntimeDirectory">ネイティブ DLL を置くフォルダー。</param>
/// <remarks>
/// <b>配布物に含めない</b>ため、利用者の指示で取得する（<see cref="RapidOcrAssets.DownloadAsync"/>）。
/// 状態は取得の前後で変わるので、表示のたびに <see cref="RapidOcrAssets.GetStatus"/> を呼んで測り直す。
/// </remarks>
public sealed record RapidOcrAssetStatus(
    bool HasModels,
    bool HasRuntime,
    string ModelDirectory,
    string RuntimeDirectory)
{
    /// <summary>モデルと DLL の両方が揃っているかを取得する。</summary>
    public bool IsReady => HasModels && HasRuntime;

    /// <summary>取得が必要なものの数を取得する。</summary>
    /// <value>モデルが無ければ 3（検出・認識・辞書）、DLL が無ければ 1、揃っていれば 0。</value>
    public int MissingCount => (HasModels ? 0 : 3) + (HasRuntime ? 0 : 1);
}
