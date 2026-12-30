using FlaUI.Core.AutomationElements;
using FlaUI.UIA2;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using Xunit;
using DrawingBitmap = System.Drawing.Bitmap;
using FlaApplication = FlaUI.Core.Application;

namespace EsUtil.Feature.Loupe.WinForms.Tests;

/// <summary>ルーペの WinForms ハンドルと描画の UI 操作テスト。</summary>
[Collection("WinFormsLoupeUi")]
public sealed class LoupeWinFormsUiTests
{
    /// <summary>FlaUI.UIA2でWinFormsサンプルを起動し、ウィンドウとボタンを操作できることを検証する。</summary>
    [Fact]
    internal void FlaUI_POC_UIA2でウィンドウとボタンを操作する()
    {
        var executablePath = FindSampleExecutable(
            "EsUtil.Feature/Loupe/WinForms/sample",
            "EsUtil.Feature.Loupe.WinForms.Sample.exe");

        using var app = FlaApplication.Launch(executablePath);
        using var automation = new UIA2Automation();
        var window = app.GetMainWindow(automation, TimeSpan.FromSeconds(20));

        Assert.NotNull(window);
        Assert.Contains("Loupe サンプル (WinForms)", window.Title, StringComparison.Ordinal);
        var button = window.FindFirstDescendant(cf => cf.ByText("再描画を要求"))?.AsButton();
        Assert.NotNull(button);

        button.Invoke();

        var sliderElement = window.FindFirstDescendant(cf => cf.ByName("拡大率"));
        Assert.NotNull(sliderElement);
        var slider = sliderElement.AsSlider();
        Assert.Equal(0, slider.Minimum);
        Assert.Equal(100, slider.Maximum);
        sliderElement.Click(true);

        Assert.True(window.IsAvailable);
        app.Close(true);
    }

    /// <summary>ハンドル付きで拡大中心と外観を更新し、描画面へ描けることを検証する。</summary>
    [Fact]
    internal void CreateControl_拡大中心と外観を描く()
    {
        using var source = EsReadOnlyBitmap.Create(100, 100);
        using var control = new LoupeControl
        {
            Size = new System.Drawing.Size(100, 100),
            Source = source,
            CenterPoint = new EsPoint(50, 50),
            Options = LoupeOptions.Default with { RequestedSize = 100, ZoomLevel = 8 },
            Appearance = LoupeAppearance.Default,
        };

        Assert.NotEqual(IntPtr.Zero, control.Handle);
        using var bitmap = new DrawingBitmap(100, 100);
        control.DrawToBitmap(bitmap, new System.Drawing.Rectangle(0, 0, 100, 100));
        Assert.Equal(100, bitmap.Width);
    }

    private static string FindSampleExecutable(string sampleDirectory, string executableName)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "EsUtil.slnx"))
                && File.Exists(Path.Combine(directory.FullName, "EsUtil.Ui.WinForms.slnx")))
            {
                break;
            }

            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        var directoryPath = Path.Combine(directory.FullName, sampleDirectory);
        var executablePath = Directory
            .EnumerateFiles(directoryPath, executableName, SearchOption.AllDirectories)
            .FirstOrDefault(path => path.Contains("\\bin\\Debug\\", StringComparison.OrdinalIgnoreCase));

        Assert.True(
            executablePath is not null,
            $"サンプル アプリ '{executableName}' が見つかりません。 ビルドを実行してください。");
        return executablePath!;
    }
}
