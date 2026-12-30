using EsUtil.Platform.WinUI3.Tests;
using Xunit;

namespace EsUtil.Feature.TextRecognition.WinUI3.Tests;

/// <summary>TextRecognition の WinUI3 サンプルをデスクトップ UI で検証する。</summary>
[Collection("WinUI3DesktopUi")]
public sealed class TextRecognitionControlTests
{
    /// <summary>サンプルを起動し、文字の全選択を実行できることを検証する。</summary>
    [Fact]
    internal async Task サンプル_起動して全選択する()
    {
        await using var automation = await WinUi3AppiumAutomation.CreateAsync(
            "EsUtil.Feature/TextRecognition/WinUI3/sample",
            "EsUtil.Feature.TextRecognition.WinUI3.Sample.exe");

        var source = await automation.GetSourceAsync();
        Assert.Contains("TextRecognition サンプル (WinUI 3)", source, StringComparison.Ordinal);

        await automation.ClickByNameAsync("全選択");
        var afterClick = await automation.GetSourceAsync();
        Assert.Contains("TextRecognition サンプル (WinUI 3)", afterClick, StringComparison.Ordinal);
    }
}
