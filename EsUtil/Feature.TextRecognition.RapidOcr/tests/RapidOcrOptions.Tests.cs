using Xunit;

namespace EsUtil.Feature.TextRecognition.RapidOcr.Tests;

/// <summary><see cref="RapidOcrOptions"/> の検証。</summary>
public sealed class RapidOcrOptionsTests
{
    /// <summary>値を安全域へ補正することを確認する。</summary>
    [Fact]
    internal void Normalize_clamps_values()
    {
        var normalized = (RapidOcrOptions.Default with
        {
            DetectionThreshold = 5,
            UnclipRatio = 0,
            RecognitionHeight = 0,
            MaxRecognitionWidth = 0,
            MinimumTextScore = -1,
            MinimumLineHeight = 0,
            DetectionInputLimit = 0,
        }).Normalize();

        Assert.Equal(0.95, normalized.DetectionThreshold, 3);
        Assert.Equal(1.0, normalized.UnclipRatio, 3);
        Assert.Equal(16, normalized.RecognitionHeight);
        Assert.Equal(64, normalized.MaxRecognitionWidth);
        Assert.Equal(0, normalized.MinimumTextScore, 3);
        Assert.Equal(1, normalized.MinimumLineHeight);
        Assert.Equal(32, normalized.DetectionInputLimit);
    }

    /// <summary>空のフォルダーは既定へ戻すことを確認する。</summary>
    [Fact]
    internal void Normalize_restores_empty_directory()
    {
        var normalized = (RapidOcrOptions.Default with { ModelDirectory = " " }).Normalize();

        Assert.Contains("rapidocr", normalized.ModelDirectory, StringComparison.Ordinal);
    }
}