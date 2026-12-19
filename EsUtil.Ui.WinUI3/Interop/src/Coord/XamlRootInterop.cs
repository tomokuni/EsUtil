using Microsoft.UI;
using Microsoft.UI.Xaml;

namespace EsUtil.Ui.WinUI3.Interop.Coord;

/// <summary>XAML のルートからウィンドウ（<c>HWND</c>）を解決する。</summary>
/// <remarks>
/// <b>P/Invoke を持たない</b>: WinRT の <see cref="Microsoft.UI.Win32Interop"/> だけを使う。<br/>
/// <b>呼び出し</b>: ウィンドウの生成後（XAML のルートが確定した後）に、UI スレッドから呼ぶ。
/// </remarks>
public static class XamlRootInterop
{
    /// <summary>XAML のルートが属するウィンドウのハンドルを解決する。</summary>
    /// <param name="root">XAML のルート。 null 不可。</param>
    /// <param name="windowHandle">解決したウィンドウ ハンドル。 解決できない場合は <see cref="IntPtr.Zero"/>。</param>
    /// <returns>解決できた場合は true。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="root"/> が null の場合。</exception>
    public static bool TryGetWindowHandle(XamlRoot root, out IntPtr windowHandle)
    {
        ArgumentNullException.ThrowIfNull(root);

        return TryGetWindowHandle(root.ContentIslandEnvironment.AppWindowId, out windowHandle);
    }

    /// <summary>ウィンドウ ID からウィンドウのハンドルを解決する。</summary>
    /// <param name="windowId">XAML のルートが属するウィンドウの ID。</param>
    /// <param name="windowHandle">解決したウィンドウ ハンドル。 解決できない場合は <see cref="IntPtr.Zero"/>。</param>
    /// <returns>解決できた場合は true。</returns>
    public static bool TryGetWindowHandle(WindowId windowId, out IntPtr windowHandle)
    {
        windowHandle = Microsoft.UI.Win32Interop.GetWindowFromWindowId(windowId);
        return windowHandle != IntPtr.Zero;
    }
}
