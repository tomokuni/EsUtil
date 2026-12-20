using EsUtil.Ui.WinForms.SelectionOverlay.Sample.Views;

namespace EsUtil.Ui.WinForms.SelectionOverlay.Sample;

/// <summary>サンプルアプリケーションのエントリポイント。</summary>
internal static class Program
{
    /// <summary>アプリケーションを起動する。</summary>
    [STAThread]
    private static void Main()
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        Application.Run(MainForm.Create());
    }
}