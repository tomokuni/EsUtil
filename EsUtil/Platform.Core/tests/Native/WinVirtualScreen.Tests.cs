using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Native.Win;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Native;

/// <summary><see cref="WinVirtualScreen"/> の画面外座標と包含矩形を検証する。</summary>
public sealed class WinVirtualScreenTests
{
    [Fact]
    internal void OffScreenCoord_画面外へ退避できる負座標を返す()
    {
        Assert.Equal(-32000, WinVirtualScreen.OffScreenCoord);
        Assert.Equal(
            new EsPointInt(WinVirtualScreen.OffScreenCoord, WinVirtualScreen.OffScreenCoord),
            WinVirtualScreen.OffScreenPoint);
    }

    [Fact]
    internal void ResolveBounds_モニター矩形を包含する最小の矩形を返す()
    {
        EsRectInt[] monitors =
        [
            new EsRectInt(-1920, 0, 1920, 1080),
            new EsRectInt(0, 0, 2560, 1440),
        ];

        Assert.Equal(
            new EsRectInt(-1920, 0, 4480, 1440),
            WinVirtualScreen.ResolveBounds(monitors));
    }

    [Fact]
    internal void ResolveBounds_有効なモニターが無ければnullを返す()
    {
        Assert.Null(WinVirtualScreen.ResolveBounds(null));
        Assert.Null(WinVirtualScreen.ResolveBounds([]));
        Assert.Null(WinVirtualScreen.ResolveBounds([EsRectInt.Empty]));
    }
}
