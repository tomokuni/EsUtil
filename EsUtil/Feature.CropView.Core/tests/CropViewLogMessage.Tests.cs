using EsUtil.Feature.CropView.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EsUtil.Feature.CropView.Tests;

/// <summary><see cref="CropViewLogMessage"/> の LoggerMessage 生成コード（IsEnabled 両パス）を検証するテスト。</summary>
public class CropViewLogMessageTests
{
    /// <summary>実ロガー設定時にモードの変更が出力されることを検証する。</summary>
    [Fact]
    internal void 実ロガー設定時にモード変更を記録する()
    {
        var logger = new RecordingLogger();

        logger.LogModeChanged(nameof(CropViewMode.AreaSelect));

        Assert.Equal("[CropView] Mode: AreaSelect", Assert.Single(logger.Messages));
        Assert.Equal([LogLevel.Debug], logger.Levels);
    }

    /// <summary>無効ロガーでも安全に実行されることを検証する。</summary>
    [Fact]
    internal void 無効ロガーでも安全に実行される()
        => NullLogger.Instance.LogModeChanged(nameof(CropViewMode.None));

    /// <summary>接頭辞を設定すると出力の先頭が変わり、null で既定値へ戻ることを検証する。</summary>
    [Fact]
    internal void 接頭辞を設定できる()
    {
        var logger = new RecordingLogger();
        try
        {
            CropViewLogMessage.SetPrefix("[Custom]");
            logger.LogModeChanged(nameof(CropViewMode.Crop));
            Assert.Equal("[Custom] Mode: Crop", Assert.Single(logger.Messages));

            CropViewLogMessage.SetPrefix(null);
            Assert.Equal(CropViewLogMessage.DefaultPrefix, CropViewLogMessage.Prefix);
        }
        finally
        {
            CropViewLogMessage.SetPrefix(null);
        }
    }
}
