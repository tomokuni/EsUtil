using Aprillz.MewUI;

namespace EsUtil.Ui.MewUI.Annotation.Tests;

/// <summary>UI 操作テストの土台（MewUI の Win32 プラットフォームと描画バックエンドの登録）。</summary>
internal static class TestHelper
{
    private static bool s_registered;

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Initialize()
    {
        if (s_registered)
        {
            return;
        }

        Direct2DBackend.Register();
        Win32Platform.Register();
        s_registered = true;
    }
}
