using EsUtil.Platform.Core.Imaging;
using EsUtil.Ui.AvaloniaUI.Thumbnail.Logging;
using Microsoft.Extensions.Logging;
using Xunit;

namespace EsUtil.Ui.AvaloniaUI.Thumbnail.Tests;

/// <summary><see cref="ThumbnailLogMessage"/>（Avalonia 版）の単体テスト。</summary>
/// <remarks>
/// 接頭辞は定義クラスの <c>static</c> プロパティ（プロセス全体の状態）であるため、<br/>
/// 設定するテストはコレクションで直列化し、<c>try</c> / <c>finally</c> で既定値へ戻す（ログ規約 §7）。
/// </remarks>
[Collection(AvaloniaHeadlessGroup.Name)]
public class ThumbnailLogMessageTests
{
    /// <summary>指定サイズの画像を生成する。</summary>
    /// <param name="width">幅（ピクセル）。</param>
    /// <param name="height">高さ（ピクセル）。</param>
    /// <returns>生成した画像。</returns>
    private static EsReadOnlyBitmap CreateBitmap(int width, int height) => EsReadOnlyBitmap.Create(width, height);

    /// <summary>既定の接頭辞が規約の値であることを検証する。</summary>
    [Fact]
    internal void DefaultPrefix_規約の接頭辞を持つ()
        => Assert.Equal("[Thumbnail]", ThumbnailLogMessage.DefaultPrefix);

    /// <summary>画像の差し替えが書式どおりに記録されることを検証する。</summary>
    [Fact]
    internal void LogImageChanged_接頭辞と寸法を含むメッセージを出力する()
    {
        var logger = new RecordingLogger();

        try
        {
            ThumbnailLogMessage.Prefix = "[Test]";
            using var before = CreateBitmap(4, 3);
            using var after = CreateBitmap(8, 6);
            logger.LogImageChanged("Image[2]", before, after);
        }
        finally
        {
            ThumbnailLogMessage.Prefix = ThumbnailLogMessage.DefaultPrefix;
        }

        Assert.Equal("[Test] 設定: Image[2] 4x3 → 8x6", Assert.Single(logger.Messages));
        Assert.Equal(LogLevel.Trace, Assert.Single(logger.Levels));
    }

    /// <summary>同じインスタンスの再設定では記録しないことを検証する。</summary>
    [Fact]
    internal void LogImageChanged_同じインスタンスでは記録しない()
    {
        var logger = new RecordingLogger();
        using var image = CreateBitmap(8, 6);

        logger.LogImageChanged("Image[0]", image, image);

        Assert.Empty(logger.Messages);
    }

    /// <summary>項目数の変更が書式どおりに記録されることを検証する。</summary>
    [Fact]
    internal void LogItemCountChanged_接頭辞と件数を含むメッセージを出力する()
    {
        var logger = new RecordingLogger();

        try
        {
            ThumbnailLogMessage.Prefix = "[Test]";
            logger.LogItemCountChanged(3, 4);
        }
        finally
        {
            ThumbnailLogMessage.Prefix = ThumbnailLogMessage.DefaultPrefix;
        }

        Assert.Equal("[Test] 設定: ItemCount 3 → 4", Assert.Single(logger.Messages));
        Assert.Equal(LogLevel.Trace, Assert.Single(logger.Levels));
    }

    /// <summary>同数の再設定では記録しないことを検証する。</summary>
    [Fact]
    internal void LogItemCountChanged_同数では記録しない()
    {
        var logger = new RecordingLogger();

        logger.LogItemCountChanged(2, 2);

        Assert.Empty(logger.Messages);
    }

    /// <summary>項目を一括クリアした場合は Information レベルで記録されることを検証する。</summary>
    [Fact]
    internal void LogItemCountChanged_一括クリアはInformationレベルで記録する()
    {
        var logger = new RecordingLogger();

        logger.LogItemCountChanged(12, 0);

        Assert.Equal("[Thumbnail] 設定: ItemCount 12 → 0", Assert.Single(logger.Messages));
        Assert.Equal(LogLevel.Information, Assert.Single(logger.Levels));
    }

    /// <summary>項目の活性化が書式どおりに記録されることを検証する。</summary>
    [Fact]
    internal void LogItemActivated_添字とタグを含むメッセージを出力する()
    {
        var logger = new RecordingLogger();

        try
        {
            ThumbnailLogMessage.Prefix = "[Test]";
            logger.LogItemActivated(2, "tag-2");
        }
        finally
        {
            ThumbnailLogMessage.Prefix = ThumbnailLogMessage.DefaultPrefix;
        }

        Assert.Equal("[Test] 活性化: 添字=2 タグ=tag-2", Assert.Single(logger.Messages));
        Assert.Equal(LogLevel.Information, Assert.Single(logger.Levels));
    }

    /// <summary>タグが未設定でも記録できることを検証する。</summary>
    [Fact]
    internal void LogItemActivated_タグが無くても記録する()
    {
        var logger = new RecordingLogger();

        logger.LogItemActivated(0, null);

        Assert.Equal("[Thumbnail] 活性化: 添字=0 タグ=null", Assert.Single(logger.Messages));
    }
}
