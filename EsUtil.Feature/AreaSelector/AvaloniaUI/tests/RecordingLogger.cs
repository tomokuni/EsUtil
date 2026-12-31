using Microsoft.Extensions.Logging;

namespace EsUtil.Feature.AreaSelector.AvaloniaUI.Tests;

/// <summary>ログ出力を収集するテスト用 <see cref="ILogger"/> 実装。</summary>
/// <remarks>
/// LoggerMessage ソース生成コードの state 走査（Count・インデクサ・列挙・範囲外アクセス）を実行させつつ、<br/>
/// 整形済みのメッセージとレベルを収集して内容を検証できるようにする。
/// </remarks>
internal sealed class RecordingLogger : ILogger
{
    /// <summary>収集したログメッセージ。</summary>
    public List<string> Messages { get; } = [];

    /// <summary>収集したログレベル。</summary>
    public List<LogLevel> Levels { get; } = [];

    /// <inheritdoc />
    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    /// <inheritdoc />
    public bool IsEnabled(LogLevel logLevel) => true;

    /// <inheritdoc />
    public void Log<TState>(
        LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if (state is IReadOnlyList<KeyValuePair<string, object?>> list)
        {
            _ = list.Count;
            for (var i = 0; i < list.Count; i++)
            {
                _ = list[i];
            }

            try
            {
                _ = list[list.Count];
            }
            catch (IndexOutOfRangeException)
            {
                // 範囲外アクセスは生成コードの防御経路の確認（想定どおりの例外）
            }
        }

        Messages.Add(formatter(state, exception));
        Levels.Add(logLevel);
    }
}