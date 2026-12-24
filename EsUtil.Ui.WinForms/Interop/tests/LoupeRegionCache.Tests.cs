using EsUtil.Platform.Core.Geometry;
using EsUtil.Ui.WinForms.Interop.Imaging;
using Xunit;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Ui.WinForms.Interop.Tests;

/// <summary><see cref="LoupeRegionCache"/> の切り出しBitmap再利用を検証する。</summary>
public sealed class LoupeRegionCacheTests
{
    [Fact]
    internal void 同じ切り出しはBitmapを再利用する()
    {
        using var source = TestHelper.CreateBitmap(20, 20, DrawingColor.Red);
        using var cache = new LoupeRegionCache();
        var crop = new EsRectInt(2, 3, 8, 6);

        var first = cache.Get(source, crop);
        var second = cache.Get(source, crop);

        Assert.Same(first, second);
        Assert.Equal(1, cache.HitCount);
        Assert.Equal(1, cache.MissCount);
    }

    [Fact]
    internal void 切り出しが変わるとBitmapを置き換える()
    {
        using var source = TestHelper.CreateBitmap(20, 20, DrawingColor.Red);
        using var cache = new LoupeRegionCache();

        var first = cache.Get(source, new EsRectInt(2, 3, 8, 6));
        var second = cache.Get(source, new EsRectInt(3, 3, 8, 6));

        Assert.NotSame(first, second);
        Assert.Equal(0, cache.HitCount);
        Assert.Equal(2, cache.MissCount);
    }

    [Fact]
    internal void 拡大元が変わるとBitmapを置き換える()
    {
        using var firstSource = TestHelper.CreateBitmap(20, 20, DrawingColor.Red);
        using var secondSource = TestHelper.CreateBitmap(20, 20, DrawingColor.Blue);
        using var cache = new LoupeRegionCache();
        var crop = new EsRectInt(2, 3, 8, 6);

        var first = cache.Get(firstSource, crop);
        var second = cache.Get(secondSource, crop);

        Assert.NotSame(first, second);
        Assert.Equal(2, cache.MissCount);
    }

    [Fact]
    internal void 破棄済み拡大元はキャッシュのヒットを返さない()
    {
        var source = TestHelper.CreateBitmap(20, 20, DrawingColor.Red);
        using var cache = new LoupeRegionCache();
        var crop = new EsRectInt(2, 3, 8, 6);

        _ = cache.Get(source, crop);
        source.Dispose();

        Assert.Throws<ObjectDisposedException>(() => cache.Get(source, crop));
        Assert.Equal(0, cache.HitCount);
        Assert.Equal(1, cache.MissCount);
    }

    [Fact]
    internal void ClearとDisposeは複数回呼べる()
    {
        using var source = TestHelper.CreateBitmap(20, 20, DrawingColor.Red);
        var cache = new LoupeRegionCache();

        _ = cache.Get(source, new EsRectInt(2, 3, 8, 6));
        cache.Clear();
        cache.Clear();
        cache.Dispose();
        cache.Dispose();
    }
}
