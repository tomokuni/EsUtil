using EsUtil.Platform.WinUI3.Tests;
using Xunit;

namespace EsUtil.Feature.Annotation.WinUI3.Tests;

/// <summary>Annotation の WinUI3 サンプルをデスクトップ UI で検証する。</summary>
[Collection("WinUI3DesktopUi")]
public sealed class AnnotationEditorPanelTests
{
    /// <summary>サンプルを起動し、主要な注釈操作を実行できることを検証する。</summary>
    [Fact]
    internal async Task サンプル_起動して主要操作を実行する()
    {
        await using var automation = await WinUi3AppiumAutomation.CreateAsync(
            "EsUtil.Feature/Annotation/WinUI3/sample",
            "EsUtil.Feature.Annotation.WinUI3.Sample.exe");

        var source = await automation.GetSourceAsync();
        Assert.Contains("Annotation サンプル (WinUI3)", source, StringComparison.Ordinal);

        await automation.ClickByNameAsync("枠線を追加");
        var afterClick = await automation.GetSourceAsync();
        Assert.Contains("Annotation サンプル (WinUI3)", afterClick, StringComparison.Ordinal);
    }
}
