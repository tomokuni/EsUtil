using EsUtil.Platform.Core.Coord;
using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Ui.WinForms.Interop.Coord;

/// <summary>WinForms コントロールのローカル DIP と画面物理座標を相互変換する。</summary>
/// <remarks>
/// WinForms のクライアント座標は物理ピクセルのため、DPI スケール係数による DIP / 物理ピクセルの換算を本クラスへ集約する。
/// 呼び出し側は 1.0 = 96 DPI のスケール係数を与える。
/// </remarks>
public static class ScreenConverter
{
    /// <summary>コントロールのローカル DIP を画面物理座標へ変換する。</summary>
    /// <param name="source">座標変換の基準になるコントロール。</param>
    /// <param name="local">コントロールのローカル DIP。</param>
    /// <param name="scaling">表示倍率（1.0 = 96 DPI）。</param>
    /// <returns>画面物理座標。</returns>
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
    /// <param name="source">座標変換の基準になるコントロール。</param>
    /// <param name="screen">画面物理座標。</param>
    /// <param name="scaling">表示倍率（1.0 = 96 DPI）。</param>
    /// <returns>コントロールのローカル DIP。</returns>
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
