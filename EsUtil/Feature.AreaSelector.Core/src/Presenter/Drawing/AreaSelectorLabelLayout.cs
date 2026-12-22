namespace EsUtil.Feature.AreaSelector.Presenter.Drawing;

internal static class AreaSelectorLabelLayout
{
    internal static double ResolveNextTop(double top, double lineHeight, double padding)
        => top + lineHeight + (padding * 2);
}
