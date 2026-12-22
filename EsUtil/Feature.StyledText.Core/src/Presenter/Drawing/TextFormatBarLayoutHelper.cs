namespace EsUtil.Feature.StyledText.Presenter.Drawing;

internal static class TextFormatBarLayoutHelper
{
    internal static double ResolveItemWidth(TextFormatBarItem item, double colorSelectorWidth)
        => item switch
        {
            TextFormatBarItem.Bold or TextFormatBarItem.Italic or TextFormatBarItem.Underline or TextFormatBarItem.Strike
                => TextEditorLayout.ToggleWidth,
            TextFormatBarItem.Font => TextFormatBarLayout.FontSelectorWidth,
            TextFormatBarItem.Size => TextFormatBarLayout.SizeSelectorWidth,
            TextFormatBarItem.Color => colorSelectorWidth,
            _ => 0,
        };
}
