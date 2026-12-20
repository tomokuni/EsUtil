using EsUtil.Feature.TextRecognition.Core.Logging;
using Microsoft.Extensions.Logging;
using Xunit;

namespace EsUtil.Feature.TextRecognition.Core.Tests.Logging;

/// <summary><see cref="TextRecognitionLogMessage"/> の書式とレベルを検証するテスト。</summary>
public sealed class TextRecognitionLogMessageTests
{
    /// <summary>認識用の画像の倍率は自然な表記で記録する。</summary>
    [Fact]
    internal void LogPrepared_倍率を自然な表記で記録する()
    {
        var logger = new RecordingLogger();

        logger.LogPrepared(1.0 / 3.0, 640, 480);

        Assert.Equal("[TextRecognition] 認識用の画像を準備しました: 倍率=0.333333333333 画像=640x480", Assert.Single(logger.Messages));
        Assert.Equal(LogLevel.Debug, Assert.Single(logger.Levels));
    }

    /// <summary>結果の読み込みと保存の成功は Information で記録する。</summary>
    [Fact]
    internal void LogLoaded_LogSaved_成功をInformationで記録する()
    {
        var logger = new RecordingLogger();

        logger.LogLoaded("/tmp/a.ocr.json");
        logger.LogSaved("/tmp/b.ocr.json");

        Assert.Equal(
            [
                "[TextRecognition] 文字認識の結果を読み込みました: /tmp/a.ocr.json",
                "[TextRecognition] 文字認識の結果を保存しました: /tmp/b.ocr.json",
            ],
            logger.Messages);
        Assert.All(logger.Levels, level => Assert.Equal(LogLevel.Information, level));
    }

    /// <summary>利用できない理由を Warning に含めて記録する。</summary>
    [Fact]
    internal void LogUnavailable_理由をWarningに含める()
    {
        var logger = new RecordingLogger();

        logger.LogUnavailable("oneocr: oneocr.dll が見つかりません");
        logger.LogUnavailable(null);

        Assert.Equal(
            [
                "[TextRecognition] 文字認識の言語がありません: 理由=oneocr: oneocr.dll が見つかりません",
                "[TextRecognition] 文字認識の言語がありません: 理由=理由は報告されていません",
            ],
            logger.Messages);
        Assert.All(logger.Levels, level => Assert.Equal(LogLevel.Warning, level));
    }

    /// <summary>ログ出力を収集するテスト用の <see cref="ILogger"/>。</summary>
    private sealed class RecordingLogger : ILogger
    {
        /// <summary>収集したメッセージ。</summary>
        internal List<string> Messages { get; } = [];

        /// <summary>収集したログレベル。</summary>
        internal List<LogLevel> Levels { get; } = [];

        /// <inheritdoc />
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        /// <inheritdoc />
        public bool IsEnabled(LogLevel logLevel) => true;

        /// <inheritdoc />
        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Messages.Add(formatter(state, exception));
            Levels.Add(logLevel);
        }
    }
}
