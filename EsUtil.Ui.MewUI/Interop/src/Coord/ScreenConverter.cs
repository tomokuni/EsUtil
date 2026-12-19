using Aprillz.MewUI;
using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Ui.MewUI.Interop.Coord;

/// <summary>ウィンドウのローカル DIP と画面物理座標を相互変換する。</summary>
/// <remarks>
/// <c>Window.ClientToScreen</c> / <c>Window.ScreenToClient</c> をこのクラスへ集約し、
/// コントロールごとに座標変換の式と丸めを書き写さない。
/// </remarks>
public static class ScreenConverter
{
    /// <summary>ウィンドウのクライアントローカル DIP を画面物理座標へ変換する。</summary>
    /// <param name="window">座標変換の基準になるウィンドウ。</param>
    /// <param name="local">ウィンドウのクライアントローカル DIP。</param>
    /// <returns>画面物理座標。</returns>
    public static EsPointInt LocalDipToScreen(Window window, EsPoint local)
    {
        ArgumentNullException.ThrowIfNull(window);

        return window.ClientToScreen(local.ToMewUIPoint()).ToEsPointInt();
    }

    /// <summary>画面物理座標をウィンドウのクライアントローカル DIP へ変換する。</summary>
    /// <param name="window">座標変換の基準になるウィンドウ。</param>
    /// <param name="screen">画面物理座標。</param>
    /// <returns>ウィンドウのクライアントローカル DIP。</returns>
    public static EsPoint ScreenToLocalDip(Window window, EsPointInt screen)
    {
        ArgumentNullException.ThrowIfNull(window);

        return window.ScreenToClient(screen.ToMewUIPoint()).ToEsPoint();
    }
}
