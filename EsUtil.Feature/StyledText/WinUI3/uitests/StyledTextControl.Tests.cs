using EsUtil.Platform.WinUI3.Tests;
using Xunit;

namespace EsUtil.Feature.StyledText.WinUI3.Tests;

/// <summary>StyledText の WinUI3 サンプルをデスクトップ UI で検証する。</summary>
[Collection("WinUI3DesktopUi")]
public sealed class StyledTextControlTests
{
    /// <summary>FlaUI.UIA3でサンプルを起動し、編集を開始できることを検証する。</summary>
    [Fact]
    internal void FlaUI_UIA3でサンプルを起動して編集を開始する()
    {
        using var automation = FlaUiWinUi3Automation.Create(
            "EsUtil.Feature/StyledText/WinUI3/sample",
            "EsUtil.Feature.StyledText.WinUI3.Sample.exe");
        Assert.Contains("StyledText サンプル (WinUI3)", automation.Window.Title, StringComparison.Ordinal);
        automation.ClickByText("編集を開始");
        Assert.True(automation.Window.IsAvailable);
    }
}
