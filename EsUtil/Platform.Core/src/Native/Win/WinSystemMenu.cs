using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Window;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace EsUtil.Platform.Core.Native.Win;

/// <summary>Windows 標準のウィンドウ システムメニューを表示します。</summary>
/// <remarks>
/// システムメニューの取得・前面化・選択コマンドの送信を一つのWindows実装へ集約します。
/// メニューを表示できない場合は例外にせず falseを返します。
/// </remarks>
public static class WinSystemMenu
{
    /// <summary>標準システムメニューを表示し、選択された操作を実行します。</summary>
    /// <param name="handle">対象ウィンドウの識別子。</param>
    /// <param name="screenPoint">表示位置（画面物理ピクセル）。省略時はカーソル位置。</param>
    /// <returns>メニューの表示を開始できた場合、または選択を送れた場合は <see langword="true"/>。</returns>
    public static unsafe bool TryShow(
        EsPlatformHandle handle,
        EsPointInt? screenPoint = null)
    {
        if (!handle.IsValid)
        {
            return false;
        }

        var hwnd = new HWND(handle.Handle);
        var menu = PInvoke.GetSystemMenu(hwnd, false);
        if (menu.IsNull)
        {
            return false;
        }

        EsPointInt point;
        if (screenPoint is { } specified)
        {
            point = specified;
        }
        else
        {
            var cursorService = new WinCursorService();
            if (!cursorService.TryGetCursorScreenPoint(out point))
            {
                return false;
            }
        }

        if (!PInvoke.SetForegroundWindow(hwnd))
        {
            return false;
        }
        var command = PInvoke.TrackPopupMenu(
            menu,
            TRACK_POPUP_MENU_FLAGS.TPM_RIGHTBUTTON | TRACK_POPUP_MENU_FLAGS.TPM_RETURNCMD,
            point.X,
            point.Y,
            0,
            hwnd,
            null);

        // TrackPopupMenu の後に前面ウィンドウへ WM_NULL を送ると、次回のシステムメニュー表示で
        // 前回の前面化状態を引き継いだまま閉じてしまうことを防ぐ。
        _ = PInvoke.PostMessage(hwnd, PInvoke.WM_NULL, default, default);

        if (command.Value == 0)
        {
            return true;
        }

        return PInvoke.PostMessage(
            hwnd,
            PInvoke.WM_SYSCOMMAND,
            (nuint)command.Value,
            default);
    }
}
