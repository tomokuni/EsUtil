using EsUtil.Platform.Core.Window;
using Windows.Win32;
using Windows.Win32.Foundation;

namespace EsUtil.Platform.Core.Native.Win;

/// <summary>枠を持たないウィンドウの移動・サイズ変更を OS のドラッグ ループへ委ねる操作を単一所有する。</summary>
/// <remarks>
/// <b>OS に任せる</b>: 枠を持たないウィンドウは OS が移動・リサイズを提供しないため、
/// マウス キャプチャを解放してから <c>WM_NCLBUTTONDOWN</c> を送り、OS のドラッグ ループを開始する
/// （自前でマウスを追跡するより、スナップ・最大化・マルチモニタ対応が OS と一致する）。<br/>
/// <b>戻り値</b>: <c>BeginDrag</c> はドラッグ ループが終わるまで戻らない（呼び出しスレッドが UI スレッドであること）。<br/>
/// <b>宣言は CsWin32 が生成する</b>（<c>NativeMethods.txt</c> の <c>ReleaseCapture</c> / <c>SendMessage</c> / <c>WM_NCLBUTTONDOWN</c> / <c>HT*</c>）。
/// </remarks>
public static class WinWindowDrag
{
    /// <summary>クライアント領域を表すヒットテスト結果（<c>HTCLIENT</c>）。</summary>
    public const int HtClient = (int)PInvoke.HTCLIENT;

    /// <summary>タイトルバー（ドラッグ移動）を表すヒットテスト結果（<c>HTCAPTION</c>）。</summary>
    public const int HtCaption = (int)PInvoke.HTCAPTION;

    /// <summary>左辺を表すヒットテスト結果（<c>HTLEFT</c>）。</summary>
    public const int HtLeft = (int)PInvoke.HTLEFT;

    /// <summary>右辺を表すヒットテスト結果（<c>HTRIGHT</c>）。</summary>
    public const int HtRight = (int)PInvoke.HTRIGHT;

    /// <summary>上辺を表すヒットテスト結果（<c>HTTOP</c>）。</summary>
    public const int HtTop = (int)PInvoke.HTTOP;

    /// <summary>左上角を表すヒットテスト結果（<c>HTTOPLEFT</c>）。</summary>
    public const int HtTopLeft = (int)PInvoke.HTTOPLEFT;

    /// <summary>右上角を表すヒットテスト結果（<c>HTTOPRIGHT</c>）。</summary>
    public const int HtTopRight = (int)PInvoke.HTTOPRIGHT;

    /// <summary>下辺を表すヒットテスト結果（<c>HTBOTTOM</c>）。</summary>
    public const int HtBottom = (int)PInvoke.HTBOTTOM;

    /// <summary>左下角を表すヒットテスト結果（<c>HTBOTTOMLEFT</c>）。</summary>
    public const int HtBottomLeft = (int)PInvoke.HTBOTTOMLEFT;

    /// <summary>右下角を表すヒットテスト結果（<c>HTBOTTOMRIGHT</c>）。</summary>
    public const int HtBottomRight = (int)PInvoke.HTBOTTOMRIGHT;

    /// <summary>指定したヒットテスト結果で、ウィンドウの移動またはリサイズを開始する。</summary>
    /// <param name="handle">対象ウィンドウのハンドル。</param>
    /// <param name="hitTest">開始する操作のヒットテスト結果（<see cref="HtCaption"/> など）。</param>
    /// <remarks>
    /// <b>先にマウス キャプチャを解放する</b>: 解放しないと OS がドラッグを開始できない。<br/>
    /// 戻らない操作である（OS のドラッグ ループが終わるまで戻らない）。
    /// </remarks>
    public static void BeginDrag(EsPlatformHandle handle, int hitTest)
    {
        _ = PInvoke.ReleaseCapture();
        _ = PInvoke.SendMessage(new HWND(handle.Handle), PInvoke.WM_NCLBUTTONDOWN, new WPARAM((nuint)hitTest), default);
    }
}
