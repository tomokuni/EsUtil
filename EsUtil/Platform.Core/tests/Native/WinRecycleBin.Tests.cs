using EsUtil.Platform.Core.Native.Win;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Native;

/// <summary><see cref="WinRecycleBin"/> の引数の検証のテスト。</summary>
/// <remarks>実際のごみ箱への移動は OS の状態を変えるため、このテストでは行わない。</remarks>
public class WinRecycleBinTests
{
    /// <summary>null を渡した場合は例外を送出することを検証する。</summary>
    [Fact]
    internal void TryDelete_nullの場合は例外を送出する()
        => Assert.Throws<ArgumentNullException>(() => WinRecycleBin.TryDelete(null!));
}
