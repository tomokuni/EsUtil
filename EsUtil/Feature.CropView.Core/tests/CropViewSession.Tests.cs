using EsUtil.Feature.Marquee;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using Xunit;

namespace EsUtil.Feature.CropView.Tests;

/// <summary><see cref="CropViewSession"/> の状態同期を検証する。</summary>
public class CropViewSessionTests
{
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

        session.SetSource(source, new EsSize(10, 20), hasSource: true);
        var change = session.SetSource(null, default, hasSource: false);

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
        session.SetSource(source, new EsSize(10, 20), hasSource: true);

        var change = session.SetSource(null, new EsSize(10, 20), hasSource: true);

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

        session.SetSource(source, new EsSize(10, 20), hasSource: true);
        var change = session.SetSource(source, new EsSize(10, 20), hasSource: true);

        Assert.False(change.IsChanged);
    }

    private static EsReadOnlyBitmap CreateImage(int width, int height)
    {
        var bitmap = EsBitmap.Create(width, height);
        bitmap.SetReadOnly();
        return EsReadOnlyBitmap.FromBitmap(bitmap);
    }
}
