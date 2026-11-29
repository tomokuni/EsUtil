using System.Runtime.InteropServices;

namespace EsUtil.Ui.WinForms.Interop.Native;

/// <summary>前面のウィンドウ（user32.dll）の呼び出しを単一所有する。</summary>
/// <remarks>
/// <b>プラットフォーム固有の宣言を機能のソースへ置かない</b>: P/Invoke は本フォルダーが単一所有し、
/// 機能側は意味のある操作（<see cref="IsForegroundOwnedPopup"/> 等）だけを呼ぶ。
/// </remarks>
internal static class WindowInterop
{
    /// <summary>前面のウィンドウが指定のプロセスのポップアップかどうかを調べる。</summary>
    /// <param name="processId">調べるプロセスの識別子。</param>
    /// <returns>前面のウィンドウがそのプロセスのポップアップの場合は <see langword="true"/>。</returns>
    /// <remarks>
    /// <b>ポップアップでもフォーカスは移る</b>: 一覧やメニューのような別のウィンドウが開くとフォーカスは
    /// そこへ移る。 ポップアップは所有ウィンドウを持つため、メインのウィンドウ（所有なし）と区別できる。
    /// </remarks>
    internal static bool IsForegroundOwnedPopup(uint processId)
    {
        var foreground = GetForegroundWindow();
        if (foreground == IntPtr.Zero)
        {
            return false;
        }

        _ = GetWindowThreadProcessId(foreground, out var owner);
        return owner == processId && GetWindow(foreground, GwOwner) != IntPtr.Zero;
    }

    /// <summary>所有ウィンドウを取得するコマンド（<see cref="GetWindow"/>）。</summary>
    private const uint GwOwner = 4;

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern IntPtr GetWindow(IntPtr hWnd, uint command);
}
