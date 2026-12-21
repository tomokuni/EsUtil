using EsUtil.Ui.AvaloniaUI.AreaSelector.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EsUtil.Ui.AvaloniaUI.AreaSelector.Tests.Logging;

/// <summary><see cref="AreaSelectorLogMessage"/> の LoggerMessage 生成コード（IsEnabled 両パス）を検証するテスト。</summary>
public class AreaSelectorLogMessageTests
{
    /// <summary>実ロガー設定時に例外の記録が出力されることを検証する。</summary>
    [Fact]
    internal void 実ロガー設定時に例外を記録する()
    {
        var logger = new RecordingLogger();

        logger.LogOperationError(new InvalidOperationException("失敗"), "RequestConfirm");

        Assert.Equal("[AreaSelector] RequestConfirm で例外が発生", Assert.Single(logger.Messages));
        Assert.Equal([LogLevel.Error], logger.Levels);
    }

    /// <summary>無効ロガーでも安全に実行されることを検証する。</summary>
    [Fact]
    internal void 無効ロガーでも安全に実行される()
        => NullLogger.Instance.LogOperationError(new InvalidOperationException("失敗"), "RequestConfirm");

    /// <summary>接頭辞を設定すると出力の先頭が変わり、null で既定値へ戻ることを検証する。</summary>
    [Fact]
    internal void 接頭辞を設定できる()
    {
        var logger = new RecordingLogger();
        try
        {
            AreaSelectorLogMessage.SetPrefix("[Custom]");
            logger.LogOperationError(new InvalidOperationException("失敗"), "RequestCancel");
            Assert.Equal("[Custom] RequestCancel で例外が発生", Assert.Single(logger.Messages));

            AreaSelectorLogMessage.SetPrefix(null);
            Assert.Equal(AreaSelectorLogMessage.DefaultPrefix, AreaSelectorLogMessage.Prefix);
        }
        finally
        {
            AreaSelectorLogMessage.SetPrefix(null);
        }
    }
}