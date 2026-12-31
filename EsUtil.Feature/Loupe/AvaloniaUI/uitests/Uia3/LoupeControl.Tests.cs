using FlaUI.Core.AutomationElements;
using FlaUI.UIA3;
using Xunit;
using FlaApplication = FlaUI.Core.Application;

namespace EsUtil.Feature.Loupe.AvaloniaUI.Tests;

/// <summary>FlaUI.UIA3のAvaloniaUIデスクトップ補完テスト。</summary>
public sealed class LoupeControlTests
{
    /// <summary>サンプルウィンドウと再描画ボタンをUIA3で操作できることを検証する。</summary>
    [Fact]
    internal void FlaUI_UIA3でサンプルを起動して再描画を要求する()
    {
        var executablePath = FindSampleExecutable(
            "EsUtil.Feature/Loupe/AvaloniaUI/sample",
            "EsUtil.Feature.Loupe.AvaloniaUI.Sample.exe");

        using var app = FlaApplication.Launch(executablePath);
        using var automation = new UIA3Automation();
        var window = app.GetMainWindow(automation, TimeSpan.FromSeconds(20));

        Assert.NotNull(window);
        Assert.Contains("Loupe サンプル (AvaloniaUI)", window.Title, StringComparison.Ordinal);
        var button = window.FindFirstDescendant(cf => cf.ByText("再描画を要求"))?.AsButton();
        Assert.NotNull(button);
        button.Invoke();
        Assert.True(window.IsAvailable);
        app.Close(true);
    }

    private static string FindSampleExecutable(string sampleDirectory, string executableName)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "EsUtil.slnx"))
                && File.Exists(Path.Combine(directory.FullName, "EsUtil.Ui.AvaloniaUI.slnx")))
            {
                break;
            }

            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        var directoryPath = Path.Combine(directory.FullName, sampleDirectory);
        var executablePath = Directory
            .EnumerateFiles(directoryPath, executableName, SearchOption.AllDirectories)
            .FirstOrDefault(path => path.Contains("\\bin\\", StringComparison.OrdinalIgnoreCase));
        Assert.True(executablePath is not null, $"サンプルアプリ '{executableName}' が見つかりません。");
        return executablePath!;
    }
}
