using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Native;
using EsUtil.Platform.Core.Window;
using EsUtil.Ui.WinUI3.Interop.Coord;
using Xunit;

namespace EsUtil.Ui.WinUI3.Interop.Tests;

/// <summary><see cref="ScreenConverter"/> の引数検査テスト。</summary>
public class ScreenConverterTests
{
    [Fact]
    internal void LocalDipToScreen_nullのsourceはArgumentNullExceptionを送出する()
    {
        var converter = new ScreenConverter(new StubWindowService());

        Assert.Throws<ArgumentNullException>(() => converter.LocalDipToScreen(null!, new EsPoint(1, 2)));
    }

    [Fact]
    internal void TryScreenToLocalDip_nullのsourceはArgumentNullExceptionを送出する()
    {
        var converter = new ScreenConverter(new StubWindowService());

        Assert.Throws<ArgumentNullException>(() => converter.TryScreenToLocalDip(null!, new EsPointInt(1, 2), out _));
    }

    private sealed class StubWindowService : IWindowService
    {
        public void HideFromTaskSwitcher(EsPlatformHandle handle) => throw new NotSupportedException();

        public bool TrySetCaptureExclusion(EsPlatformHandle handle, bool exclude) => throw new NotSupportedException();

        public void SetBounds(EsPlatformHandle handle, EsRectInt bounds) => throw new NotSupportedException();

        public void CloseWindowForRecovery(EsPlatformHandle handle) => throw new NotSupportedException();


        public bool TryClientToScreen(EsPlatformHandle handle, EsPointInt clientPoint, out EsPointInt screenPoint)
            => throw new NotSupportedException();

        public bool TryScreenToClient(EsPlatformHandle handle, EsPointInt screenPoint, out EsPointInt clientPoint)
            => throw new NotSupportedException();
    }
}
