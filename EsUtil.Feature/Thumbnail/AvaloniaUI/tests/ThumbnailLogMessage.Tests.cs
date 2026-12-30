using EsUtil.Feature.Thumbnail.AvaloniaUI.Logging;
using Microsoft.Extensions.Logging;
using Xunit;

namespace EsUtil.Feature.Thumbnail.AvaloniaUI.Tests;

/// <summary><see cref="ThumbnailLogMessage"/> のログ出力を検証する。</summary>
public class ThumbnailLogMessageTests
{
    [Fact]
    internal void DefaultPrefix_規約の接頭辞を持つ()
        => Assert.Equal("[Thumbnail]", ThumbnailLogMessage.DefaultPrefix);

    [Fact]
    internal void LogItemCountChanged_接頭辞と件数を含むメッセージを出力する()
    {
        var logger = new RecordingLogger();

        logger.LogItemCountChanged(3, 4);

        Assert.Equal("[Thumbnail] 設定: ItemCount 3 → 4", Assert.Single(logger.Messages));
        Assert.Equal(LogLevel.Trace, Assert.Single(logger.Levels));
    }
}
