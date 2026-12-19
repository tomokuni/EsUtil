using EsUtil.Platform.Core.Coord;
using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Ui.WinForms.Interop.Coord;

/// <summary>WinForms コントロールのローカル DIP と画面物理座標を相互変換する。</summary>
/// <remarks>
/// WinForms のクライアント座標は物理ピクセルのため、DPI の換算を本クラスへ集約する。
/// 呼び出し側はコントロールの <see cref="Control.DeviceDpi"/> を与えるだけでよい。
/// </remarks>
public static class ScreenConverter
{
    /// <summary>コントロールのローカル DIP を画面物理座標へ変換する。</summary>
    public static EsPointInt LocalDipToScreen(Control source, EsPoint local, double scaling)
    {
        ArgumentNullException.ThrowIfNull(source);

        var factor = DpiScaler.NormalizeScaling(scaling);
        var physical = new Point(
            DpiScaler.ScaleToPixel(local.X, factor),
            DpiScaler.ScaleToPixel(local.Y, factor));
        return source.PointToScreen(physical).ToEsPointInt();
    }

    /// <summary>画面物理座標をコントロールのローカル DIP へ変換する。</summary>
    public static EsPoint ScreenToLocalDip(Control source, EsPointInt screen, double scaling)
    {
        ArgumentNullException.ThrowIfNull(source);

        var local = source.PointToClient(new Point(screen.X, screen.Y));
        var factor = DpiScaler.NormalizeScaling(scaling);
        return new EsPoint(
            DpiScaler.ToDip(local.X, factor),
            DpiScaler.ToDip(local.Y, factor));
    }
}
