using Xunit;
using EsUtil.Platform.WinUI3.Tests;

namespace EsUtil.Feature.CropView.WinUI3.Tests;

/// <summary>CropView の WinUI3 サンプルをデスクトップ UI で検証する。</summary>
[Collection("WinUI3DesktopUi")]
public sealed class CropViewControlTests
{
    /// <summary>FlaUI.UIA3でサンプルを起動し、選択矩形を設定できることを検証する。</summary>
    [Fact]
    internal void FlaUI_UIA3でサンプルを起動して選択矩形を設定する()
    {
        using var automation = FlaUiWinUi3Automation.Create(
            "EsUtil.Feature/CropView/WinUI3/sample",
            "EsUtil.Feature.CropView.WinUI3.Sample.exe");
        Assert.Contains("CropView サンプル (WinUI 3)", automation.Window.Title, StringComparison.Ordinal);
        automation.ClickByText("選択矩形を設定（SetSelection）");
        Assert.True(automation.Window.IsAvailable);
    }
}
