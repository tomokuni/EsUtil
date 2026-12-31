using EsUtil.Platform.WinUI3.Tests;
using Xunit;

namespace EsUtil.Feature.Marquee.WinUI3.Tests;

/// <summary>Marquee の WinUI3 サンプルをデスクトップ UI で検証する。</summary>
[Collection("WinUI3DesktopUi")]
public sealed class MarqueeControlTests
{
    /// <summary>FlaUI.UIA3でサンプルを起動し、選択をクリアできることを検証する。</summary>
    [Fact]
    internal void FlaUI_UIA3でサンプルを起動して選択をクリアする()
    {
        using var automation = FlaUiWinUi3Automation.Create(
            "EsUtil.Feature/Marquee/WinUI3/sample",
            "EsUtil.Feature.Marquee.WinUI3.Sample.exe");
        Assert.Contains("Marquee サンプル (WinUI 3)", automation.Window.Title, StringComparison.Ordinal);
        automation.ClickByText("選択をクリア");
        Assert.True(automation.Window.IsAvailable);
    }
}
