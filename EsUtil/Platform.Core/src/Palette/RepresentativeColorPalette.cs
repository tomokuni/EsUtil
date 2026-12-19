using System.Collections.Frozen;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Platform.Core.Palette;

/// <summary>代表色の一覧。</summary>
/// <remarks>
/// 利用側と UI の違いによらず、代表色はここで同じ色・同じ順序を共有する。<br/>
/// <b>112 色を色相順に並べる</b>: 無彩色 → 赤 → 橙 → 茶 → ベージュ → 黄 → 黄緑 → 緑 → 青緑 → 水色 → 青 → 藍 → 紫 → 桃。
/// 同じ系統の中は濃い色から薄い色の順に並べる。 色名はベージュ系の修飾形（例: 最薄ベージュ）を除いて 4 文字以内。
/// </remarks>
public static class RepresentativeColorPalette
{
    /// <summary>色相の系統ごとの行（無彩色 8 色 + 13 系統 × 8 色の 14 行）。</summary>
    /// <remarks>
    /// <b>1 行が 1 つの系統</b>: 無彩色（8 色）、赤、橙、茶、ベージュ、黄、黄緑、緑、青緑、水色、青、藍、紫、桃（各 8 色）。<br/>
    /// 色相の系統が分かるように、色選択の一覧でもこの行ごとに改行して表示する。<br/>
    /// 同じ系統の中は濃い色から薄い色の順に並べる。
    /// </remarks>
    public static IReadOnlyList<IReadOnlyList<ColorEntry>> Rows { get; } =
    [
        // 無彩色（暗い順）
        [
            new("黒", DrawingColor.FromArgb(255, 0, 0, 0)),
            new("炭黒", DrawingColor.FromArgb(255, 26, 26, 26)),
            new("濃灰色", DrawingColor.FromArgb(255, 64, 64, 64)),
            new("灰色", DrawingColor.FromArgb(255, 128, 128, 128)),
            new("薄灰色", DrawingColor.FromArgb(255, 192, 192, 192)),
            new("明灰色", DrawingColor.FromArgb(255, 224, 224, 224)),
            new("薄白", DrawingColor.FromArgb(255, 242, 242, 242)),
            new("白", DrawingColor.FromArgb(255, 255, 255, 255)),
        ],

        // 赤系
        [
            new("極濃赤", DrawingColor.FromArgb(255, 127, 29, 29)),
            new("濃赤", DrawingColor.FromArgb(255, 153, 27, 27)),
            new("赤", DrawingColor.FromArgb(255, 220, 38, 38)),
            new("灰赤", DrawingColor.FromArgb(255, 174, 111, 111)),
            new("明赤", DrawingColor.FromArgb(255, 248, 113, 113)),
            new("薄赤", DrawingColor.FromArgb(255, 252, 165, 165)),
            new("淡赤", DrawingColor.FromArgb(255, 254, 226, 226)),
            new("最薄赤", DrawingColor.FromArgb(255, 254, 242, 242)),
        ],

        // 橙系
        [
            new("極濃橙", DrawingColor.FromArgb(255, 124, 45, 18)),
            new("濃橙", DrawingColor.FromArgb(255, 194, 65, 12)),
            new("橙", DrawingColor.FromArgb(255, 234, 88, 12)),
            new("灰橙", DrawingColor.FromArgb(255, 174, 133, 111)),
            new("明橙", DrawingColor.FromArgb(255, 251, 146, 60)),
            new("薄橙", DrawingColor.FromArgb(255, 254, 215, 170)),
            new("淡橙", DrawingColor.FromArgb(255, 255, 237, 213)),
            new("最薄橙", DrawingColor.FromArgb(255, 255, 247, 237)),
        ],

        // 茶系
        [
            new("極濃茶", DrawingColor.FromArgb(255, 71, 42, 21)),
            new("濃茶", DrawingColor.FromArgb(255, 118, 64, 25)),
            new("茶", DrawingColor.FromArgb(255, 179, 89, 25)),
            new("灰茶", DrawingColor.FromArgb(255, 172, 135, 108)),
            new("明茶", DrawingColor.FromArgb(255, 236, 145, 81)),
            new("薄茶", DrawingColor.FromArgb(255, 244, 191, 154)),
            new("淡茶", DrawingColor.FromArgb(255, 251, 226, 208)),
            new("最薄茶", DrawingColor.FromArgb(255, 253, 243, 236)),
        ],

        // ベージュ系
        [
            new("極濃ベージュ", DrawingColor.FromArgb(255, 116, 89, 62)),
            new("濃ベージュ", DrawingColor.FromArgb(255, 163, 122, 82)),
            new("ベージュ", DrawingColor.FromArgb(255, 192, 158, 124)),
            new("灰ベージュ", DrawingColor.FromArgb(255, 192, 178, 165)),
            new("明ベージュ", DrawingColor.FromArgb(255, 227, 208, 181)),
            new("薄ベージュ", DrawingColor.FromArgb(255, 238, 227, 211)),
            new("淡ベージュ", DrawingColor.FromArgb(255, 247, 241, 232)),
            new("最薄ベージュ", DrawingColor.FromArgb(255, 252, 248, 243)),
        ],

        // 黄系
        [
            new("極濃黄", DrawingColor.FromArgb(255, 113, 63, 18)),
            new("濃黄", DrawingColor.FromArgb(255, 161, 98, 7)),
            new("黄", DrawingColor.FromArgb(255, 234, 179, 8)),
            new("灰黄", DrawingColor.FromArgb(255, 174, 159, 111)),
            new("明黄", DrawingColor.FromArgb(255, 250, 204, 21)),
            new("薄黄", DrawingColor.FromArgb(255, 254, 240, 138)),
            new("淡黄", DrawingColor.FromArgb(255, 254, 249, 195)),
            new("最薄黄", DrawingColor.FromArgb(255, 254, 252, 232)),
        ],

        // 黄緑系
        [
            new("極濃黄緑", DrawingColor.FromArgb(255, 54, 83, 20)),
            new("濃黄緑", DrawingColor.FromArgb(255, 77, 124, 15)),
            new("黄緑", DrawingColor.FromArgb(255, 101, 163, 13)),
            new("灰黄緑", DrawingColor.FromArgb(255, 148, 174, 111)),
            new("明黄緑", DrawingColor.FromArgb(255, 163, 230, 53)),
            new("薄黄緑", DrawingColor.FromArgb(255, 217, 249, 157)),
            new("淡黄緑", DrawingColor.FromArgb(255, 236, 252, 203)),
            new("最薄黄緑", DrawingColor.FromArgb(255, 247, 254, 231)),
        ],

        // 緑系
        [
            new("極濃緑", DrawingColor.FromArgb(255, 20, 83, 45)),
            new("濃緑", DrawingColor.FromArgb(255, 22, 101, 52)),
            new("緑", DrawingColor.FromArgb(255, 22, 163, 74)),
            new("灰緑", DrawingColor.FromArgb(255, 111, 174, 135)),
            new("明緑", DrawingColor.FromArgb(255, 74, 222, 128)),
            new("薄緑", DrawingColor.FromArgb(255, 187, 247, 208)),
            new("淡緑", DrawingColor.FromArgb(255, 220, 252, 231)),
            new("最薄緑", DrawingColor.FromArgb(255, 240, 253, 244)),
        ],

        // 青緑系
        [
            new("極濃青緑", DrawingColor.FromArgb(255, 19, 78, 74)),
            new("濃青緑", DrawingColor.FromArgb(255, 15, 118, 110)),
            new("青緑", DrawingColor.FromArgb(255, 13, 148, 136)),
            new("灰青緑", DrawingColor.FromArgb(255, 111, 174, 169)),
            new("明青緑", DrawingColor.FromArgb(255, 45, 212, 191)),
            new("薄青緑", DrawingColor.FromArgb(255, 153, 246, 228)),
            new("淡青緑", DrawingColor.FromArgb(255, 204, 251, 241)),
            new("最薄青緑", DrawingColor.FromArgb(255, 240, 253, 250)),
        ],

        // 水色系
        [
            new("極濃水色", DrawingColor.FromArgb(255, 12, 74, 110)),
            new("濃水色", DrawingColor.FromArgb(255, 3, 105, 161)),
            new("水色", DrawingColor.FromArgb(255, 2, 132, 199)),
            new("灰水色", DrawingColor.FromArgb(255, 111, 153, 174)),
            new("明水色", DrawingColor.FromArgb(255, 56, 189, 248)),
            new("薄水色", DrawingColor.FromArgb(255, 125, 211, 252)),
            new("淡水色", DrawingColor.FromArgb(255, 224, 242, 254)),
            new("最薄水色", DrawingColor.FromArgb(255, 240, 249, 255)),
        ],

        // 青系
        [
            new("極濃青", DrawingColor.FromArgb(255, 30, 58, 138)),
            new("濃青", DrawingColor.FromArgb(255, 29, 78, 216)),
            new("青", DrawingColor.FromArgb(255, 37, 99, 235)),
            new("灰青", DrawingColor.FromArgb(255, 111, 131, 174)),
            new("明青", DrawingColor.FromArgb(255, 96, 165, 250)),
            new("薄青", DrawingColor.FromArgb(255, 191, 219, 254)),
            new("淡青", DrawingColor.FromArgb(255, 219, 234, 254)),
            new("最薄青", DrawingColor.FromArgb(255, 239, 246, 255)),
        ],

        // 藍系
        [
            new("極濃藍", DrawingColor.FromArgb(255, 49, 46, 129)),
            new("濃藍", DrawingColor.FromArgb(255, 55, 48, 163)),
            new("藍", DrawingColor.FromArgb(255, 79, 70, 229)),
            new("灰藍", DrawingColor.FromArgb(255, 115, 111, 174)),
            new("明藍", DrawingColor.FromArgb(255, 129, 140, 248)),
            new("薄藍", DrawingColor.FromArgb(255, 199, 210, 254)),
            new("淡藍", DrawingColor.FromArgb(255, 224, 231, 255)),
            new("最薄藍", DrawingColor.FromArgb(255, 238, 242, 255)),
        ],

        // 紫系
        [
            new("極濃紫", DrawingColor.FromArgb(255, 88, 28, 135)),
            new("濃紫", DrawingColor.FromArgb(255, 107, 33, 168)),
            new("紫", DrawingColor.FromArgb(255, 124, 58, 237)),
            new("灰紫", DrawingColor.FromArgb(255, 135, 111, 174)),
            new("明紫", DrawingColor.FromArgb(255, 192, 132, 252)),
            new("薄紫", DrawingColor.FromArgb(255, 216, 180, 254)),
            new("淡紫", DrawingColor.FromArgb(255, 243, 232, 255)),
            new("最薄紫", DrawingColor.FromArgb(255, 250, 245, 255)),
        ],

        // 桃系
        [
            new("極濃桃", DrawingColor.FromArgb(255, 131, 24, 67)),
            new("濃桃", DrawingColor.FromArgb(255, 157, 23, 77)),
            new("桃", DrawingColor.FromArgb(255, 219, 39, 119)),
            new("灰桃", DrawingColor.FromArgb(255, 174, 111, 139)),
            new("明桃", DrawingColor.FromArgb(255, 244, 114, 182)),
            new("薄桃", DrawingColor.FromArgb(255, 251, 207, 232)),
            new("淡桃", DrawingColor.FromArgb(255, 252, 231, 243)),
            new("最薄桃", DrawingColor.FromArgb(255, 253, 242, 248)),
        ],

    ];

    /// <summary>代表色の一覧（112 色。 色相順。 行を先頭から順に並べたもの）。</summary>
    public static IReadOnlyList<ColorEntry> All { get; } = [.. Rows.SelectMany(static row => row)];

    /// <summary>色名（大文字小文字を無視）→ 色 の表。</summary>
    private static readonly FrozenDictionary<string, DrawingColor> s_byName =
        All.ToFrozenDictionary(entry => entry.Name, entry => entry.Color, StringComparer.OrdinalIgnoreCase);

    /// <summary>色（RGB のみ一致）→ 色名 の表。</summary>
    private static readonly FrozenDictionary<(byte R, byte G, byte B), string> s_byRgb = BuildByRgb();

    /// <summary>代表色の色名を色へ解決する。</summary>
    /// <param name="name">色名（例: <c>赤</c>）。 大文字小文字は無視する。 null 可。</param>
    /// <param name="color">解決した色。 解決できなかった場合は <see cref="DrawingColor.Empty"/>。</param>
    /// <returns>解決できた場合は <see langword="true"/>。</returns>
    public static bool TryGet(string? name, out DrawingColor color)
    {
        if (name is not null && s_byName.TryGetValue(name, out color))
        {
            return true;
        }

        color = DrawingColor.Empty;
        return false;
    }

    /// <summary>代表色の色名が定義されているかを調べる。</summary>
    /// <param name="name">色名。 大文字小文字は無視する。 null 可。</param>
    /// <returns>定義されている場合は <see langword="true"/>。</returns>
    public static bool IsDefined(string? name) => name is not null && s_byName.ContainsKey(name);

    /// <summary>色に対応する代表色の色名を探す。</summary>
    /// <param name="color">対象の色（アルファは無視する）。</param>
    /// <returns>対応する代表色の色名。 見つからない場合は <see langword="null"/>。</returns>
    public static string? FindName(DrawingColor color)
        => s_byRgb.TryGetValue((color.R, color.G, color.B), out var name) ? name : null;

    /// <summary>色（RGB のみ一致）→ 代表色の色名 の表を作る。</summary>
    private static FrozenDictionary<(byte R, byte G, byte B), string> BuildByRgb()
    {
        var result = new Dictionary<(byte R, byte G, byte B), string>(All.Count);
        foreach (var entry in All)
        {
            result.TryAdd((entry.Color.R, entry.Color.G, entry.Color.B), entry.Name);
        }

        return result.ToFrozenDictionary();
    }
}
