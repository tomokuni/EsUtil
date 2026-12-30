using EsUtil.Platform.WinUI3.Tests;
using Xunit;

namespace EsUtil.Feature.ZoomView.WinUI3.Tests;

/// <summary>ZoomView の WinUI3 サンプルをデスクトップ UI で検証する。</summary>
[Collection("WinUI3DesktopUi")]
public sealed class ZoomViewControlTests
{
    /// <summary>FlaUI.UIA3でサンプルを起動し、ズームインできることを検証する。</summary>
    [Fact]
    internal void FlaUI_UIA3でサンプルを起動してズームインする()
    {
        using var automation = FlaUiWinUi3Automation.Create(
            "EsUtil.Feature/ZoomView/WinUI3/sample",
            "EsUtil.Feature.ZoomView.WinUI3.Sample.exe");
        Assert.Contains("ZoomView サンプル (WinUI 3)", automation.Window.Title, StringComparison.Ordinal);
        automation.ClickByText("ズームイン（ZoomIn）");
        Assert.True(automation.Window.IsAvailable);
    }
}
