using EsUtil.Platform.Core.Native.Win;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Native;

/// <summary><see cref="WinSystemMenu"/> の無効ハンドルのテスト。</summary>
public sealed class WinSystemMenuTests
{
    /// <summary>無効なハンドルにはシステムメニューを表示せず、成否を偽で返すことを検証する。</summary>
    [Fact]
    internal void システムメニュー_無効なハンドルでは偽を返す()
        => Assert.False(WinSystemMenu.TryShow(default));
}
