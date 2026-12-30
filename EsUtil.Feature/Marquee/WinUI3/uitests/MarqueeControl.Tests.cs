using EsUtil.Platform.WinUI3.Tests;
using Xunit;

namespace EsUtil.Feature.Marquee.WinUI3.Tests;

/// <summary>Marquee の WinUI3 サンプルをデスクトップ UI で検証する。</summary>
[Collection("WinUI3DesktopUi")]
public sealed class MarqueeControlTests
{
    /// <summary>サンプルを起動し、選択をクリアできることを検証する。</summary>
    [Fact]
    internal async Task サンプル_起動して選択をクリアする()
    {
        await using var automation = await WinUi3AppiumAutomation.CreateAsync(
            "EsUtil.Feature/Marquee/WinUI3/sample",
            "EsUtil.Feature.Marquee.WinUI3.Sample.exe");

        var source = await automation.GetSourceAsync();
        Assert.Contains("Marquee サンプル (WinUI 3)", source, StringComparison.Ordinal);

        await automation.ClickByNameAsync("選択をクリア");
        var afterClick = await automation.GetSourceAsync();
        Assert.Contains("Marquee サンプル (WinUI 3)", afterClick, StringComparison.Ordinal);
    }
}
