using Avalonia;
using Avalonia.Headless;



[assembly: AvaloniaTestApplication(typeof(EsUtil.Feature.Annotation.AvaloniaUI.Tests.TestAppBuilder))]
[assembly: AvaloniaTestIsolation(AvaloniaTestIsolationLevel.PerAssembly)]
[assembly: Xunit.TestFramework(typeof(EsUtil.Feature.Annotation.AvaloniaUI.Tests.AvaloniaTestFramework))]

namespace EsUtil.Feature.Annotation.AvaloniaUI.Tests;

/// <summary>Avalonia ヘッドレステストのアプリケーションビルダー（アセンブリ属性方式）。</summary>
/// <remarks>
/// <c>[Fact]</c> のテストは本クラスが提供する AppBuilder で Avalonia を初期化する。<br/>
/// Skia を有効化することで <c>RenderTargetBitmap</c> の描画と <c>WriteableBitmap</c> の画素操作が利用可能になる。
/// </remarks>
public static class TestAppBuilder
{
    /// <summary>Avalonia アプリケーションビルダーを構成する。</summary>
    /// <returns>構成済みの AppBuilder。</returns>
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<Application>()
        .UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions());
}
