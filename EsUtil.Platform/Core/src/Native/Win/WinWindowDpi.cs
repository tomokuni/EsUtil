using EsUtil.Platform.Core.Window;
using Windows.Win32;
using Windows.Win32.Foundation;

namespace EsUtil.Platform.Core.Native.Win;

/// <summary>ウィンドウの DPI（<c>GetDpiForWindow</c>）を照会する。</summary>
/// <remarks>
/// <b>用途</b>: UI フレームワークがウィンドウの表示倍率を公開しない・単位が異なる場合に、ウィンドウの DPI を直接読む。<br/>
/// <b>無効なハンドル</b>: 0 を渡した場合は基準の DPI（96）を返す（例外にしない）。<br/>
/// <b>宣言は CsWin32 が生成する</b>（<c>NativeMethods.txt</c> の <c>GetDpiForWindow</c>）。
/// </remarks>
public static class WinWindowDpi
{
    /// <summary>基準の DPI（96 = 表示倍率 100%）。</summary>
    public const uint StandardDpi = 96;

    /// <summary>ウィンドウの DPI を取得する。</summary>
    /// <param name="handle">対象ウィンドウのハンドル。 0 の場合は基準の DPI を返す。</param>
    /// <returns>DPI（例: 96 / 120 / 144）。 取得できない場合は基準の DPI（96）。</returns>
    public static uint GetDpi(EsPlatformHandle handle)
    {
        if (!handle.IsValid)
        {
            return StandardDpi;
        }

        var dpi = PInvoke.GetDpiForWindow(new HWND(handle.Handle));
        return dpi == 0 ? StandardDpi : dpi;
    }

    /// <summary>ウィンドウの表示倍率（DPI ÷ 96）を取得する。</summary>
    /// <param name="handle">対象ウィンドウのハンドル。 0 の場合は 1.0 を返す。</param>
    /// <returns>表示倍率（1.0 = 100%）。</returns>
    public static double GetScaling(EsPlatformHandle handle) => GetDpi(handle) / (double)StandardDpi;
}
