using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Platform.Core.Capture;

/// <summary>選択矩形から切り出し範囲を解決するUI非依存の計算。</summary>
public static class CropBoundsMath
{
    /// <summary>選択矩形から切り出し範囲を求める。</summary>
    public static EsRectInt ComputeCropBounds(
        EsRect selection,
        EsSize imageSize,
        double minSelectionSize)
    {
        if (imageSize.Width <= 0 || imageSize.Height <= 0)
        {
            return default;
        }

        if (selection.Width < minSelectionSize || selection.Height < minSelectionSize)
        {
            return default;
        }

        var rect = ToPixelRect(selection, imageSize);
        if (rect.IsEmpty)
        {
            return default;
        }

        return selection.IsClosedInterval
            ? ToClosedInterval(rect, imageSize)
            : rect;
    }

    /// <summary>選択矩形を画像内の整数矩形へ変換する。</summary>
    public static EsRectInt ToPixelRect(EsRect selection, EsSize imageSize)
    {
        var imageWidth = (int)imageSize.Width;
        var imageHeight = (int)imageSize.Height;
        if (imageWidth <= 0 || imageHeight <= 0)
        {
            return default;
        }

        var rect = EsRectInt.FromLTRB(
            RoundToPixel(selection.X),
            RoundToPixel(selection.Y),
            RoundToPixel(selection.Right),
            RoundToPixel(selection.Bottom)).ClampToArea(new EsSizeInt(imageWidth, imageHeight));
        return rect.IsEmpty ? default : rect;
    }

    /// <summary>閉区間へ拡張する。</summary>
    public static EsRectInt ToClosedInterval(EsRectInt rect)
        => new(rect.X, rect.Y, rect.Width + 1, rect.Height + 1);

    /// <summary>閉区間へ拡張し、画像の端でクランプする。</summary>
    public static EsRectInt ToClosedInterval(EsRectInt rect, EsSize imageSize)
    {
        var widened = ToClosedInterval(rect);
        var imageWidth = (int)imageSize.Width;
        var imageHeight = (int)imageSize.Height;
        return widened.ClampToArea(new EsSizeInt(imageWidth, imageHeight));
    }

    /// <summary>座標を四捨五入して整数へ直す。</summary>
    public static int RoundToPixel(double value)
        => EsPointInt.FromEsPoint(new EsPoint(value, 0)).X;
}
