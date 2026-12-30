using EsUtil.Platform.WinUI3.Tests;
using Xunit;

namespace EsUtil.Feature.AreaSelector.WinUI3.Tests;

/// <summary>AreaSelector の WinUI3 サンプルをデスクトップ UI で検証する。</summary>
[Collection("WinUI3DesktopUi")]
public sealed class AreaSelectorControlTests
{
    /// <summary>サンプルを起動し、選択矩形を設定できることを検証する。</summary>
    [Fact]
    internal async Task サンプル_起動して選択矩形を設定する()
    {
        await using var automation = await WinUi3AppiumAutomation.CreateAsync(
            "EsUtil.Feature/AreaSelector/WinUI3/sample",
            "EsUtil.Feature.AreaSelector.WinUI3.Sample.exe");

        var source = await automation.GetSourceAsync();
        Assert.Contains("AreaSelector サンプル (WinUI 3)", source, StringComparison.Ordinal);

        await automation.ClickByNameAsync("選択矩形を設定（SetSelection）");
        var afterClick = await automation.GetSourceAsync();
        Assert.Contains("AreaSelector サンプル (WinUI 3)", afterClick, StringComparison.Ordinal);
    }
}
