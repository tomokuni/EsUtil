using Xunit;
using EsUtil.Platform.WinUI3.Tests;

namespace EsUtil.Feature.ColumnPacking.WinUI3.Tests;

/// <summary>ColumnPacking の WinUI3 サンプルをデスクトップ UI で検証する。</summary>
[Collection("WinUI3DesktopUi")]
public sealed class ColumnPackingPanelTests
{
    /// <summary>FlaUI.UIA3でサンプルを起動し、項目の再設定を実行できることを検証する。</summary>
    [Fact]
    internal void FlaUI_UIA3でサンプルを起動して項目を再設定する()
    {
        using var automation = FlaUiWinUi3Automation.Create(
            "EsUtil.Feature/ColumnPacking/WinUI3/sample",
            "EsUtil.Feature.ColumnPacking.WinUI3.Sample.exe");
        Assert.Contains("ColumnPacking サンプル (WinUI 3)", automation.Window.Title, StringComparison.Ordinal);
        automation.ClickByText("項目を再設定（SetItems）");
        Assert.True(automation.Window.IsAvailable);
    }
}
