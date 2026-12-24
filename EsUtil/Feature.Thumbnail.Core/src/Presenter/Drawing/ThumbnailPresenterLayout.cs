using EsUtil.Feature.Thumbnail.Core.Internal;

namespace EsUtil.Feature.Thumbnail.Presenter.Drawing;

internal static class ThumbnailPresenterLayout
{
    internal static ThumbnailMetrics ResolveMetrics(ThumbnailAppearance appearance)
    {
        var shadowInset = 0.0;
        if (appearance.ShowShadow && appearance.Shadow is { } shadow)
        {
            var insets = shadow.Insets;
            shadowInset = System.Math.Max(System.Math.Max(insets.Left, insets.Top), System.Math.Max(insets.Right, insets.Bottom));
        }

        return new ThumbnailMetrics(
            shadowInset,
            ThumbnailLabelText.ResolveHeight(appearance.LabelFontSize, ThumbnailLabelText.MaxLines)
                + (appearance.LabelVerticalPadding * 2));
    }
}
