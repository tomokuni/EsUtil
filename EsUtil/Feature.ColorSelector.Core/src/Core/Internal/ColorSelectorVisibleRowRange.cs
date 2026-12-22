namespace EsUtil.Feature.ColorSelector.Core.Internal;

internal static class ColorSelectorVisibleRowRange
{
    internal static (int First, int Last) Resolve(
        int itemCount,
        double verticalOffset,
        double rowHeight,
        double visibleHeight)
    {
        if (itemCount <= 0)
        {
            return (-1, -1);
        }

        var first = Math.Max(0, (int)(verticalOffset / rowHeight) - 2);
        var visibleRowCount = (int)Math.Ceiling(visibleHeight / rowHeight) + 4;
        var last = Math.Min(itemCount - 1, first + visibleRowCount);
        return (first, last);
    }
}
