using Xunit;

namespace EsUtil.Feature.TextRecognition.OneOcr.Tests;

/// <summary><see cref="OneOcrRuntime"/> の検証（読み込める置き場所への DLL の用意）。</summary>
/// <remarks>
/// <b>DLL は WindowsApps から直接読み込めない</b>ため、コピーしてから読み込む。 ここでは実際の Snipping Tool を
/// 使わず、偽のファイルで「DLL だけをコピーし、モデルは元の場所を使う」ことを固定する。
/// </remarks>
public sealed class OneOcrRuntimeTests
{
    /// <summary>DLL だけをコピーし、モデルは元の場所を使うことを確認する。</summary>
    [Fact]
    internal void Prepare_copies_libraries_and_keeps_model()
    {
        using var workspace = new TempWorkspace();
        var source = workspace.CreateSource();

        var prepared = OneOcrRuntime.Prepare(source, workspace.CacheRoot);

        Assert.NotNull(prepared);
        Assert.NotEqual(source.Library, prepared.Library);
        Assert.Equal(source.Model, prepared.Model);
        Assert.True(File.Exists(prepared.Library));
        Assert.True(File.Exists(prepared.Runtime));
        Assert.Equal(new FileInfo(source.Library).Length, new FileInfo(prepared.Library).Length);
    }

    /// <summary>同じ大きさのファイルが既にある場合はコピーし直さないことを確認する。</summary>
    [Fact]
    internal void Prepare_reuses_files_with_same_length()
    {
        using var workspace = new TempWorkspace();
        var source = workspace.CreateSource();
        var first = OneOcrRuntime.Prepare(source, workspace.CacheRoot);
        Assert.NotNull(first);

        var stamp = File.GetLastWriteTimeUtc(first.Library);
        var second = OneOcrRuntime.Prepare(source, workspace.CacheRoot);

        Assert.NotNull(second);
        Assert.Equal(first.Library, second.Library);
        Assert.Equal(stamp, File.GetLastWriteTimeUtc(second.Library));
    }

    /// <summary>必要なファイルが揃っていない場合は用意しないことを確認する。</summary>
    [Fact]
    internal void Prepare_returns_null_without_files()
    {
        using var workspace = new TempWorkspace();
        var missing = OneOcrFiles.FromDirectory(Path.Combine(workspace.Root, "missing"));

        Assert.Null(OneOcrRuntime.Prepare(missing, workspace.CacheRoot));
    }

    /// <summary>試験用のフォルダーを作り、片付ける。</summary>
    private sealed class TempWorkspace : IDisposable
    {
        /// <summary>作業用のルート。</summary>
        public string Root { get; } = Path.Combine(
            Path.GetTempPath(),
            "oneocr-runtime-" + Guid.NewGuid().ToString("N"));

        /// <summary>DLL を置くフォルダーの親。</summary>
        public string CacheRoot => Path.Combine(Root, "cache");

        /// <summary>偽の Snipping Tool のファイルを作る。</summary>
        /// <returns>作ったファイルの置き場所。</returns>
        public OneOcrFiles CreateSource()
        {
            var directory = Path.Combine(Root, "Microsoft.ScreenSketch_1.0.0.0_x64__test", OneOcrFiles.FolderName);
            Directory.CreateDirectory(directory);
            var files = OneOcrFiles.FromDirectory(directory);
            File.WriteAllBytes(files.Library, [1, 2, 3]);
            File.WriteAllBytes(files.Runtime, [4, 5]);
            File.WriteAllBytes(files.Model, [6, 7, 8, 9]);
            return files;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, recursive: true);
            }
        }
    }
}
