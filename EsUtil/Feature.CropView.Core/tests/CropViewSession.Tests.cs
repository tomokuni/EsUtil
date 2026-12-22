using EsUtil.Feature.Marquee;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using Xunit;

namespace EsUtil.Feature.CropView.Tests;

/// <summary><see cref="CropViewSession"/> の状態同期を検証する。</summary>
public class CropViewSessionTests
{
    /// <summary>画像サイズと選択・ルーペの設定が診断ログへ記録されることを検証する。</summary>
    [Fact]
    internal void SetSource_設定と画像サイズを記録する()
    {
        var logger = new RecordingLogger();
        var session = new CropViewSession { Logger = logger };

        session.SetSource(null, new EsSize(10, 20));

        Assert.Contains(logger.Messages, message =>
            message.Contains("設定: Source", StringComparison.Ordinal)
            && message.Contains("10x20", StringComparison.Ordinal));
        Assert.Contains(logger.Levels, level => level == Microsoft.Extensions.Logging.LogLevel.Information);
    }

    /// <summary>設定と外観から内包コントロールへ適用する値を解決する。</summary>
    [Fact]
    internal void SetOptions_子コントロールへ適用する値を解決する()
    {
        var session = new CropViewSession();
        var options = CropViewOptions.Default with { IsSelectionEnabled = false };

        var values = session.SetOptions(options, MarqueeAppearance.Default);

        Assert.False(values.IsAreaSelectorVisible);
        Assert.False(values.IsAreaSelectorHitTestVisible);
        Assert.Equal(options, session.Options);
    }

    /// <summary>画像を解除すると選択とルーペを解除する計画を返す。</summary>
    [Fact]
    internal void SetSource_画像解除時は選択とルーペを解除する()
    {
        var session = new CropViewSession();
        using var source = CreateImage(10, 20);

        session.SetSource(source, new EsSize(10, 20));
        var change = session.SetSource(null, default);

        Assert.True(change.IsChanged);
        Assert.True(change.ShouldClearSelection);
        Assert.True(change.ShouldClearLoupeSource);
        Assert.Null(change.LoupeSource);
    }

    /// <summary>ルーペへ変換できない画像ではルーペだけを解除する。</summary>
    [Fact]
    internal void SetSource_拡大元なしではルーペだけを解除する()
    {
        var session = new CropViewSession();
        using var source = CreateImage(10, 20);
        session.SetSource(source, new EsSize(10, 20));

        var change = session.SetSource(null, new EsSize(10, 20));

        Assert.True(change.IsChanged);
        Assert.False(change.ShouldClearSelection);
        Assert.True(change.ShouldClearLoupeSource);
    }

    /// <summary>同じ拡大元とサイズを再設定しても変更なしになる。</summary>
    [Fact]
    internal void SetSource_同じ拡大元の再設定では変更なしになる()
    {
        var session = new CropViewSession();
        using var source = CreateImage(10, 20);

        session.SetSource(source, new EsSize(10, 20));
        var change = session.SetSource(source, new EsSize(10, 20));

        Assert.False(change.IsChanged);
    }

    private static EsReadOnlyBitmap CreateImage(int width, int height)
    {
        var bitmap = EsBitmap.Create(width, height);
        bitmap.SetReadOnly();
        return EsReadOnlyBitmap.FromBitmap(bitmap);
    }
}
