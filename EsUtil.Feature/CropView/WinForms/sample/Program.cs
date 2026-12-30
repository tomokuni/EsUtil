using EsUtil.Feature.CropView.WinForms.Sample.Views;

namespace EsUtil.Feature.CropView.WinForms.Sample;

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