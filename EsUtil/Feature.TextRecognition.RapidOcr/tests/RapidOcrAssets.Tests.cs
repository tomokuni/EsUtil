using Xunit;

namespace EsUtil.Feature.TextRecognition.RapidOcr.Tests;

/// <summary><see cref="RapidOcrAssets"/> の検証（取得を伴わない範囲）。</summary>
public sealed class RapidOcrAssetsTests
{
    /// <summary>モデルが無い場合は不足として扱い、置き場所を返すことを確認する。</summary>
    [Fact]
    internal void GetStatus_reports_missing_models()
    {
        var directory = Path.Combine(Path.GetTempPath(), "rapidocr-assets-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var options = new RapidOcrOptions { ModelDirectory = directory }.Normalize();
            var status = RapidOcrAssets.GetStatus(options);

            Assert.False(status.ModelsAvailable);
            Assert.Equal(directory, status.ModelDirectory);
            Assert.Equal(Path.Combine(directory, "runtime"), status.RuntimeDirectory);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>モデルが揃っていれば取得を行わないことを確認する。</summary>
    /// <remarks>ネイティブ DLL は配布物（テストの出力）に含まれるため、通信は発生しない。</remarks>
    [Fact]
    internal async Task Download_is_noop_when_models_exist()
    {
        var directory = Path.Combine(Path.GetTempPath(), "rapidocr-ready-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var files = RapidOcrModelFiles.FromDirectory(directory);
            await File.WriteAllBytesAsync(files.DetectionModel, [1], TestContext.Current.CancellationToken);
            await File.WriteAllBytesAsync(files.RecognitionModel, [2], TestContext.Current.CancellationToken);
            await File.WriteAllBytesAsync(files.Dictionary, [3], TestContext.Current.CancellationToken);

            var options = new RapidOcrOptions { ModelDirectory = directory }.Normalize();
            var status = await RapidOcrAssets.DownloadAsync(options, cancellationToken: TestContext.Current.CancellationToken);

            Assert.True(status.ModelsAvailable);
            Assert.Equal(directory, status.ModelDirectory);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>取得した DLL が無い場合は読み込みを試みないことを確認する。</summary>
    [Fact]
    internal void LoadNativeRuntime_ignores_missing_file()
    {
        var directory = Path.Combine(Path.GetTempPath(), "rapidocr-runtime-" + Guid.NewGuid().ToString("N"));
        var options = new RapidOcrOptions
        {
            ModelDirectory = directory,
            RuntimeDirectory = Path.Combine(directory, "runtime"),
        }.Normalize();

        RapidOcrAssets.LoadNativeRuntime(options);

        Assert.False(File.Exists(Path.Combine(options.RuntimeDirectory, "onnxruntime.dll")));
    }
}
