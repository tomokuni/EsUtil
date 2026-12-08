using EsUtil.Platform.Core;

namespace EsUtil.Feature.TextRecognition.OneOcr;

/// <summary>Snipping Tool の DLL を読み込める置き場所へ用意する。</summary>
/// <remarks>
/// <b>DLL は WindowsApps から直接読み込めない</b>（実測 2026-12-01: <c>NativeLibrary.Load</c> が
/// <c>E_ACCESSDENIED</c> で失敗する。 Snipping Tool のフォルダーは読み取りはできるが、実行の読み込みは拒否される）。<br/>
/// <b>コピーするのは DLL だけ</b>である: モデル（<c>oneocr.onemodel</c>）は読み取れるため、Snipping Tool の
/// インストール先のファイルをそのまま参照する（58 MB を複製しない）。<br/>
/// <b>版ごとに 1 回だけコピーする</b>: 置き場所は <c>%LOCALAPPDATA%\EsUtil\ocr\oneocr\&lt;パッケージのフォルダー名&gt;</c> で、
/// 版が変わると別のフォルダーになる（古い版のファイルは残るが、次回の起動で使われない）。<br/>
/// <b>失敗は例外にしない</b>: コピーできない環境は <see langword="null"/> を返す（利用できないものとして扱う）。
/// </remarks>
public static class OneOcrRuntime
{
    /// <summary>用意した DLL の置き場所を取得する（<paramref name="source"/> から解決する）。</summary>
    /// <param name="source">Snipping Tool のインストール先のファイル。</param>
    /// <param name="cacheRoot">DLL を置くフォルダーの親。 null の場合は <c>%LOCALAPPDATA%\EsUtil\ocr\oneocr</c>。</param>
    /// <returns>読み込める DLL とモデルの置き場所。 用意できない場合は <see langword="null"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> が null の場合。</exception>
    public static OneOcrFiles? Prepare(OneOcrFiles source, string? cacheRoot = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (!source.Exists())
        {
            return null;
        }

        var root = cacheRoot ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "EsUtil",
            "ocr",
            "oneocr");
        var version = ResolveVersionName(source.Directory);
        var directory = Path.Combine(root, version);
        var destination = OneOcrFiles.FromDirectory(directory);

        try
        {
            Directory.CreateDirectory(directory);
            EnsureCopy(source.Library, destination.Library);
            EnsureCopy(source.Runtime, destination.Runtime);

            // モデルは Snipping Tool のインストール先のまま参照する（読み取りだけなので複製しない）
            return destination with { Model = source.Model };
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 書き込めない環境（記憶域の制限・権限）では OneOCR を使わない
            return null;
        }
    }

    /// <summary>コピー先へファイルを用意する（同じ大きさなら既にあるものを使う）。</summary>
    /// <param name="sourcePath">コピー元。</param>
    /// <param name="destinationPath">コピー先。</param>
    private static void EnsureCopy(string sourcePath, string destinationPath)
    {
        var sourceLength = new FileInfo(sourcePath).Length;
        var destination = new FileInfo(destinationPath);
        if (destination.Exists && destination.Length == sourceLength)
        {
            return;
        }

        File.Copy(sourcePath, destinationPath, overwrite: true);
    }

    /// <summary>版を表すフォルダー名を求める。</summary>
    /// <param name="directory">Snipping Tool のフォルダー。</param>
    /// <returns>版を表す名前（パッケージのフォルダー名。 取得できない場合は <c>default</c>）。</returns>
    private static string ResolveVersionName(string directory)
    {
        var parent = Path.GetFileName(Path.GetDirectoryName(directory));
        if (string.IsNullOrWhiteSpace(parent))
        {
            return "default";
        }

        var invalid = Path.GetInvalidFileNameChars();
        return parent.IndexOfAny(invalid) < 0 ? parent : "default";
    }
}
