using DrawingColor = System.Drawing.Color;

namespace EsUtil.Platform.Core.Palette;

/// <summary>代表色の一覧。</summary>
/// <remarks>利用側と UI の違いによらず、代表色はここで同じ色・同じ順序を共有する。</remarks>
public static class RepresentativeColorPalette
{
    /// <summary>代表色の一覧。</summary>
    public static IReadOnlyList<ColorEntry> All { get; } =
    [
        new("Black", DrawingColor.FromArgb(255, 0, 0, 0)),
        new("DimGray", DrawingColor.FromArgb(255, 64, 64, 64)),
        new("Gray", DrawingColor.FromArgb(255, 128, 128, 128)),
        new("LightGray", DrawingColor.FromArgb(255, 192, 192, 192)),
        new("White", DrawingColor.FromArgb(255, 255, 255, 255)),
        new("Crimson", DrawingColor.FromArgb(255, 220, 38, 38)),
        new("OrangeRed", DrawingColor.FromArgb(255, 234, 88, 12)),
        new("Yellow", DrawingColor.FromArgb(255, 234, 179, 8)),
        new("YellowGreen", DrawingColor.FromArgb(255, 101, 163, 13)),
        new("Green", DrawingColor.FromArgb(255, 22, 163, 74)),
        new("Teal", DrawingColor.FromArgb(255, 13, 148, 136)),
        new("DeepSkyBlue", DrawingColor.FromArgb(255, 2, 132, 199)),
        new("Blue", DrawingColor.FromArgb(255, 37, 99, 235)),
        new("Purple", DrawingColor.FromArgb(255, 124, 58, 237)),
        new("DeepPink", DrawingColor.FromArgb(255, 219, 39, 119)),
        new("SaddleBrown", DrawingColor.FromArgb(255, 146, 64, 14)),
    ];
}
