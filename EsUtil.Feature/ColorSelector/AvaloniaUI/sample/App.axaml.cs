using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using EsUtil.Feature.ColorSelector.AvaloniaUI.Sample.Views;

namespace EsUtil.Feature.ColorSelector.AvaloniaUI.Sample;

/// <summary>サンプルアプリケーションの Application 定義。</summary>
/// <remarks>
/// メインウィンドウを <see cref="MainWindow"/> として表示する。<br/>
/// </remarks>
public partial class App : Application
{
    /// <summary>アプリケーション初期化。 AXAML をロードする。</summary>
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <summary>フレームワーク初期化後の処理。 メインウィンドウを表示する。</summary>
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
