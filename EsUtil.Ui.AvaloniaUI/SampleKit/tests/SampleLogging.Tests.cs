using Microsoft.Extensions.Logging;
using Xunit;

namespace EsUtil.Ui.AvaloniaUI.SampleKit.Tests;

/// <summary><see cref="SampleLogging"/> のログ レベル切替を検証する。</summary>
public sealed class SampleLoggingTests
{
    private static readonly string[] s_levelChoices = ["Trace", "Debug", "Information", "Warning", "Error"];

    /// <summary>既定は Debug で、一覧は 5 レベルの順になることを確認する。</summary>
    [Fact]
    internal void MinimumLevel_defaults_to_debug()
    {
        using var logging = new SampleLogging();

        Assert.Equal(LogLevel.Debug, logging.MinimumLevel);
        Assert.Equal(s_levelChoices, SampleLogging.LevelChoices);
    }

    /// <summary>一覧の添字が Microsoft.Extensions.Logging のレベルへ変換されることを確認する。</summary>
    [Theory]
    [InlineData(0, LogLevel.Trace)]
    [InlineData(1, LogLevel.Debug)]
    [InlineData(2, LogLevel.Information)]
    [InlineData(3, LogLevel.Warning)]
    [InlineData(4, LogLevel.Error)]
    internal void SetMinimumLevel_maps_index(int index, LogLevel level)
    {
        using var logging = new SampleLogging();

        logging.SetMinimumLevel(index);

        Assert.Equal(level, logging.MinimumLevel);
    }

    /// <summary>一覧の範囲外は黙って Errorへ写さず、例外で伝えることを確認する。</summary>
    [Theory]
    [InlineData(-1)]
    [InlineData(5)]
    internal void SetMinimumLevel_rejects_out_of_range_index(int index)
    {
        using var logging = new SampleLogging();

        Assert.Throws<ArgumentOutOfRangeException>(() => logging.SetMinimumLevel(index));
    }

    /// <summary>一覧にないレベルは設定を受け付けず、例外で伝えることを確認する。</summary>
    [Theory]
    [InlineData(LogLevel.None)]
    [InlineData(LogLevel.Critical)]
    internal void MinimumLevel_rejects_unlisted_level(LogLevel level)
    {
        using var logging = new SampleLogging();

        Assert.Throws<ArgumentOutOfRangeException>(() => logging.MinimumLevel = level);
    }

    /// <summary>最低レベルを Warning にすると低いレベルだけがバッファへ届かないことを確認する。</summary>
    [Fact]
    internal void MinimumLevel_filters_output()
    {
        using var logging = new SampleLogging();
        logging.MinimumLevel = LogLevel.Warning;

        logging.Logger.LogTrace("trace-marker");
        logging.Logger.LogDebug("debug-marker");
        logging.Logger.LogInformation("information-marker");
        logging.Logger.LogWarning("warning-marker");
        logging.Logger.LogError("error-marker");

        var lines = new List<string>();
        _ = logging.Buffer.Drain(lines);

        Assert.DoesNotContain(lines, line => line.Contains("trace-marker", StringComparison.Ordinal));
        Assert.DoesNotContain(lines, line => line.Contains("debug-marker", StringComparison.Ordinal));
        Assert.DoesNotContain(lines, line => line.Contains("information-marker", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Contains("warning-marker", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Contains("error-marker", StringComparison.Ordinal));
    }

    /// <summary>診断中だけ詳細レベルへ下げ、終わったら通常レベルへ戻せることを確認する。</summary>
    [Fact]
    internal void MinimumLevel_can_be_raised_and_lowered_during_runtime()
    {
        using var logging = new SampleLogging();

        logging.MinimumLevel = LogLevel.Warning;
        logging.Logger.LogDebug("warning-mode-hidden");
        logging.MinimumLevel = LogLevel.Trace;
        logging.Logger.LogTrace("diagnostic-visible");
        logging.MinimumLevel = LogLevel.Warning;
        logging.Logger.LogTrace("restored-hidden");
        logging.Logger.LogWarning("restored-visible");

        var lines = new List<string>();
        _ = logging.Buffer.Drain(lines);

        Assert.DoesNotContain(lines, line => line.Contains("warning-mode-hidden", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Contains("diagnostic-visible", StringComparison.Ordinal));
        Assert.DoesNotContain(lines, line => line.Contains("restored-hidden", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Contains("restored-visible", StringComparison.Ordinal));
        Assert.Equal(LogLevel.Warning, logging.MinimumLevel);
    }
}
