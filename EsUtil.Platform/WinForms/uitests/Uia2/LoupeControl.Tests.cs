using Xunit;

namespace EsUtil.Platform.WinForms.Tests;

/// <summary>WinFormsサンプルアプリのFlaUI.UIA2横断スモークテスト。</summary>
public sealed class LoupeControlTests
{
    /// <summary>サンプルを起動し、ウィンドウと主要ボタンを検証する。</summary>
    [Theory]
    [InlineData("EsUtil.Feature/Annotation/WinForms/sample", "EsUtil.Feature.Annotation.WinForms.Sample.exe", "Annotation サンプル (WinForms)", "枠線を追加")]
    [InlineData("EsUtil.Feature/AreaSelector/WinForms/sample", "EsUtil.Feature.AreaSelector.WinForms.Sample.exe", "AreaSelector サンプル (WinForms)", "選択矩形を設定（SetSelection）")]
    [InlineData("EsUtil.Feature/CropView/WinForms/sample", "EsUtil.Feature.CropView.WinForms.Sample.exe", "CropView サンプル (WinForms)", "選択矩形を設定（SetSelection）")]
    [InlineData("EsUtil.Feature/Loupe/WinForms/sample", "EsUtil.Feature.Loupe.WinForms.Sample.exe", "Loupe サンプル (WinForms)", "再描画を要求")]
    [InlineData("EsUtil.Feature/Marquee/WinForms/sample", "EsUtil.Feature.Marquee.WinForms.Sample.exe", "Marquee サンプル (WinForms)", "選択をクリア")]
    [InlineData("EsUtil.Feature/StyledText/WinForms/sample", "EsUtil.Feature.StyledText.WinForms.Sample.exe", "StyledText サンプル (WinForms)", "編集を開始")]
    [InlineData("EsUtil.Feature/TextRecognition/WinForms/sample", "EsUtil.Feature.TextRecognition.WinForms.Sample.exe", "TextRecognition サンプル (WinForms)", "全選択")]
    [InlineData("EsUtil.Feature/Thumbnail/WinForms/sample", "EsUtil.Feature.Thumbnail.WinForms.Sample.exe", "Thumbnail サンプル (WinForms)", "追加")]
    [InlineData("EsUtil.Feature/ZoomView/WinForms/sample", "EsUtil.Feature.ZoomView.WinForms.Sample.exe", "ZoomView サンプル (WinForms)", "ズームイン（ZoomIn）")]
    internal void FlaUI_UIA2_Sample_起動して主要操作を実行する(
        string sampleDirectory,
        string executableName,
        string windowTitle,
        string elementName)
    {
        using var automation = FlaUiWinFormsUia2Automation.Create(sampleDirectory, executableName);
        Assert.Contains(windowTitle, automation.Window.Title, StringComparison.Ordinal);
        automation.ClickByText(elementName);
        Assert.True(automation.Window.IsAvailable);
    }
}
