using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.Annotation.Presenter.Drawing;

internal static class AnnotationTailLayout
{
    internal static EsRect ResolveBaseRect(EsRect bounds, double borderThickness, double cornerRadius)
    {
        var half = System.Math.Min(bounds.Width, bounds.Height) / 2;
        var inset = System.Math.Min((borderThickness / 2) + cornerRadius, half);
        return new EsRect(
            bounds.X + inset,
            bounds.Y + inset,
            System.Math.Max(0, bounds.Width - (inset * 2)),
            System.Math.Max(0, bounds.Height - (inset * 2)));
    }
}
