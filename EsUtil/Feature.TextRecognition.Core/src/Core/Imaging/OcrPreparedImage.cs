using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;

namespace EsUtil.Feature.TextRecognition.Core.Imaging;

/// <summary>認識へ渡すために前処理した画像（拡大・縮小・余白の結果）を表す。</summary>
/// <remarks>
/// <b>座標を戻すための倍率とずれを持つ</b>: 認識結果の位置（前処理後の画像ピクセル）から
/// 余白を引き、倍率で割ると元画像のピクセルへ戻る（PowerToys と同じ関係）。<br/>
/// <b>破棄は呼び出し側</b>が行う（<see cref="Image"/> の所有権は生成側から移る）。
/// </remarks>
/// <param name="Image">前処理した画像（余白を含む）。</param>
/// <param name="ScaleX">元画像から前処理後の画像への横の倍率。</param>
/// <param name="ScaleY">元画像から前処理後の画像への縦の倍率。</param>
/// <param name="OffsetX">前処理後の画像での元画像の左端（余白の幅）。</param>
/// <param name="OffsetY">前処理後の画像での元画像の上端（余白の高さ）。</param>
/// <param name="SourceWidth">元画像の幅（ピクセル）。</param>
/// <param name="SourceHeight">元画像の高さ（ピクセル）。</param>
internal sealed record OcrPreparedImage(
    EsBitmap Image,
    double ScaleX,
    double ScaleY,
    int OffsetX,
    int OffsetY,
    int SourceWidth,
    int SourceHeight)
{
    /// <summary>前処理後の画像での位置を元画像のピクセルへ戻す。</summary>
    /// <param name="bounds">前処理後の画像での矩形。</param>
    /// <returns>元画像のピクセルでの矩形（範囲は元画像の内側へ収める）。</returns>
    internal EsRectInt ToSource(EsRectInt bounds)
    {
        var left = ToSourceX(bounds.X, floor: true);
        var top = ToSourceY(bounds.Y, floor: true);
        var right = ToSourceX(bounds.Right, floor: false);
        var bottom = ToSourceY(bounds.Bottom, floor: false);

        left = Math.Clamp(left, 0, SourceWidth);
        top = Math.Clamp(top, 0, SourceHeight);
        right = Math.Clamp(right, left, SourceWidth);
        bottom = Math.Clamp(bottom, top, SourceHeight);

        return right > left && bottom > top ? EsRectInt.FromLTRB(left, top, right, bottom) : EsRectInt.Empty;
    }

    /// <summary>前処理後の画像での位置を元画像のピクセルへ戻す（点）。</summary>
    /// <param name="x">前処理後の画像での X 座標。</param>
    /// <param name="y">前処理後の画像での Y 座標。</param>
    /// <returns>元画像のピクセルへ戻した位置。</returns>
    internal EsPointInt ToSource(double x, double y)
        => new(ToSourceX(x, floor: false), ToSourceY(y, floor: false));

    /// <summary>前処理後の X 座標を元画像の X 座標へ戻す。</summary>
    /// <param name="x">前処理後の X 座標。</param>
    /// <param name="floor">切り捨てる場合は true（左上の端）。 四捨五入する場合は false（右下の端）。</param>
    /// <returns>元画像の X 座標。</returns>
    private int ToSourceX(double x, bool floor)
    {
        var value = (x - OffsetX) / ScaleX;
        return ToSourceAxis(value, floor);
    }

    /// <summary>前処理後の Y 座標を元画像の Y 座標へ戻す。</summary>
    /// <param name="y">前処理後の Y 座標。</param>
    /// <param name="floor">切り捨てる場合は true（左上の端）。 四捨五入する場合は false（右下の端）。</param>
    /// <returns>元画像の Y 座標。</returns>
    private int ToSourceY(double y, bool floor)
    {
        var value = (y - OffsetY) / ScaleY;
        return ToSourceAxis(value, floor);
    }

    /// <summary>元画像の座標へ戻した値を整数へ丸める。</summary>
    /// <param name="value">元画像の座標（小数）。</param>
    /// <param name="floor">切り捨てる場合は true。 四捨五入する場合は false。</param>
    /// <returns>丸めた値（有限でない場合は 0）。</returns>
    private static int ToSourceAxis(double value, bool floor)
    {
        if (!double.IsFinite(value))
        {
            return 0;
        }

        return floor ? (int)Math.Floor(value) : (int)Math.Round(value);
    }
}