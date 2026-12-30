using Xunit;

namespace EsUtil.Platform.WinUI3.Tests;

/// <summary>WinUI3 サンプル アプリの起動と主要操作をデスクトップ UI で検証する。</summary>
[Collection("WinUI3DesktopUi")]
public sealed class WinUi3SampleAutomationTests
{
    /// <summary>サンプルを起動し、ウィンドウ タイトルと主要操作ボタンを検証する。</summary>
    [Theory]
    [InlineData("EsUtil.Feature/Annotation/WinUI3/sample", "EsUtil.Feature.Annotation.WinUI3.Sample.exe", "Annotation サンプル (WinUI3)", "枠線を追加")]
    [InlineData("EsUtil.Feature/AreaSelector/WinUI3/sample", "EsUtil.Feature.AreaSelector.WinUI3.Sample.exe", "AreaSelector サンプル (WinUI 3)", "選択矩形を設定（SetSelection）")]
    [InlineData("EsUtil.Feature/ColorSelector/WinUI3/sample", "EsUtil.Feature.ColorSelector.WinUI3.Sample.exe", "ColorSelector サンプル (WinUI 3)", "")]
    [InlineData("EsUtil.Feature/ColumnPacking/WinUI3/sample", "EsUtil.Feature.ColumnPacking.WinUI3.Sample.exe", "ColumnPacking サンプル (WinUI 3)", "項目を再設定（SetItems）")]
    [InlineData("EsUtil.Feature/CropView/WinUI3/sample", "EsUtil.Feature.CropView.WinUI3.Sample.exe", "CropView サンプル (WinUI 3)", "選択矩形を設定（SetSelection）")]
    [InlineData("EsUtil.Feature/Loupe/WinUI3/sample", "EsUtil.Feature.Loupe.WinUI3.Sample.exe", "Loupe サンプル (WinUI 3)", "再描画を要求")]
    [InlineData("EsUtil.Feature/Marquee/WinUI3/sample", "EsUtil.Feature.Marquee.WinUI3.Sample.exe", "Marquee サンプル (WinUI 3)", "選択をクリア")]
    [InlineData("EsUtil.Feature/StyledText/WinUI3/sample", "EsUtil.Feature.StyledText.WinUI3.Sample.exe", "StyledText サンプル (WinUI3)", "編集を開始")]
    [InlineData("EsUtil.Feature/TextRecognition/WinUI3/sample", "EsUtil.Feature.TextRecognition.WinUI3.Sample.exe", "TextRecognition サンプル (WinUI 3)", "全選択")]
    [InlineData("EsUtil.Feature/Thumbnail/WinUI3/sample", "EsUtil.Feature.Thumbnail.WinUI3.Sample.exe", "Thumbnail サンプル (WinUI 3)", "追加")]
    [InlineData("EsUtil.Feature/ZoomView/WinUI3/sample", "EsUtil.Feature.ZoomView.WinUI3.Sample.exe", "ZoomView サンプル (WinUI 3)", "ズームイン（ZoomIn）")]
    internal async Task Sample_起動して主要操作を実行する(
        string sampleDirectory,
        string executableName,
        string windowTitle,
        string elementName)
    {
        await using var automation = await WinUi3AppiumAutomation.CreateAsync(
            sampleDirectory,
            executableName);

        var source = await automation.GetSourceAsync();
        Assert.True(source.Length > 1000);
        Assert.Contains(windowTitle, source, StringComparison.Ordinal);

        await automation.ClickByNameAsync(elementName);
        var afterClick = await automation.GetSourceAsync();
        Assert.Contains(windowTitle, afterClick, StringComparison.Ordinal);
    }
}
