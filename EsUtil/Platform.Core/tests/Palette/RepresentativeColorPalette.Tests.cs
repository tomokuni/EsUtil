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
            ["Black", "DimGray", "Gray", "LightGray", "White", "Crimson", "OrangeRed", "Yellow",
             "YellowGreen", "Green", "Teal", "DeepSkyBlue", "Blue", "Purple", "DeepPink", "SaddleBrown"],
            names);
    }

    [Fact]
    internal void EsColor_代表色の一覧を窓口で返す()
        => Assert.Same(RepresentativeColorPalette.All, EsColor.GetRepresentativePalette());
}
