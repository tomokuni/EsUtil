using Microsoft.Extensions.Logging;

namespace EsUtil.Feature.Thumbnail.AvaloniaUI.Tests;

/// <summary>ログ出力を収集するテスト用 <see cref="ILogger"/> 実装。</summary>
internal sealed class RecordingLogger : ILogger
{
    public List<string> Messages { get; } = [];

    public List<LogLevel> Levels { get; } = [];

    public List<Exception?> Exceptions { get; } = [];

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        Messages.Add(formatter(state, exception));
        Levels.Add(logLevel);
        Exceptions.Add(exception);
    }
}
