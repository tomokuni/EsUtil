using Avalonia;
using Avalonia.Headless;

[assembly: AvaloniaTestApplication(typeof(EsUtil.Ui.AvaloniaUI.CropView.Tests.TestAppBuilder))]
[assembly: AvaloniaTestIsolation(AvaloniaTestIsolationLevel.PerAssembly)]
[assembly: Xunit.TestFramework(typeof(EsUtil.Ui.AvaloniaUI.CropView.Tests.AvaloniaTestFramework))]

namespace EsUtil.Ui.AvaloniaUI.CropView.Tests;

/// <summary>Avalonia ヘッドレステストのアプリケーションビルダー（アセンブリ属性方式）。</summary>
public static class TestAppBuilder
{
    /// <summary>Avalonia ヘッドレステスト用の AppBuilder を構成する。</summary>
    /// <returns>構成済みの AppBuilder。</returns>
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<Application>()
        .UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
