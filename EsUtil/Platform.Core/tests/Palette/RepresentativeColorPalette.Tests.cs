using EsUtil.Platform.Core.Palette;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Palette;

/// <summary><see cref="RepresentativeColorPalette"/> の純粋計算テスト（UI 非依存・並列実行）。</summary>
public class RepresentativeColorPaletteTests
{
    [Fact]
    internal void All_代表色を固定順で返す()
    {
        var names = RepresentativeColorPalette.All.Select(entry => entry.Name).ToArray();

        Assert.Equal(
            ["黒", "濃灰色", "灰色", "薄灰色", "白",
             "濃赤", "赤", "薄赤", "濃橙", "橙", "薄橙",
             "濃黄", "黄", "薄黄",
             "濃黄緑", "黄緑", "薄黄緑", "濃緑", "緑", "薄緑",
             "濃青緑", "青緑", "薄青緑",
             "濃水色", "水色", "薄水色",
             "濃青", "青", "薄青",
             "濃藍", "藍", "薄藍",
             "濃紫", "紫", "薄紫",
             "濃桃", "桃", "薄桃",
             "茶", "ベージュ"],
            names);
    }

    [Fact]
    internal void EsColor_代表色の一覧を窓口で返す()
        => Assert.Same(RepresentativeColorPalette.All, EsColor.GetRepresentativePalette());
}
