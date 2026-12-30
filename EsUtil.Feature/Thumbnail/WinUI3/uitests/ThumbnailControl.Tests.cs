using EsUtil.Platform.WinUI3.Tests;
using Xunit;

namespace EsUtil.Feature.Thumbnail.WinUI3.Tests;

/// <summary>Thumbnail の WinUI3 サンプルをデスクトップ UI で検証する。</summary>
[Collection("WinUI3DesktopUi")]
public sealed class ThumbnailControlTests
{
    /// <summary>FlaUI.UIA3でサンプルを起動し、項目を追加できることを検証する。</summary>
    [Fact]
    internal void FlaUI_UIA3でサンプルを起動して項目を追加する()
    {
        using var automation = FlaUiWinUi3Automation.Create(
            "EsUtil.Feature/Thumbnail/WinUI3/sample",
            "EsUtil.Feature.Thumbnail.WinUI3.Sample.exe");
        Assert.Contains("Thumbnail サンプル (WinUI 3)", automation.Window.Title, StringComparison.Ordinal);
        automation.ClickByText("追加");
        Assert.True(automation.Window.IsAvailable);
    }
}
