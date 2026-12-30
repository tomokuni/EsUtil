using Aprillz.MewUI;
using EsUtil.Feature.TextRecognition.MewUI.Sample.Views;

namespace EsUtil.Feature.TextRecognition.MewUI.Sample;

/// <summary>サンプルアプリケーションのエントリポイント。</summary>
/// <remarks>
/// <b>必須の初期化</b>:<br/>
/// 1. <c>DpiHelper.EnablePerMonitorDpiAwareness()</c>（DPI 対応）<br/>
/// 2. <c>Direct2DBackend.Register()</c> / <c>Win32Platform.Register()</c>（描画バックエンドとプラットフォームホストの明示登録）
/// </remarks>
internal static class Program
{
    /// <summary>サンプルアプリケーションを起動する。</summary>
    /// <param name="args">起動引数（先頭が画像のパス）。</param>
    [STAThread]
    private static void Main(string[] args)
    {
        DpiHelper.EnablePerMonitorDpiAwareness();
        Direct2DBackend.Register();
        Win32Platform.Register();

        Application.Run(MainWindow.Create(args));
    }
}