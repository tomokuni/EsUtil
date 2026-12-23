using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Ui.WinForms.Interop;

/// <summary>コア幾何型と GDI+ の座標型を相互変換する。</summary>
/// <remarks>
/// コアロジック（<see cref="EsPoint"/> 等）は UI フレームワークに依存せず、UI 境界でのみ本クラスで変換する。<br/>
/// 変換は拡張メソッドとして提供し、呼び出し側は <c>using EsUtil.Ui.WinForms.Interop;</c> のみで利用できる。<br/>
/// <br/>
/// <b>精度</b>: GDI+ の幾何型（<see cref="PointF"/> / <see cref="SizeF"/> / <see cref="RectangleF"/>）は<b>単精度</b>であるため、<br/>
/// コア型（倍精度）の値を往復させると単精度へ丸められる（整数値と 0.5 刻みの値は損失しない）。<br/>
/// 描画は単精度で行われるため、往復を避けたい場合は UI 側でコア型のまま計算する。<br/>
/// <br/>
/// <b>色を持たない理由</b>: コアの色型は <see cref="System.Drawing.Color"/> そのものであるため、色の変換は不要である<br/>
/// （MewUI 版の色変換は MewUI の色型へ写すためのもの）。
/// </remarks>
public static class EsGeometryInterop
{
    /// <summary><see cref="EsPoint"/> を GDI+ の座標型へ変換する。</summary>
    /// <param name="point">変換元の座標。</param>
    /// <returns>GDI+ の座標（単精度へ丸められる）。</returns>
    public static PointF ToPointF(this EsPoint point) => new((float)point.X, (float)point.Y);

    /// <summary><see cref="EsPoint"/> を GDI+ の整数座標型へ変換する。</summary>
    /// <param name="point">変換元の座標。</param>
    /// <returns>四捨五入した整数座標。</returns>
    /// <remarks>丸め規則は <see cref="EsPointInt.FromEsPoint"/> / <see cref="EsSizeInt.FromEsSize"/> が単一所有する。</remarks>
    public static Point ToPoint(this EsPoint point)
    {
        var rounded = EsPointInt.FromEsPoint(point);
        return new Point(rounded.X, rounded.Y);
    }

    /// <summary>画面物理ピクセルの座標を GDI+ の整数座標型へ変換する。</summary>
    /// <param name="point">画面物理ピクセルの座標。</param>
    /// <returns>GDI+ の整数座標。</returns>
    public static Point ToPoint(this EsPointInt point) => new(point.X, point.Y);

    /// <summary>GDI+ の座標型を <see cref="EsPoint"/> へ変換する。</summary>
    /// <param name="point">変換元の座標。</param>
    /// <returns>コアの座標。</returns>
    public static EsPoint ToEsPoint(this PointF point) => new(point.X, point.Y);

    /// <summary>GDI+ の整数座標型を <see cref="EsPoint"/> へ変換する。</summary>
    /// <param name="point">変換元の座標。</param>
    /// <returns>コアの座標。</returns>
    public static EsPoint ToEsPoint(this Point point) => new(point.X, point.Y);

    /// <summary>GDI+ の整数座標型を画面物理ピクセルの座標（整数）へ変換する。</summary>
    /// <param name="point">変換元の座標。</param>
    /// <returns>画面物理ピクセルの座標。</returns>
    public static EsPointInt ToEsPointInt(this Point point) => new(point.X, point.Y);

    /// <summary>GDI+ の座標型を画面物理ピクセルの座標（整数）へ変換する。</summary>
    /// <param name="point">変換元の座標（画面物理の小数値）。</param>
    /// <returns>四捨五入した画面物理ピクセルの座標。</returns>
    /// <remarks>丸め規則は <see cref="EsPointInt.FromEsPoint"/> / <see cref="EsSizeInt.FromEsSize"/> が単一所有する。</remarks>
    public static EsPointInt ToEsPointInt(this PointF point)
        => EsPointInt.FromEsPoint(new EsPoint(point.X, point.Y));

    /// <summary><see cref="EsSize"/> を GDI+ のサイズ型へ変換する。</summary>
    /// <param name="size">変換元のサイズ。</param>
    /// <returns>GDI+ のサイズ（単精度へ丸められる）。</returns>
    public static SizeF ToSizeF(this EsSize size) => new((float)size.Width, (float)size.Height);

    /// <summary><see cref="EsSize"/> を GDI+ の整数サイズ型へ変換する。</summary>
    /// <param name="size">変換元のサイズ。</param>
    /// <returns>四捨五入した整数サイズ。</returns>
    public static Size ToSize(this EsSize size)
    {
        var rounded = EsSizeInt.FromEsSize(size);
        return new Size(rounded.Width, rounded.Height);
    }

    /// <summary>GDI+ のサイズ型を <see cref="EsSize"/> へ変換する。</summary>
    /// <param name="size">変換元のサイズ。</param>
    /// <returns>コアのサイズ。</returns>
    public static EsSize ToEsSize(this SizeF size) => new(size.Width, size.Height);

    /// <summary>GDI+ の整数サイズ型を <see cref="EsSize"/> へ変換する。</summary>
    /// <param name="size">変換元のサイズ。</param>
    /// <returns>コアのサイズ。</returns>
    public static EsSize ToEsSize(this Size size) => new(size.Width, size.Height);

    /// <summary>整数サイズを GDI+ の整数サイズへ変換する。</summary>
    /// <param name="size">変換元の整数サイズ。</param>
    /// <returns>GDI+ の整数サイズ。</returns>
    public static Size ToSize(this EsSizeInt size) => new(size.Width, size.Height);

    /// <summary>GDI+ の整数サイズを整数サイズへ変換する。</summary>
    /// <param name="size">変換元の GDI+ の整数サイズ。</param>
    /// <returns>コアの整数サイズ。</returns>
    public static EsSizeInt ToEsSizeInt(this Size size) => new(size.Width, size.Height);

    /// <summary><see cref="EsVector"/> を GDI+ の座標型へ変換する。</summary>
    /// <param name="vector">変換元のベクター。</param>
    /// <returns>GDI+ の座標（単精度へ丸められる）。</returns>
    public static PointF ToPointF(this EsVector vector) => new((float)vector.X, (float)vector.Y);

    /// <summary>GDI+ の座標型を <see cref="EsVector"/> へ変換する。</summary>
    /// <param name="vector">変換元の座標。</param>
    /// <returns>コアのベクター。</returns>
    public static EsVector ToEsVector(this PointF vector) => new(vector.X, vector.Y);

    /// <summary><see cref="EsRect"/> を GDI+ の矩形型へ変換する。</summary>
    /// <param name="rect">変換元の矩形。</param>
    /// <returns>GDI+ の矩形（単精度へ丸められる）。</returns>
    public static RectangleF ToRectangleF(this EsRect rect)
        => new((float)rect.X, (float)rect.Y, (float)rect.Width, (float)rect.Height);

    /// <summary>GDI+ の矩形型を <see cref="EsRect"/> へ変換する。</summary>
    /// <param name="rect">変換元の矩形。</param>
    /// <returns>コアの矩形。</returns>
    public static EsRect ToEsRect(this RectangleF rect) => new(rect.X, rect.Y, rect.Width, rect.Height);

    /// <summary>GDI+ の矩形型を画面物理ピクセルの矩形へ変換する。</summary>
    /// <param name="rect">変換元の矩形（画面物理ピクセル）。</param>
    /// <returns>コアの矩形（画面物理ピクセル）。</returns>
    /// <remarks>
    /// <see cref="Rectangle"/> はどちらの座標系にも使われるため、物理ピクセルとして扱う呼び出し側は<br/>
    /// 本メソッドを使う（<see cref="RectangleF"/> 版は DIP 用であり、意味が異なる）。
    /// </remarks>
    public static EsRectInt ToEsRectInt(this Rectangle rect) => new(rect.X, rect.Y, rect.Width, rect.Height);

    /// <summary>画面物理ピクセルの矩形を GDI+ の矩形型へ変換する。</summary>
    /// <param name="rect">変換元の矩形（画面物理ピクセル）。</param>
    /// <returns>GDI+ の矩形（値域が同じ整数のため損失しない）。</returns>
    public static Rectangle ToRectangle(this EsRectInt rect) => new(rect.X, rect.Y, rect.Width, rect.Height);

}
