using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Input;

namespace EsUtil.Feature.ColorSelector.Presenter.Drawing;

internal static class ColorSelectorTabLayout
{
    internal static int ResolveDropIndex(double y, double rowStride, int itemCount)
    {
        if (rowStride <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(rowStride), rowStride, "行の間隔は正の値である必要があります。");
        }

        if (itemCount <= 0)
        {
            return -1;
        }

        return Math.Clamp((int)Math.Floor(y / rowStride), 0, itemCount - 1);
    }

    internal static bool ShouldStartDrag(double startY, double currentY)
        => DragThreshold.IsExceeded(new EsPoint(0, startY), new EsPoint(0, currentY));

    internal static bool IsInToggleArea(double x, double width, double toggleWidth)
        => x >= width - toggleWidth;

    internal static double ResolveToggleWidth(double overlayWidth, double overlayRightMargin, double fallbackToggleWidth)
        => overlayWidth > 0 ? overlayWidth + overlayRightMargin : fallbackToggleWidth;
}
