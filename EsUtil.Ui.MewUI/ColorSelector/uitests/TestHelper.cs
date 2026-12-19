using Aprillz.MewUI;

namespace EsUtil.Ui.MewUI.ColorSelector.Tests;

/// <summary>UI 操作テストの土台（MewUI の Win32 プラットフォームと描画バックエンドの登録）。</summary>
/// <remarks>
/// <b>サンプルと同じ構成にする</b>: ウィンドウを表示するテストは、プラットフォーム ホスト（<c>Win32Platform</c>）と
/// 描画バックエンド（<c>Direct2DBackend</c>）の登録を要求する。<br/>
/// 登録は 1 プロセスに 1 回だけ行う（バックエンドはプロセス内で 1 つだけ許可される）。
/// </remarks>
internal static class TestHelper
{
    /// <summary>登録済みかどうか。</summary>
    private static bool s_registered;

    /// <summary>テストの実行前にプラットフォーム ホストと描画バックエンドを登録する。</summary>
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
