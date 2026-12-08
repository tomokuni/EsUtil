namespace EsUtil.Feature.TextRecognition.OneOcr;

/// <summary>OneOCR のネイティブ ライブラリとモデルの置き場所を表す。</summary>
/// <param name="Directory">ファイルを置くフォルダー（絶対パス）。</param>
/// <param name="Library">ネイティブ ライブラリ（<c>oneocr.dll</c>）のパス。</param>
/// <param name="Runtime">推論のランタイム（<c>onnxruntime.dll</c>）のパス。</param>
/// <param name="Model">モデル（<c>oneocr.onemodel</c>）のパス。</param>
/// <remarks>
/// <b>コピーしない</b>: Snipping Tool（<c>Microsoft.ScreenSketch</c>）のインストール先にあるファイルを
/// そのまま参照する（読み取りのみ。 アプリのフォルダーへ複製しない）。<br/>
/// <b>ファイル名は単一所有</b>である（Snipping Tool の更新で名前が変わったら本クラスだけを直す）。
/// </remarks>
public sealed record OneOcrFiles(string Directory, string Library, string Runtime, string Model)
{
    /// <summary>ネイティブ ライブラリのファイル名を取得する。</summary>
    public const string LibraryFileName = "oneocr.dll";

    /// <summary>推論のランタイムのファイル名を取得する。</summary>
    public const string RuntimeFileName = "onnxruntime.dll";

    /// <summary>モデルのファイル名を取得する。</summary>
    public const string ModelFileName = "oneocr.onemodel";

    /// <summary>Snipping Tool のインストール先の中でファイルを置くフォルダーの名前を取得する。</summary>
    /// <value><c>SnippingTool</c>（<c>Microsoft.ScreenSketch</c> のインストール先からの相対パス）。</value>
    public const string FolderName = "SnippingTool";

    /// <summary>フォルダーから置き場所を求める（存在は確かめない）。</summary>
    /// <param name="directory">ファイルを置くフォルダー。</param>
    /// <returns>置き場所。</returns>
    /// <exception cref="ArgumentException"><paramref name="directory"/> が空白の場合。</exception>
    public static OneOcrFiles FromDirectory(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);

        return new OneOcrFiles(
            directory,
            Path.Combine(directory, LibraryFileName),
            Path.Combine(directory, RuntimeFileName),
            Path.Combine(directory, ModelFileName));
    }

    /// <summary>必要なファイルがすべて揃っているかを返す。</summary>
    /// <returns>揃っている場合は <see langword="true"/>。</returns>
    public bool Exists()
        => File.Exists(Library) && File.Exists(Runtime) && File.Exists(Model);
}
