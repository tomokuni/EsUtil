using FlaUI.Core.AutomationElements;
using FlaUI.UIA3;
using FlaApplication = FlaUI.Core.Application;

namespace EsUtil.Platform.WinForms.Tests;

/// <summary>FlaUI.UIA3でWinFormsサンプルアプリを起動し操作するヘルパー。</summary>
internal sealed class FlaUiWinFormsUia3Automation : IDisposable
{
    private readonly FlaApplication _app;
    private readonly UIA3Automation _automation;

    private FlaUiWinFormsUia3Automation(FlaApplication app, UIA3Automation automation, Window window)
    {
        _app = app;
        _automation = automation;
        Window = window;
    }

    /// <summary>サンプルアプリのメインウィンドウ。</summary>
    public Window Window { get; }

    /// <summary>サンプルアプリを起動する。</summary>
    public static FlaUiWinFormsUia3Automation Create(string sampleDirectory, string executableName)
    {
        var executablePath = FindExecutable(sampleDirectory, executableName);
        var app = FlaApplication.Launch(executablePath);
        var automation = new UIA3Automation();
        var window = app.GetMainWindow(automation, TimeSpan.FromSeconds(20));
        if (window is null)
        {
            automation.Dispose();
            app.Kill();
            app.Dispose();
            throw new InvalidOperationException(
                $"WinFormsサンプル '{executableName}' のメインウィンドウを取得できませんでした。");
        }

        return new FlaUiWinFormsUia3Automation(app, automation, window);
    }

    /// <summary>表示名が一致するボタンを実行する。</summary>
    public void ClickByText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        var button = Window.FindFirstDescendant(cf => cf.ByText(text))?.AsButton();
        if (button is null)
        {
            throw new InvalidOperationException($"要素 '{text}' をFlaUI.UIA3で見つけられませんでした。");
        }

        button.Invoke();
    }

    /// <summary>Automationで取得したウィンドウとサンプルプロセスを破棄する。</summary>
    public void Dispose()
    {
        try
        {
            _app.Close(true);
        }
        finally
        {
            _automation.Dispose();
            _app.Dispose();
        }
    }

    private static string FindExecutable(string sampleDirectory, string executableName)
    {
        var root = FindRepositoryRoot();
        var directoryPath = Path.Combine(root.FullName, sampleDirectory);
        var executablePath = Directory
            .EnumerateFiles(directoryPath, executableName, SearchOption.AllDirectories)
            .FirstOrDefault(path => path.Contains("\\bin\\", StringComparison.OrdinalIgnoreCase));

        if (executablePath is null)
        {
            throw new InvalidOperationException(
                $"サンプルアプリ '{executableName}' が見つかりません。 ビルドを実行してください。");
        }

        return executablePath;
    }

    private static DirectoryInfo FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "EsUtil.slnx"))
                && File.Exists(Path.Combine(directory.FullName, "EsUtil.Ui.WinForms.slnx")))
            {
                return directory;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("EsUtilのリポジトリルートを特定できませんでした。");
    }
}
