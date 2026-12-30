using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;

namespace EsUtil.Platform.Core.Capture;

/// <summary>仮想スクリーン画像の切り出し座標と矩形を解決する。</summary>
public static class CropClipMath
{
    /// <summary>画面物理座標の矩形を画像ローカル座標へ変換する。</summary>
    public static EsRectInt ToLocalRect(EsRectInt captureRect, EsPointInt origin)
        => new(
            captureRect.X - origin.X,
            captureRect.Y - origin.Y,
            captureRect.Width,
            captureRect.Height);

    /// <summary>浮動小数の矩形を画像ローカル座標へ変換する。</summary>
    public static EsRect ToLocalRect(EsRect captureRect, EsPointInt origin)
        => new(
            captureRect.X - origin.X,
            captureRect.Y - origin.Y,
            captureRect.Width,
            captureRect.Height,
            captureRect.Interval);

    /// <summary>浮動小数の画像ローカル矩形を画面物理座標へ変換する。</summary>
    public static EsRect ToScreenRect(EsRect localRect, EsPointInt origin)
        => new(
            localRect.X + origin.X,
            localRect.Y + origin.Y,
            localRect.Width,
            localRect.Height,
            localRect.Interval);

    /// <summary>整数の画像ローカル矩形を画面物理座標へ変換する。</summary>
    public static EsRectInt ToScreenRect(EsRectInt localRect, EsPointInt origin)
        => new(
            localRect.X + origin.X,
            localRect.Y + origin.Y,
            localRect.Width,
            localRect.Height);

    /// <summary>画像のピクセルサイズを取得する。</summary>
    public static EsSize ImageSize(EsReadOnlyBitmap image)
        => new(image.Width, image.Height);

    /// <summary>画像の画面占有範囲を取得する。</summary>
    public static EsRectInt ImageBounds(EsReadOnlyBitmap image, EsPointInt origin)
        => new(origin.X, origin.Y, image.Width, image.Height);

    /// <summary>切り出せる画像か検証する。</summary>
    public static void ValidateImage(EsReadOnlyBitmap image, string paramName)
    {
        if (image.Width <= 0 || image.Height <= 0)
        {
            throw new ArgumentException("画像のサイズが 0 です。", paramName);
        }
    }

    /// <summary>整数の選択矩形から画面物理座標の切り出し矩形を解決する。</summary>
    public static EsRectInt ResolveCaptureRect(
        CaptureType captureType,
        EsRectInt screenRect,
        EsRectInt imageBounds)
        => ResolveCaptureRect(
            captureType,
            new EsRect(screenRect.X, screenRect.Y, screenRect.Width, screenRect.Height),
            imageBounds);

    /// <summary>選択矩形から画面物理座標の切り出し矩形を解決する。</summary>
    public static EsRectInt ResolveCaptureRect(
        CaptureType captureType,
        EsRect screenRect,
        EsRectInt imageBounds)
    {
        var origin = imageBounds.TopLeft;
        var local = ToLocalRect(screenRect, origin)
            .WithInterval(CaptureTypeTraits.ResolveInterval(captureType));
        var crop = CropBoundsMath.ComputeCropBounds(
            local,
            new EsSize(imageBounds.Width, imageBounds.Height),
            minSelectionSize: 0);

        return crop.IsEmpty ? default : ToScreenRect(crop, origin);
    }

    /// <summary>仮想スクリーン画像から矩形を切り出す。</summary>
    public static EsBitmap? Extract(
        EsReadOnlyBitmap? virtualScreen,
        EsPointInt origin,
        EsRectInt captureRect)
    {
        if (virtualScreen is not { } source)
        {
            return null;
        }

        try
        {
            var local = ToLocalRect(captureRect, origin);
            return source.Crop(local.X, local.Y, local.Width, local.Height);
        }
        catch (ObjectDisposedException)
        {
            // 破棄済みのソースは切り出せないため null で表現し、ライフサイクル競合を例外へ流さない。
            return null;
        }
    }
}
