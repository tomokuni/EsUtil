using EsUtil.Platform.Core.Native.Win;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Native;

/// <summary><see cref="WinFileDialog"/> の引数の検証のテスト。</summary>
/// <remarks>ダイアログの表示は UI を伴うため、このテストでは行わない。</remarks>
public class WinFileDialogTests
{
    /// <summary>題名が null の場合は例外を送出することを検証する。</summary>
    [Fact]
    internal void ShowOpenFile_題名がnullの場合は例外を送出する()
        => Assert.Throws<ArgumentNullException>(() => WinFileDialog.ShowOpenFile(IntPtr.Zero, null, null!, "注釈", "*.json"));

    /// <summary>絞り込みの表示名が null の場合は例外を送出することを検証する。</summary>
    [Fact]
    internal void ShowOpenFile_絞り込みがnullの場合は例外を送出する()
        => Assert.Throws<ArgumentNullException>(() => WinFileDialog.ShowOpenFile(IntPtr.Zero, null, "開く", null!, "*.json"));
}
