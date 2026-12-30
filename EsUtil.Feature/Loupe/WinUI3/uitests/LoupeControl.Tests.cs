using Xunit;
using EsUtil.Platform.WinUI3.Tests;

namespace EsUtil.Feature.Loupe.WinUI3.Tests;

/// <summary>Loupe の WinUI3 サンプルをデスクトップ UI で検証する。</summary>
[Collection("WinUI3DesktopUi")]
public sealed class LoupeControlTests
{
    /// <summary>FlaUI.UIA3でサンプルを起動し、再描画を要求できることを検証する。</summary>
    [Fact]
    internal void FlaUI_UIA3でサンプルを起動して再描画を要求する()
    {
        using var automation = FlaUiWinUi3Automation.Create(
            "EsUtil.Feature/Loupe/WinUI3/sample",
            "EsUtil.Feature.Loupe.WinUI3.Sample.exe");
        Assert.Contains("Loupe サンプル (WinUI 3)", automation.Window.Title, StringComparison.Ordinal);
        automation.ClickByText("再描画を要求");
        Assert.True(automation.Window.IsAvailable);
    }
}
