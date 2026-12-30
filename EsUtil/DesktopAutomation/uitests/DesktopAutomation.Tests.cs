using FlaUI.Core;
using FlaUI.UIA2;
using FlaUI.UIA3;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Windows;
using Xunit;

namespace EsUtil.DesktopAutomation.Tests;

/// <summary>EsUtil のLoupeサンプルをFlaUIとAppium WinCoreで実デスクトップ操作するテスト。</summary>
[Trait("Category", "UI")]
public sealed class DesktopAutomationTests
{
    private const string FlaUiEnvironmentVariable = "ESUTIL_DESKTOP_FLAUI";
    private const string WinCoreEnvironmentVariable = "ESUTIL_DESKTOP_WINCORE";

    [Fact]
    internal void FlaUi_UIA2_WinFormsLoupeサンプルを起動できる()
    {
        Assert.SkipUnless(
            Environment.GetEnvironmentVariable(FlaUiEnvironmentVariable) == "1",
            "実デスクトップのFlaUIテストを有効にするには ESUTIL_DESKTOP_FLAUI=1 を設定する");

        using var app = Application.Launch(FindSampleExecutable("EsUtil.Ui.WinForms.Loupe.Sample.exe"));
        try
        {
            using var automation = new UIA2Automation();
            var window = app.GetMainWindow(automation, TimeSpan.FromSeconds(10));

            Assert.NotNull(window);
            Assert.True(window.IsAvailable);
            Assert.Contains("Loupe", window.Title, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            app.Kill();
        }
    }

    [Theory]
    [InlineData("EsUtil.Ui.AvaloniaUI.Loupe.Sample.exe", "AvaloniaUI")]
    [InlineData("EsUtil.Ui.MewUI.Loupe.Sample.exe", "MewUI")]
    [InlineData("EsUtil.Ui.WinUI3.Loupe.Sample.exe", "WinUI 3")]
    internal void FlaUi_UIA3_Loupeサンプルを起動できる(string fileName, string uiName)
    {
        Assert.SkipUnless(
            Environment.GetEnvironmentVariable(FlaUiEnvironmentVariable) == "1",
            "実デスクトップのFlaUIテストを有効にするには ESUTIL_DESKTOP_FLAUI=1 を設定する");

        using var app = Application.Launch(FindSampleExecutable(fileName));
        try
        {
            using var automation = new UIA3Automation();
            var window = app.GetMainWindow(automation, TimeSpan.FromSeconds(10));

            Assert.NotNull(window);
            Assert.True(window.IsAvailable);
            Assert.Contains("Loupe", window.Title, StringComparison.OrdinalIgnoreCase);
            Assert.Contains(uiName, window.Title, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            app.Kill();
        }
    }

    [Theory]
    [InlineData("EsUtil.Ui.WinForms.Loupe.Sample.exe")]
    [InlineData("EsUtil.Ui.AvaloniaUI.Loupe.Sample.exe")]
    [InlineData("EsUtil.Ui.MewUI.Loupe.Sample.exe")]
    [InlineData("EsUtil.Ui.WinUI3.Loupe.Sample.exe")]
    internal void Appium_WinCore_Loupeサンプルへ接続できる(string fileName)
    {
        Assert.SkipUnless(
            Environment.GetEnvironmentVariable(WinCoreEnvironmentVariable) == "1",
            "実デスクトップのWinCoreテストを有効にするには ESUTIL_DESKTOP_WINCORE=1 を設定する");

        var options = new AppiumOptions
        {
            PlatformName = "Windows",
            AutomationName = "Wincore",
            App = FindSampleExecutable(fileName),
        };

        using var driver = new WincoreDriver(new Uri("http://127.0.0.1:4723"), options);
        try
        {
            Assert.False(string.IsNullOrWhiteSpace(driver.PageSource));
        }
        finally
        {
            driver.CloseApp();
        }
    }

    private static string FindSampleExecutable(string fileName)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidates = Directory.GetFiles(
                directory.FullName,
                fileName,
                SearchOption.AllDirectories);
            var candidate = candidates.FirstOrDefault(
                path => path.Contains("\\bin\\Debug\\", StringComparison.OrdinalIgnoreCase));

            candidate ??= candidates.FirstOrDefault(
                path => path.Contains("\\bin\\Release\\", StringComparison.OrdinalIgnoreCase));

            if (candidate is not null)
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(
            $"Loupeサンプルの実行ファイルが見つかりません: {fileName}",
            fileName);
    }
}
