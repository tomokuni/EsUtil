using EsUtil.Platform.Core.Window;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace EsUtil.Platform.Core.Native.Win;

/// <summary>シェル タスク バー（プライマリ・セカンダリ）のウィンドウを隠す・戻す操作を単一所有する。</summary>
/// <remarks>
/// <b>用途</b>: 画面全体を覆う最前面のオーバーレイを表示する間、タスク バーの明滅を抑えるために使う
/// （タスク バーを隠すと前面関係の争いが起きない。 隠したタスク バーは撮影画像に写っているため見た目も変わらない）。<br/>
/// <b>戻すときはアクティブ化しない</b>: <c>SW_SHOWNOACTIVATE</c> で表示する（オーバーレイのフォーカスを奪わない）。<br/>
/// <b>宣言は CsWin32 が生成する</b>（<c>NativeMethods.txt</c> の <c>FindWindowW</c> / <c>FindWindowExW</c> / <c>ShowWindow</c>）。
/// </remarks>
public static class WinTaskbar
{
    /// <summary>プライマリ モニターのタスク バーのウィンドウ クラス名。</summary>
    private const string PrimaryTrayClass = "Shell_TrayWnd";

    /// <summary>セカンダリ モニターのタスク バーのウィンドウ クラス名。</summary>
    private const string SecondaryTrayClass = "Shell_SecondaryTrayWnd";

    /// <summary>見つかったタスク バーのウィンドウ ハンドルを列挙する。</summary>
    /// <returns>プライマリとセカンダリのタスク バーのハンドル（存在するものだけ）。</returns>
    public static unsafe IReadOnlyList<EsPlatformHandle> FindAll()
    {
        var handles = new List<EsPlatformHandle>(capacity: 2);

        var primary = PInvoke.FindWindow(PrimaryTrayClass, null);
        if (!primary.IsNull)
        {
            handles.Add(new EsPlatformHandle((nint)primary.Value));
        }

        // セカンダリ モニターのタスク バーは複数あるため、見つかる限りたどる
        HWND secondary = default;
        while (true)
        {
            secondary = PInvoke.FindWindowEx(new HWND(), secondary, SecondaryTrayClass, null);
            if (secondary.IsNull)
            {
                return handles;
            }

            handles.Add(new EsPlatformHandle((nint)secondary.Value));
        }
    }

    /// <summary>すべてのタスク バーを隠す。</summary>
    /// <returns>実際に隠したタスク バーのハンドル（呼び出し前に表示されていたもの）。</returns>
    public static IReadOnlyList<EsPlatformHandle> HideAll()
    {
        var hidden = new List<EsPlatformHandle>(capacity: 2);
        foreach (var handle in FindAll())
        {
            // ShowWindow の戻り値は「呼び出し前に表示されていたか」。 隠したものだけを返す
            if (PInvoke.ShowWindow(new HWND(handle.Handle), SHOW_WINDOW_CMD.SW_HIDE))
            {
                hidden.Add(handle);
            }
        }

        return hidden;
    }

    /// <summary>指定したタスク バーをアクティブ化せずに表示へ戻す。</summary>
    /// <param name="handles">表示へ戻すタスク バーのハンドル。 null 不可。</param>
    /// <exception cref="ArgumentNullException"><paramref name="handles"/> が null の場合。</exception>
    public static void ShowAll(IEnumerable<EsPlatformHandle> handles)
    {
        ArgumentNullException.ThrowIfNull(handles);

        foreach (var handle in handles)
        {
            _ = PInvoke.ShowWindow(new HWND(handle.Handle), SHOW_WINDOW_CMD.SW_SHOWNOACTIVATE);
        }
    }
}
