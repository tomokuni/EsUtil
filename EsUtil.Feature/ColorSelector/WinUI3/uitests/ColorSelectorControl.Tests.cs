using Xunit;
using EsUtil.Platform.WinUI3.Tests;

namespace EsUtil.Feature.ColorSelector.WinUI3.Tests;

/// <summary>ColorSelector の WinUI3 サンプルをデスクトップ UI で検証する。</summary>
[Collection("WinUI3DesktopUi")]
public sealed class ColorSelectorControlTests
{
    /// <summary>FlaUI.UIA3でサンプルを起動し、ウィンドウを利用できることを検証する。</summary>
    [Fact]
    internal void FlaUI_UIA3でサンプルを起動してウィンドウを利用する()
    {
        using var automation = FlaUiWinUi3Automation.Create(
            "EsUtil.Feature/ColorSelector/WinUI3/sample",
            "EsUtil.Feature.ColorSelector.WinUI3.Sample.exe");
        Assert.Contains("ColorSelector サンプル (WinUI 3)", automation.Window.Title, StringComparison.Ordinal);
        Assert.True(automation.Window.IsAvailable);
    }
}
