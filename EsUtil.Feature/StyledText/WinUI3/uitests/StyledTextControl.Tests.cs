using EsUtil.Platform.WinUI3.Tests;
using Xunit;

namespace EsUtil.Feature.StyledText.WinUI3.Tests;

/// <summary>StyledText の WinUI3 サンプルをデスクトップ UI で検証する。</summary>
[Collection("WinUI3DesktopUi")]
public sealed class StyledTextControlTests
{
    /// <summary>サンプルを起動し、編集を開始できることを検証する。</summary>
    [Fact]
    internal async Task サンプル_起動して編集を開始する()
    {
        await using var automation = await WinUi3AppiumAutomation.CreateAsync(
            "EsUtil.Feature/StyledText/WinUI3/sample",
            "EsUtil.Feature.StyledText.WinUI3.Sample.exe");

        var source = await automation.GetSourceAsync();
        Assert.Contains("StyledText サンプル (WinUI3)", source, StringComparison.Ordinal);

        await automation.ClickByNameAsync("編集を開始");
        var afterClick = await automation.GetSourceAsync();
        Assert.Contains("StyledText サンプル (WinUI3)", afterClick, StringComparison.Ordinal);
    }
}
