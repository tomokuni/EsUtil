using EsUtil.Feature.Loupe.AvaloniaUI.Logging;
using EsUtil.Platform.Core.Imaging;
using Microsoft.Extensions.Logging;
using Xunit;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Feature.Loupe.AvaloniaUI.Tests.Logging;

/// <summary><see cref="LoupeLogMessage"/> のLoggerMessage生成コードを検証する。</summary>
public class LoupeLogMessageTests
{
    [Fact]
    internal void 実ロガー設定時に全ログメソッドが実行される()
    {
        var logger = new RecordingLogger();
        InvokeAll(logger);

        Assert.True(logger.IsEnabled(LogLevel.Trace));
        Assert.Equal(2, logger.Messages.Count);
    }

    [Fact]
    internal void 出力書式が期待どおりである()
    {
        var logger = new RecordingLogger();
        InvokeAll(logger);

        Assert.Equal("[Loupe] 設定: Source 8x6 → null", logger.Messages[0]);
        Assert.Equal("[Loupe] 描画の更新で例外が発生", logger.Messages[1]);
    }

    [Fact]
    internal void 例外ログは例外を受け取る()
    {
        var logger = new RecordingLogger();
        var exception = new InvalidOperationException("失敗");

        logger.LogUpdateError(exception);

        Assert.Equal("[Loupe] 描画の更新で例外が発生", Assert.Single(logger.Messages));
        Assert.Same(exception, Assert.Single(logger.Exceptions));
    }

    private static EsReadOnlyBitmap CreateImage(int width, int height)
        => EsReadOnlyBitmap.Create(width, height, DrawingColor.Blue);

    private static void InvokeAll(ILogger logger)
    {
        using var image = CreateImage(8, 6);

        logger.LogSourceChanged(image, null);
        logger.LogUpdateError(new InvalidOperationException("test"));
    }
}
