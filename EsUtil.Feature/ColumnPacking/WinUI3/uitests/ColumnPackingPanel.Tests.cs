using EsUtil.Platform.WinUI3.Tests;
using Xunit;

namespace EsUtil.Feature.ColumnPacking.WinUI3.Tests;

/// <summary>ColumnPacking の WinUI3 サンプルをデスクトップ UI で検証する。</summary>
[Collection("WinUI3DesktopUi")]
public sealed class ColumnPackingPanelTests
{
    /// <summary>サンプルを起動し、項目の再設定を実行できることを検証する。</summary>
    [Fact]
    internal async Task サンプル_起動して項目を再設定する()
    {
        await using var automation = await WinUi3AppiumAutomation.CreateAsync(
            "EsUtil.Feature/ColumnPacking/WinUI3/sample",
            "EsUtil.Feature.ColumnPacking.WinUI3.Sample.exe");

        var source = await automation.GetSourceAsync();
        Assert.Contains("ColumnPacking サンプル (WinUI 3)", source, StringComparison.Ordinal);

        await automation.ClickByNameAsync("項目を再設定（SetItems）");
        var afterClick = await automation.GetSourceAsync();
        Assert.Contains("ColumnPacking サンプル (WinUI 3)", afterClick, StringComparison.Ordinal);
    }
}
