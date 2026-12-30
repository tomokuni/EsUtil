using EsUtil.Feature.Marquee.AvaloniaUI.Logging;
using Microsoft.Extensions.Logging;
using Xunit;

namespace EsUtil.Feature.Marquee.AvaloniaUI.Tests.Logging;

/// <summary><see cref="MarqueeLogMessage"/> の出力テスト。</summary>
/// <remarks>
/// 設定するテストはコレクションで直列化し、<c>try</c> / <c>finally</c> で既定値へ戻す（ログ規約 §7）。
/// </remarks>
public sealed class MarqueeLogMessageTests
{
    /// <summary>既定の接頭辞が規約の値であることを検証する。</summary>
    [Fact]
    internal void DefaultPrefix_規約の接頭辞を持つ()
        => Assert.Equal("[Marquee]", MarqueeLogMessage.DefaultPrefix);

    /// <summary>操作の例外が接頭辞と操作名を含む Error として出力されることを検証する。</summary>
    [Fact]
    internal void LogOperationError_接頭辞と操作名を含むメッセージを出力する()
    {
        var logger = new RecordingLogger();
        var exception = new InvalidOperationException("失敗");

        try
        {
            logger.LogOperationError(exception, "SetSelection");
        }
        finally
        {
        }

        Assert.Equal("[Marquee] SetSelection で例外が発生", Assert.Single(logger.Messages));
        Assert.Equal(LogLevel.Error, Assert.Single(logger.Levels));
        Assert.Same(exception, Assert.Single(logger.Exceptions));
    }

    /// <summary>描画の例外が接頭辞を含む Warning として出力されることを検証する。</summary>
    [Fact]
    internal void LogUpdateError_描画の例外を出力する()
    {
        var logger = new RecordingLogger();
        var exception = new InvalidOperationException("失敗");

        try
        {
            logger.LogUpdateError(exception);
        }
        finally
        {
        }

        Assert.Equal("[Marquee] 描画の更新で例外が発生", Assert.Single(logger.Messages));
        Assert.Equal(LogLevel.Warning, Assert.Single(logger.Levels));
        Assert.Same(exception, Assert.Single(logger.Exceptions));
    }
}
