using EsUtil.Feature.Thumbnail.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EsUtil.Feature.Thumbnail.Tests;

/// <summary>単一選択の規則（範囲・通知・変更の検出）と選択のログの単体テスト。</summary>
[Collection(ThumbnailLogPrefix.Name)]
public class ThumbnailSelectionTests
{
    /// <summary>範囲内の添字を選択できることを検証する。</summary>
    [Fact]
    internal void TrySelect_範囲内の添字を選択する()
    {
        var selection = new ThumbnailSelection();

        Assert.True(selection.TrySelect(2, 5));
        Assert.Equal(2, selection.Index);
        Assert.True(selection.HasSelection);
    }

    /// <summary>範囲外の添字は選択の解除として扱うことを検証する。</summary>
    /// <param name="index">範囲外の添字。</param>
    [Theory]
    [InlineData(-1)]
    [InlineData(5)]
    [InlineData(int.MaxValue)]
    internal void TrySelect_範囲外の添字は選択を解除する(int index)
    {
        var selection = new ThumbnailSelection();
        selection.TrySelect(2, 5);

        Assert.True(selection.TrySelect(index, 5));
        Assert.Equal(-1, selection.Index);
        Assert.False(selection.HasSelection);
    }

    /// <summary>同じ添字の再設定では通知も変更も発生しないことを検証する。</summary>
    [Fact]
    internal void TrySelect_同じ添字では通知しない()
    {
        var selection = new ThumbnailSelection();
        var raised = 0;
        selection.Changed += (_, _) => raised++;
        selection.TrySelect(1, 3);

        Assert.False(selection.TrySelect(1, 3));
        Assert.Equal(1, raised);
    }

    /// <summary>通知が変更前後の添字を渡すことを検証する（UI が前の項目の見た目を戻せるようにする）。</summary>
    [Fact]
    internal void Changed_変更前後の添字を渡す()
    {
        var selection = new ThumbnailSelection();
        selection.TrySelect(1, 5);

        ThumbnailSelectionChangedEventArgs? received = null;
        selection.Changed += (_, e) => received = e;

        Assert.True(selection.TrySelect(3, 5));
        Assert.NotNull(received);
        Assert.Equal(1, received.PreviousIndex);
        Assert.Equal(3, received.Index);
    }

    /// <summary>選択の解除が変更として扱われることを検証する。</summary>
    [Fact]
    internal void TryClear_選択を解除する()
    {
        var selection = new ThumbnailSelection();
        selection.TrySelect(1, 3);

        Assert.True(selection.TryClear());
        Assert.Equal(-1, selection.Index);
    }

    /// <summary>項目が無い場合は選択できないことを検証する。</summary>
    [Fact]
    internal void TrySelect_項目が無い場合は選択しない()
    {
        var selection = new ThumbnailSelection();

        Assert.False(selection.TrySelect(0, 0));
        Assert.Equal(-1, selection.Index);
    }

    /// <summary>null のロガーを設定しても <see cref="NullLogger"/> へ吸収されることを検証する。</summary>
    [Fact]
    internal void Log_nullを設定しても例外にしない()
    {
        var selection = new ThumbnailSelection { Logger = null! };

        Assert.True(selection.TrySelect(0, 1));
        Assert.Equal(0, selection.Index);
    }

    /// <summary>選択の変更が定義どおりの書式で記録されることを検証する。</summary>
    [Fact]
    internal void TrySelect_選択の変更を記録する()
    {
        var original = ThumbnailLogMessage.Prefix;
        var logger = new RecordingLogger();
        var selection = new ThumbnailSelection { Logger = logger };

        try
        {
            selection.LogPrefix = "[Test]";
            selection.TrySelect(3, 5);
            selection.TryClear();
        }
        finally
        {
            selection.LogPrefix = original;
        }

        Assert.Equal(
            ["[Test] 選択: -1 → 3", "[Test] 選択: 3 → -1"],
            logger.Messages);
        Assert.All(logger.Levels, level => Assert.Equal(LogLevel.Debug, level));
    }

    /// <summary>同値の再設定では記録しないことを検証する。</summary>
    [Fact]
    internal void TrySelect_同値の再設定では記録しない()
    {
        var logger = new RecordingLogger();
        var selection = new ThumbnailSelection { Logger = logger };
        selection.TrySelect(1, 3);
        logger.Messages.Clear();

        selection.TrySelect(1, 3);

        Assert.Empty(logger.Messages);
    }

    /// <summary>接頭辞を空白にすると既定値へ戻ることを検証する。</summary>
    [Fact]
    internal void LogPrefix_空白は既定値へ戻す()
    {
        var selection = new ThumbnailSelection { LogPrefix = " " };

        Assert.Equal(" ", selection.LogPrefix);
        Assert.Equal(ThumbnailLogMessage.DefaultPrefix, ThumbnailLogMessage.Prefix);
    }
}
