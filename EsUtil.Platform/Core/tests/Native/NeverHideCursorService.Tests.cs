using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Native;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Native;

/// <summary><see cref="NeverHideCursorService"/> のカーソル操作抑止を検証します。</summary>
public sealed class NeverHideCursorServiceTests
{
    /// <summary>カーソル位置の取得だけを委任します。</summary>
    [Fact]
    internal void TryGetCursorScreenPoint_委任した実装から位置を取得する()
    {
        var inner = new StubCursorService();
        var service = new NeverHideCursorService(inner);

        var result = service.TryGetCursorScreenPoint(out var point);

        Assert.True(result);
        Assert.Equal(new EsPointInt(12, 34), point);
        Assert.False(inner.IsSetRequested);
        Assert.False(inner.IsShowRequested);
    }

    /// <summary>カーソルの移動は行わず失敗を返します。</summary>
    [Fact]
    internal void TrySetCursorScreenPoint_移動を抑止する()
    {
        var inner = new StubCursorService();
        var service = new NeverHideCursorService(inner);

        var result = service.TrySetCursorScreenPoint(new EsPointInt(100, 200));

        Assert.False(result);
        Assert.False(inner.IsSetRequested);
    }

    /// <summary>カーソルの表示状態は変更しません。</summary>
    [Fact]
    internal void ShowCursor_表示状態を変更しない()
    {
        var inner = new StubCursorService();
        var service = new NeverHideCursorService(inner);

        service.ShowCursor(false);
        service.ShowCursor(true);

        Assert.False(inner.IsShowRequested);
    }

    private sealed class StubCursorService : ICursorService
    {
        public bool IsSetRequested { get; private set; }

        public bool IsShowRequested { get; private set; }

        public bool TryGetCursorScreenPoint(out EsPointInt point)
        {
            point = new EsPointInt(12, 34);
            return true;
        }

        public bool TrySetCursorScreenPoint(EsPointInt point)
        {
            IsSetRequested = true;
            return true;
        }

        public void ShowCursor(bool show)
        {
            _ = show;
            IsShowRequested = true;
        }

    }
}
