using EsUtil.Platform.WinUI3.Tests;
using Xunit;

namespace EsUtil.Feature.ZoomView.WinUI3.Tests;

/// <summary>ZoomView の WinUI3 サンプルをデスクトップ UI で検証する。</summary>
[Collection("WinUI3DesktopUi")]
public sealed class ZoomViewControlTests
{
    /// <summary>サンプルを起動し、ズームインできることを検証する。</summary>
    [Fact]
    internal async Task サンプル_起動してズームインする()
    {
        await using var automation = await WinUi3AppiumAutomation.CreateAsync(
            "EsUtil.Feature/ZoomView/WinUI3/sample",
            "EsUtil.Feature.ZoomView.WinUI3.Sample.exe");

        var source = await automation.GetSourceAsync();
        Assert.Contains("ZoomView サンプル (WinUI 3)", source, StringComparison.Ordinal);

        await automation.ClickByNameAsync("ズームイン（ZoomIn）");
        var afterClick = await automation.GetSourceAsync();
        Assert.Contains("ZoomView サンプル (WinUI 3)", afterClick, StringComparison.Ordinal);
    }
}
