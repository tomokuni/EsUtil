using Avalonia;
using Avalonia.Headless;

[assembly: AvaloniaTestApplication(typeof(EsUtil.Feature.StyledText.AvaloniaUI.Tests.TestAppBuilder))]
[assembly: AvaloniaTestIsolation(AvaloniaTestIsolationLevel.PerAssembly)]
[assembly: Xunit.TestFramework(typeof(EsUtil.Feature.StyledText.AvaloniaUI.Tests.AvaloniaTestFramework))]

namespace EsUtil.Feature.StyledText.AvaloniaUI.Tests;

/// <summary>Avaloniaヘッドレステスト用のアプリケーションビルダー。</summary>
public static class TestAppBuilder
{
    /// <summary>Avaloniaヘッドレステスト用のAppBuilderを構成する。</summary>
    /// <returns>構成済みのAppBuilder。</returns>
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<Application>()
        .UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
