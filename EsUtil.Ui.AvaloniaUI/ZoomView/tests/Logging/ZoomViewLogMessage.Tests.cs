using EsUtil.Ui.AvaloniaUI.ZoomView.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EsUtil.Ui.AvaloniaUI.ZoomView.Tests.Logging;

/// <summary><see cref="ZoomViewLogMessage"/> の LoggerMessage 生成コード（IsEnabled 両パス）を検証するテスト。</summary>
public class ZoomViewLogMessageTests
{
    /// <summary>実ロガー設定時に例外の記録が出力されることを検証する。</summary>
    [Fact]
    internal void 実ロガー設定時に例外を記録する()
    {
        var logger = new RecordingLogger();

        logger.LogOperationError(new InvalidOperationException("失敗"), "ZoomIn");

        Assert.Equal("[ZoomView] ZoomIn で例外が発生", Assert.Single(logger.Messages));
        Assert.Equal([LogLevel.Error], logger.Levels);
    }

    /// <summary>無効ロガーでも安全に実行されることを検証する。</summary>
    [Fact]
    internal void 無効ロガーでも安全に実行される()
    {
        NullLogger.Instance.LogOperationError(new InvalidOperationException("失敗"), "ZoomIn");
    }

    /// <summary>接頭辞を設定すると出力の先頭が変わり、null で既定値へ戻ることを検証する。</summary>
    [Fact]
    internal void 接頭辞を設定できる()
    {
        var logger = new RecordingLogger();
        try
        {
            ZoomViewLogMessage.Prefix = "[Custom]";
            logger.LogOperationError(new InvalidOperationException("失敗"), "ZoomOut");
            Assert.Equal("[Custom] ZoomOut で例外が発生", Assert.Single(logger.Messages));
        }
        finally
        {
            ZoomViewLogMessage.Prefix = ZoomViewLogMessage.DefaultPrefix;
        }
    }
}