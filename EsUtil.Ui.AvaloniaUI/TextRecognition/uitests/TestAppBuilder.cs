using Avalonia;
using Avalonia.Headless;
using EsUtil.Ui.AvaloniaUI.TextRecognition.Tests;

[assembly: AvaloniaTestApplication(typeof(TestAppBuilder))]

namespace EsUtil.Ui.AvaloniaUI.TextRecognition.Tests;

/// <summary>Avalonia ヘッドレステストのアプリケーションビルダー（アセンブリ属性方式）。</summary>
/// <remarks>
/// <c>[AvaloniaFact]</c> のテストは本クラスが提供する AppBuilder で Avalonia を初期化する
/// （<see cref="Avalonia.Headless.AvaloniaTestApplicationAttribute"/> アセンブリ属性）。<br/>
/// <b>Skia を有効化し、ヘッドレス描画を無効化する</b>（<c>UseHeadlessDrawing = false</c>）ことで、
/// 実際の Skia の描画（矩形・文字）と画素の読み戻しが動作する。
/// </remarks>
public static class TestAppBuilder
{
    /// <summary>Avalonia ヘッドレステスト用の AppBuilder を構成する。</summary>
    /// <returns>構成済みの AppBuilder。</returns>
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<Application>()
        .UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
