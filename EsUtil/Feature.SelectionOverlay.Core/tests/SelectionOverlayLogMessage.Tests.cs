using EsUtil.Feature.SelectionOverlay.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EsUtil.Feature.SelectionOverlay.Tests;

/// <summary><see cref="SelectionOverlayLogMessage"/> の LoggerMessage 生成コード（IsEnabled 両パス）を検証するテスト。</summary>
public class SelectionOverlayLogMessageTests
{
    /// <summary>実ロガー設定時にモードの変更が出力されることを検証する。</summary>
    [Fact]
    internal void 実ロガー設定時にモード変更を記録する()
    {
        var logger = new RecordingLogger();

        logger.LogModeChanged(nameof(SelectionOverlayMode.Crop));

        Assert.Equal("[SelectionOverlay] Mode: Crop", Assert.Single(logger.Messages));
        Assert.Equal([LogLevel.Debug], logger.Levels);
    }

    /// <summary>無効ロガーでも安全に実行されることを検証する。</summary>
    [Fact]
    internal void 無効ロガーでも安全に実行される()
        => NullLogger.Instance.LogModeChanged(nameof(SelectionOverlayMode.AreaSelect));

    /// <summary>接頭辞を設定すると出力の先頭が変わり、null で既定値へ戻ることを検証する。</summary>
    [Fact]
    internal void 接頭辞を設定できる()
    {
        var logger = new RecordingLogger();
        try
        {
            SelectionOverlayLogMessage.SetPrefix("[Custom]");
            logger.LogModeChanged(nameof(SelectionOverlayMode.WindowSelect));
            Assert.Equal("[Custom] Mode: WindowSelect", Assert.Single(logger.Messages));

            SelectionOverlayLogMessage.SetPrefix(null);
            Assert.Equal(SelectionOverlayLogMessage.DefaultPrefix, SelectionOverlayLogMessage.Prefix);
        }
        finally
        {
            SelectionOverlayLogMessage.SetPrefix(null);
        }
    }
}
