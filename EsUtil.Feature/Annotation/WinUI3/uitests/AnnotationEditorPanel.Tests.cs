using Xunit;
using EsUtil.Platform.WinUI3.Tests;

namespace EsUtil.Feature.Annotation.WinUI3.Tests;

/// <summary>Annotation の WinUI3 サンプルをデスクトップ UI で検証する。</summary>
[Collection("WinUI3DesktopUi")]
public sealed class AnnotationEditorPanelTests
{
    /// <summary>FlaUI.UIA3でサンプルを起動し、主要な注釈操作を実行できることを検証する。</summary>
    [Fact]
    internal void FlaUI_UIA3でサンプルを起動して主要操作を実行する()
    {
        using var automation = FlaUiWinUi3Automation.Create(
            "EsUtil.Feature/Annotation/WinUI3/sample",
            "EsUtil.Feature.Annotation.WinUI3.Sample.exe");
        Assert.Contains("Annotation サンプル (WinUI3)", automation.Window.Title, StringComparison.Ordinal);
        automation.ClickByText("枠線を追加");
        Assert.True(automation.Window.IsAvailable);
    }
}
