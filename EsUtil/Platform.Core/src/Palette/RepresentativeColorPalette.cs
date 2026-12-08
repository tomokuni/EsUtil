using DrawingColor = System.Drawing.Color;

namespace EsUtil.Platform.Core.Palette;

/// <summary>代表色の一覧。</summary>
/// <remarks>利用側と UI の違いによらず、代表色はここで同じ色・同じ順序を共有する。</remarks>
public static class RepresentativeColorPalette
{
    /// <summary>代表色の一覧。</summary>
    public static IReadOnlyList<ColorEntry> All { get; } =
    [
        new("黒", DrawingColor.FromArgb(255, 0, 0, 0)),
        new("濃灰色", DrawingColor.FromArgb(255, 64, 64, 64)),
        new("灰色", DrawingColor.FromArgb(255, 128, 128, 128)),
        new("薄灰色", DrawingColor.FromArgb(255, 192, 192, 192)),
        new("白", DrawingColor.FromArgb(255, 255, 255, 255)),
        new("濃赤", DrawingColor.FromArgb(255, 153, 27, 27)),
        new("赤", DrawingColor.FromArgb(255, 220, 38, 38)),
        new("薄赤", DrawingColor.FromArgb(255, 252, 165, 165)),
        new("濃橙", DrawingColor.FromArgb(255, 194, 65, 12)),
        new("橙", DrawingColor.FromArgb(255, 234, 88, 12)),
        new("薄橙", DrawingColor.FromArgb(255, 254, 215, 170)),
        new("濃黄", DrawingColor.FromArgb(255, 161, 98, 7)),
        new("黄", DrawingColor.FromArgb(255, 234, 179, 8)),
        new("薄黄", DrawingColor.FromArgb(255, 254, 240, 138)),
        new("濃黄緑", DrawingColor.FromArgb(255, 77, 124, 15)),
        new("黄緑", DrawingColor.FromArgb(255, 101, 163, 13)),
        new("薄黄緑", DrawingColor.FromArgb(255, 217, 249, 157)),
        new("濃緑", DrawingColor.FromArgb(255, 22, 101, 52)),
        new("緑", DrawingColor.FromArgb(255, 22, 163, 74)),
        new("薄緑", DrawingColor.FromArgb(255, 187, 247, 208)),
        new("濃青緑", DrawingColor.FromArgb(255, 15, 118, 110)),
        new("青緑", DrawingColor.FromArgb(255, 13, 148, 136)),
        new("薄青緑", DrawingColor.FromArgb(255, 153, 246, 228)),
        new("濃水色", DrawingColor.FromArgb(255, 3, 105, 161)),
        new("水色", DrawingColor.FromArgb(255, 2, 132, 199)),
        new("薄水色", DrawingColor.FromArgb(255, 125, 211, 252)),
        new("濃青", DrawingColor.FromArgb(255, 29, 78, 216)),
        new("青", DrawingColor.FromArgb(255, 37, 99, 235)),
        new("薄青", DrawingColor.FromArgb(255, 191, 219, 254)),
        new("濃藍", DrawingColor.FromArgb(255, 55, 48, 163)),
        new("藍", DrawingColor.FromArgb(255, 79, 70, 229)),
        new("薄藍", DrawingColor.FromArgb(255, 199, 210, 254)),
        new("濃紫", DrawingColor.FromArgb(255, 107, 33, 168)),
        new("紫", DrawingColor.FromArgb(255, 124, 58, 237)),
        new("薄紫", DrawingColor.FromArgb(255, 216, 180, 254)),
        new("濃桃", DrawingColor.FromArgb(255, 157, 23, 77)),
        new("桃", DrawingColor.FromArgb(255, 219, 39, 119)),
        new("薄桃", DrawingColor.FromArgb(255, 251, 207, 232)),
        new("茶", DrawingColor.FromArgb(255, 146, 64, 14)),
        new("ベージュ", DrawingColor.FromArgb(255, 214, 184, 164)),
    ];
}
