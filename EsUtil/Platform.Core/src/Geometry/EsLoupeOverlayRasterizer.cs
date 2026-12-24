namespace EsUtil.Platform.Core.Geometry;

/// <summary>ルーペ画像へ矩形枠をラスタ化するUI非依存の幾何。</summary>
public static class EsLoupeOverlayRasterizer
{
    /// <summary>ルーペ座標へ変換し、可視矩形セグメントへラスタ化する。</summary>
    public static IReadOnlyList<EsLoupeOverlaySegment> EnumerateVisibleSegments(
        EsRect bounds,
        EsPoint captureTopLeft,
        double zoomLevel,
        int pixelSize,
        double thickness,
        bool dashed,
        int dashLength,
        int gapLength)
    {
        if (bounds.Width <= 0
            || bounds.Height <= 0
            || pixelSize <= 0
            || zoomLevel <= 0
            || double.IsNaN(zoomLevel)
            || double.IsInfinity(zoomLevel))
        {
            return [];
        }

        var width = (bounds.IsClosedInterval ? bounds.Width + 1 : bounds.Width) * zoomLevel;
        var height = (bounds.IsClosedInterval ? bounds.Height + 1 : bounds.Height) * zoomLevel;
        var x = (bounds.X - captureTopLeft.X) * zoomLevel;
        var y = (bounds.Y - captureTopLeft.Y) * zoomLevel;
        var loupeBounds = new EsRect(
            x - 1,
            y - 1,
            width + 1,
            height + 1);

        return EnumerateVisibleSegments(
            loupeBounds,
            pixelSize,
            thickness,
            dashed,
            dashLength,
            gapLength);
    }

    /// <summary>ルーペ画像ピクセル座標の矩形枠を可視セグメントへラスタ化する。</summary>
    public static IReadOnlyList<EsLoupeOverlaySegment> EnumerateVisibleSegments(
        EsRect loupeBounds,
        int pixelSize,
        double thickness,
        bool dashed,
        int dashLength,
        int gapLength)
    {
        var segments = new List<EsLoupeOverlaySegment>();
        if (loupeBounds.Width <= 0
            || loupeBounds.Height <= 0
            || pixelSize <= 0)
        {
            return segments;
        }

        var effectiveThickness = Math.Max(1.0, thickness);
        var thicknessPixels = EsPointInt.FromEsPoint(
            new EsPoint(effectiveThickness, 0)).X;
        var dashedLength = Math.Max(0, EsPointInt.FromEsPoint(
            new EsPoint(dashLength, 0)).X);
        var dashedGap = Math.Max(0, EsPointInt.FromEsPoint(
            new EsPoint(gapLength, 0)).X);
        var left = loupeBounds.X;
        var top = loupeBounds.Y;
        var right = loupeBounds.Right;
        var bottom = loupeBounds.Bottom;
        if (right < left || bottom < top)
        {
            return segments;
        }

        if (right < 0 || bottom < 0 || left > pixelSize || top > pixelSize)
        {
            return segments;
        }

        void AddSpan(EsPixelDashSpan span)
        {
            var fixedPixel = EsPointInt.FromEsPoint(
                new EsPoint(span.FixedCoord, 0)).X;
            var bounds = span.Horizontal
                ? new EsRect(span.From, fixedPixel, span.To - span.From + 1, thicknessPixels)
                : new EsRect(fixedPixel, span.From, thicknessPixels, span.To - span.From + 1);

            var clippedLeft = Math.Clamp(bounds.X, 0, pixelSize);
            var clippedTop = Math.Clamp(bounds.Y, 0, pixelSize);
            var clippedRight = Math.Clamp(bounds.Right, 0, pixelSize);
            var clippedBottom = Math.Clamp(bounds.Bottom, 0, pixelSize);
            if (clippedRight <= clippedLeft || clippedBottom <= clippedTop)
            {
                return;
            }

            segments.Add(new EsLoupeOverlaySegment(
                new EsRect(
                    clippedLeft,
                    clippedTop,
                    clippedRight - clippedLeft,
                    clippedBottom - clippedTop),
                !dashed || span.Index % 2 == 0));
        }

        EsPixelDashWalk.ForEach(
            new EsPoint(left, top),
            new EsPoint(right, top),
            dashed,
            dashedLength,
            dashedGap,
            AddSpan);
        EsPixelDashWalk.ForEach(
            new EsPoint(left, bottom),
            new EsPoint(right, bottom),
            dashed,
            dashedLength,
            dashedGap,
            AddSpan);
        EsPixelDashWalk.ForEach(
            new EsPoint(left, top),
            new EsPoint(left, bottom),
            dashed,
            dashedLength,
            dashedGap,
            AddSpan);
        EsPixelDashWalk.ForEach(
            new EsPoint(right, top),
            new EsPoint(right, bottom),
            dashed,
            dashedLength,
            dashedGap,
            AddSpan);

        return segments;
    }
}
