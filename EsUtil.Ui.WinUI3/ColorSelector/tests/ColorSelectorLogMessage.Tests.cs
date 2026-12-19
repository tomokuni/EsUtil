using EsUtil.Ui.WinUI3.ColorSelector.Logging;
using Microsoft.Extensions.Logging;
using Xunit;

namespace EsUtil.Ui.WinUI3.ColorSelector.Tests;

/// <summary><see cref="ColorSelectorLogMessage"/> の定義（接頭辞・レベル・書式）のテスト。</summary>
[Collection(ColorSelectorLogPrefix.Name)]
public class ColorSelectorLogMessageTests
{
    [Fact]
    internal void 既定の接頭辞はColorSelectorである()
        => Assert.Equal("[ColorSelector]", ColorSelectorLogMessage.DefaultPrefix);

    [Fact]
    internal void 同じ値では出力しない()
    {
        var logger = new RecordingLogger();

        logger.LogSettingChanged("SelectedColor", "#FFFFFFFF", "#FFFFFFFF");

        Assert.Empty(logger.Messages);
    }

    [Fact]
    internal void 変更はDebugレベルで出力する()
    {
        var logger = new RecordingLogger();

        logger.LogSettingChanged("SelectedColor", "#FFFFFFFF", "#FF008000");

        Assert.Single(logger.Messages);
        Assert.Equal(LogLevel.Information, logger.Levels[0]);
        Assert.Contains("#FFFFFFFF", logger.Messages[0], StringComparison.Ordinal);
        Assert.Contains("#FF008000", logger.Messages[0], StringComparison.Ordinal);
    }

    /// <summary>文字の計測を近似へ切り替えたことが Warning として書式どおりに記録されることを検証する。</summary>
    [Fact]
    internal void LogMeasureFallback_近似へ切り替えたことを警告として記録する()
    {
        var logger = new RecordingLogger();

        try
        {
            ColorSelectorLogMessage.Prefix = "[Test]";
            logger.LogMeasureFallback(new InvalidOperationException("失敗"), 3);
        }
        finally
        {
            ColorSelectorLogMessage.Prefix = ColorSelectorLogMessage.DefaultPrefix;
        }

        Assert.Equal("[Test] 文字の実寸を測れませんでした: 文字数=3 近似値を使います", Assert.Single(logger.Messages));
        Assert.Equal(LogLevel.Warning, Assert.Single(logger.Levels));
    }
}
