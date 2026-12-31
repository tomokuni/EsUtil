using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.TextRecognition.Presenter.Drawing;

internal static class TextRecognitionTextFit
{
    internal const double MinFontSize = 0.1;
    internal const double MaxFontSize = 512;

    internal static double ClampFontSize(double value)
        => Math.Clamp(value, MinFontSize, MaxFontSize);

    internal static TextRecognitionTextMetrics Normalize(TextRecognitionTextMetrics metrics, int length, double width)
    {
        if (length <= 0 || metrics.Offsets.IsDefaultOrEmpty || metrics.Length != length)
        {
            return TextRecognitionTextMetrics.Estimate(length, new EsSize(width, metrics.Size.Height));
        }

        return metrics;
    }

    internal static (double FontSize, TextRecognitionTextMetrics Metrics) FitText(
        ITextRecognitionTextMeasurer? measurer,
        string text,
        double fontSize,
        double width,
        double height,
        TextRecognitionTextMetrics metrics)
    {
        var resolvedFontSize = fontSize;
        var resolvedMetrics = metrics;

        for (var i = 0; i < 12; i++)
        {
            var shrink = Math.Min(
                1,
                Math.Min(
                    width / Math.Max(resolvedMetrics.Size.Width, 0.0001),
                    height / Math.Max(resolvedMetrics.Size.Height, 0.0001)));
            if (shrink >= 1)
            {
                break;
            }

            resolvedFontSize = Math.Max(MinFontSize, resolvedFontSize * shrink);
            resolvedMetrics = measurer is null
                ? TextRecognitionTextMetrics.Estimate(text.Length, new EsSize(width, resolvedFontSize))
                : Normalize(measurer.Measure(text, resolvedFontSize), text.Length, width);
        }

        return (resolvedFontSize, resolvedMetrics);
    }
}
