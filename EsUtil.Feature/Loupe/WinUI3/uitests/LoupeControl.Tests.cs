using EsUtil.Platform.WinUI3.Tests;
using Xunit;

namespace EsUtil.Feature.Loupe.WinUI3.Tests;

/// <summary>Loupe の WinUI3 サンプルをデスクトップ UI で検証する。</summary>
[Collection("WinUI3DesktopUi")]
public sealed class LoupeControlTests
{
    /// <summary>サンプルを起動し、再描画を要求できることを検証する。</summary>
    [Fact]
    internal async Task サンプル_起動して再描画を要求する()
    {
        await using var automation = await WinUi3AppiumAutomation.CreateAsync(
            "EsUtil.Feature/Loupe/WinUI3/sample",
            "EsUtil.Feature.Loupe.WinUI3.Sample.exe");

        var source = await automation.GetSourceAsync();
        Assert.Contains("Loupe サンプル (WinUI 3)", source, StringComparison.Ordinal);

        await automation.ClickByNameAsync("再描画を要求");
        var afterClick = await automation.GetSourceAsync();
        Assert.Contains("Loupe サンプル (WinUI 3)", afterClick, StringComparison.Ordinal);
    }
}
