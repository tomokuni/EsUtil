using EsUtil.Platform.Core.Native.Win;
using EsUtil.Platform.Core.Window;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Native;

/// <summary><see cref="SystemWindowCommands"/> と <see cref="WinSystemMenu"/> の無効ハンドルのテスト。</summary>
public sealed class SystemWindowCommandsTests
{
    /// <summary>無効なハンドルにはウィンドウ操作を送らず、成否を偽で返すことを検証する。</summary>
    [Fact]
    internal void ウィンドウ操作_無効なハンドルでは偽を返す()
    {
        var handle = default(EsPlatformHandle);

        Assert.False(SystemWindowCommands.TryBeginMove(handle));
        Assert.False(SystemWindowCommands.TryBeginSize(handle));
        Assert.False(SystemWindowCommands.TryRestore(handle));
        Assert.False(SystemWindowCommands.TryMinimize(handle));
        Assert.False(SystemWindowCommands.TryMaximize(handle));
        Assert.False(SystemWindowCommands.TryClose(handle));
    }
}
