using Avalonia;
using Avalonia.Headless;

[assembly: AvaloniaTestApplication(typeof(EsUtil.Ui.AvaloniaUI.StyledText.Tests.TestAppBuilder))]
[assembly: AvaloniaTestIsolation(AvaloniaTestIsolationLevel.PerAssembly)]
[assembly: Xunit.TestFramework(typeof(EsUtil.Ui.AvaloniaUI.StyledText.Tests.AvaloniaTestFramework))]

namespace EsUtil.Ui.AvaloniaUI.StyledText.Tests;

/// <summary>Avaloniaヘッドレステスト用のアプリケーションビルダー。</summary>
public static class TestAppBuilder
{
    /// <summary>Avaloniaヘッドレステスト用のAppBuilderを構成する。</summary>
    /// <returns>構成済みのAppBuilder。</returns>
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<Application>()
        .UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
