using Xunit;

namespace EsUtil.Feature.TextRecognition.OneOcr.Tests;

/// <summary><see cref="OneOcrFiles"/> の検証。</summary>
public sealed class OneOcrFilesTests
{
    /// <summary>フォルダーからファイルのパスを組み立てることを確認する。</summary>
    [Fact]
    internal void FromDirectory_builds_paths()
    {
        var files = OneOcrFiles.FromDirectory(@"C:\ScreenSketch\SnippingTool");

        Assert.Equal(@"C:\ScreenSketch\SnippingTool", files.Directory);
        Assert.Equal(@"C:\ScreenSketch\SnippingTool\oneocr.dll", files.Library);
        Assert.Equal(@"C:\ScreenSketch\SnippingTool\onnxruntime.dll", files.Runtime);
        Assert.Equal(@"C:\ScreenSketch\SnippingTool\oneocr.onemodel", files.Model);
    }

    /// <summary>ファイルが揃っていない場合は存在しないと判定することを確認する。</summary>
    [Fact]
    internal void Exists_is_false_without_files()
    {
        var directory = Path.Combine(Path.GetTempPath(), "oneocr-empty-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            Assert.False(OneOcrFiles.FromDirectory(directory).Exists());
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>必要な 3 ファイルが揃っている場合は存在すると判定することを確認する。</summary>
    [Fact]
    internal void Exists_is_true_with_all_files()
    {
        var directory = Path.Combine(Path.GetTempPath(), "oneocr-files-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var files = OneOcrFiles.FromDirectory(directory);
            File.WriteAllBytes(files.Library, []);
            File.WriteAllBytes(files.Runtime, []);
            File.WriteAllBytes(files.Model, []);

            Assert.True(files.Exists());
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
