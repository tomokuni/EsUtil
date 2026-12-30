using EsUtil.Platform.WinUI3.Tests;
using Xunit;

namespace EsUtil.Feature.ColorSelector.WinUI3.Tests;

/// <summary>ColorSelector の WinUI3 サンプルをデスクトップ UI で検証する。</summary>
[Collection("WinUI3DesktopUi")]
public sealed class ColorSelectorControlTests
{
    /// <summary>サンプルを起動し、ウィンドウと一覧を利用できることを検証する。</summary>
    [Fact]
    internal async Task サンプル_起動してウィンドウを利用する()
    {
        await using var automation = await WinUi3AppiumAutomation.CreateAsync(
            "EsUtil.Feature/ColorSelector/WinUI3/sample",
            "EsUtil.Feature.ColorSelector.WinUI3.Sample.exe");

        var source = await automation.GetSourceAsync();
        Assert.Contains("ColorSelector サンプル (WinUI 3)", source, StringComparison.Ordinal);
        Assert.True(source.Length > 1000);
    }
}
