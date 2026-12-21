using EsUtil.Feature.AreaSelector.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EsUtil.Feature.AreaSelector.Tests;

/// <summary><see cref="AreaSelectorLogMessage"/> の LoggerMessage 生成コード（IsEnabled 両パス）を検証するテスト。</summary>
public class AreaSelectorLogMessageTests
{
    /// <summary>実ロガー設定時にモードの変更が出力されることを検証する。</summary>
    [Fact]
    internal void 実ロガー設定時にモード変更を記録する()
    {
        var logger = new RecordingLogger();

        logger.LogModeChanged(nameof(AreaSelectorMode.Select));

        Assert.Equal("[AreaSelector] Mode: Select", Assert.Single(logger.Messages));
        Assert.Equal([LogLevel.Debug], logger.Levels);
    }

    /// <summary>無効ロガーでも安全に実行されることを検証する。</summary>
    [Fact]
    internal void 無効ロガーでも安全に実行される()
        => NullLogger.Instance.LogModeChanged(nameof(AreaSelectorMode.Highlight));

    /// <summary>接頭辞を設定すると出力の先頭が変わり、null で既定値へ戻ることを検証する。</summary>
    [Fact]
    internal void 接頭辞を設定できる()
    {
        var logger = new RecordingLogger();
        try
        {
            AreaSelectorLogMessage.SetPrefix("[Custom]");
            logger.LogModeChanged(nameof(AreaSelectorMode.Highlight));
            Assert.Equal("[Custom] Mode: Highlight", Assert.Single(logger.Messages));

            AreaSelectorLogMessage.SetPrefix(null);
            Assert.Equal(AreaSelectorLogMessage.DefaultPrefix, AreaSelectorLogMessage.Prefix);
        }
        finally
        {
            AreaSelectorLogMessage.SetPrefix(null);
        }
    }
}
