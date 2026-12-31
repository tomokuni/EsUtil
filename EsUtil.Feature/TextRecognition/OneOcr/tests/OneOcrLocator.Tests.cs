using Xunit;

namespace EsUtil.Feature.TextRecognition.OneOcr.Tests;

/// <summary><see cref="OneOcrLocator"/> の検証（フォルダー名からの版の取り出し）。</summary>
public sealed class OneOcrLocatorTests
{
    /// <summary>パッケージのフォルダー名から版を取り出すことを確認する。</summary>
    /// <param name="name">フォルダー名。</param>
    /// <param name="expected">期待する版（取り出せない場合は null）。</param>
    [Theory]
    [InlineData("Microsoft.ScreenSketch_11.2508.30.0_x64__8wekyb3d8bbwe", "11.2508.30.0")]
    [InlineData("Microsoft.ScreenSketch_11.2509.1.0_neutral_~_8wekyb3d8bbwe", "11.2509.1.0")]
    [InlineData("Microsoft.ScreenSketch_", null)]
    [InlineData("Microsoft.ScreenSketch_not-a-version_x64__8wekyb3d8bbwe", null)]
    [InlineData("other", null)]
    internal void ParseVersion_reads_version_from_folder_name(string name, string? expected)
    {
        var version = OneOcrLocator.ParseVersion(name);

        if (expected is null)
        {
            Assert.Null(version);
        }
        else
        {
            Assert.Equal(Version.Parse(expected), version);
        }
    }
}
