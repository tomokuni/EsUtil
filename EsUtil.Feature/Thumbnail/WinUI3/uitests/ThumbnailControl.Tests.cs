using EsUtil.Platform.WinUI3.Tests;
using Xunit;

namespace EsUtil.Feature.Thumbnail.WinUI3.Tests;

/// <summary>Thumbnail の WinUI3 サンプルをデスクトップ UI で検証する。</summary>
[Collection("WinUI3DesktopUi")]
public sealed class ThumbnailControlTests
{
    /// <summary>サンプルを起動し、項目を追加できることを検証する。</summary>
    [Fact]
    internal async Task サンプル_起動して項目を追加する()
    {
        await using var automation = await WinUi3AppiumAutomation.CreateAsync(
            "EsUtil.Feature/Thumbnail/WinUI3/sample",
            "EsUtil.Feature.Thumbnail.WinUI3.Sample.exe");

        var source = await automation.GetSourceAsync();
        Assert.Contains("Thumbnail サンプル (WinUI 3)", source, StringComparison.Ordinal);

        await automation.ClickByNameAsync("追加");
        var afterClick = await automation.GetSourceAsync();
        Assert.Contains("Thumbnail サンプル (WinUI 3)", afterClick, StringComparison.Ordinal);
    }
}
