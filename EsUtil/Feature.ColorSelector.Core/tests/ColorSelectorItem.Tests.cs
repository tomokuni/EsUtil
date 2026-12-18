using Xunit;

namespace EsUtil.Feature.ColorSelector.Tests;

/// <summary><see cref="ColorSelectorItem"/> の単体テスト（ツールチップの表記）。</summary>
public class ColorSelectorItemTests
{
    [Theory]
    [InlineData("赤", "#FFDC2626", "#FFDC2626 （赤）")]
    [InlineData("枠線の赤", "#80FF0000", "#80FF0000 （枠線の赤+50%）")]
    [InlineData("Red", "Red", "#FFFF0000 （Red）")]
    [InlineData("テーマ: 背景", "#FFF7F8FA", "#FFF7F8FA （テーマ: 背景）")]
    internal void ToolTipText_不透明度も含むカラーコードと表示色名を並べる(string label, string value, string expected)
    {
        var item = new ColorSelectorItem(label, value, ColorSelectorCategory.Custom);

        Assert.Equal(expected, item.ToolTipText);
    }
}
