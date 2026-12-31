using EsUtil.Platform.WinUI3.Tests;
using Xunit;

namespace EsUtil.Feature.TextRecognition.WinUI3.Tests;

/// <summary>TextRecognition の WinUI3 サンプルをデスクトップ UI で検証する。</summary>
[Collection("WinUI3DesktopUi")]
public sealed class TextRecognitionControlTests
{
    /// <summary>FlaUI.UIA3でサンプルを起動し、文字の全選択を実行できることを検証する。</summary>
    [Fact]
    internal void FlaUI_UIA3でサンプルを起動して全選択する()
    {
        using var automation = FlaUiWinUi3Automation.Create(
            "EsUtil.Feature/TextRecognition/WinUI3/sample",
            "EsUtil.Feature.TextRecognition.WinUI3.Sample.exe");
        Assert.Contains("TextRecognition サンプル (WinUI 3)", automation.Window.Title, StringComparison.Ordinal);
        automation.ClickByText("全選択");
        Assert.True(automation.Window.IsAvailable);
    }
}
