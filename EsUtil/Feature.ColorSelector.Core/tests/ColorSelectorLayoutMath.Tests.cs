using Xunit;

namespace EsUtil.Feature.ColorSelector.Tests;

/// <summary><see cref="ColorSelectorLayoutMath"/> の単体テスト（タブの幅・格子の寸法・展開ボタンの判定）。</summary>
public class ColorSelectorLayoutMathTests
{
    [Fact]
    internal void ResolveTabColumnWidths_最低幅を確保し余りを均等に配る()
    {
        var tabs = (ColorSelectorTabSpec[])
        [
            new("代表", "representative", 8, []),
            new("色名", "named", 0, []),
            new("Picker", "picker", 0, [], IsPicker: true),
        ];

        var widths = ColorSelectorLayoutMath.ResolveTabColumnWidths(tabs, 600);

        Assert.Equal(3, widths.Count);
        Assert.All(widths, width => Assert.True(width >= ColorSelectorMetrics.MinTabWidth));
        Assert.True(widths.Sum() <= 600);
    }

    [Fact]
    internal void ResolveTabColumnWidths_幅に収まらないときは按分して詰める()
    {
        var tabs = (ColorSelectorTabSpec[])[new("とても長いカスタムタブの題名", "custom:長い", 0, [])];

        var width = Assert.Single(ColorSelectorLayoutMath.ResolveTabColumnWidths(tabs, 100));

        Assert.True(width <= 100 + 1e-6);
    }

    [Fact]
    internal void ResolvePopupWidth_格子_8_列分を下限にする()
    {
        var tabs = (ColorSelectorTabSpec[])[];

        var width = ColorSelectorLayoutMath.ResolvePopupWidth(0, false, tabs, 0);

        Assert.Equal(ColorSelectorMetrics.SwatchCellSize * ColorSelectorMetrics.MinPopupSwatchColumns, width);
    }

    [Theory]
    [InlineData(0, 6, 6, 0)]
    [InlineData(16, 6, 6, 3)]
    [InlineData(40, 8, 8, 5)]
    internal void CalculateSwatch_行数と幅を求める(int count, int columns, int expectedColumns, int expectedRows)
    {
        Assert.Equal(expectedColumns, ColorSelectorLayoutMath.CalculateSwatchGridWidth(columns) / ColorSelectorMetrics.SwatchCellSize);
        Assert.Equal(expectedRows, ColorSelectorLayoutMath.CalculateSwatchRows(count, columns));
    }

    [Fact]
    internal void ResolveVisibleRowRange_項目が無ければ負の範囲を返す()
    {
        Assert.Equal((-1, -1), ColorSelectorLayoutMath.ResolveVisibleRowRange(0, 0, 32, 360));
    }

    [Fact]
    internal void ResolveVisibleRowRange_表示範囲と前後の余裕を含める()
    {
        var (first, last) = ColorSelectorLayoutMath.ResolveVisibleRowRange(100, 320, 32, 320);

        Assert.Equal(8, first);
        Assert.Equal(22, last);
    }

    [Fact]
    internal void ResolveToggleWidth_テンプレートの幅が無ければ代替値を使う()
    {
        Assert.Equal(34, ColorSelectorLayoutMath.ResolveToggleWidth(30, 4, 34));
        Assert.Equal(34, ColorSelectorLayoutMath.ResolveToggleWidth(0, 0, 34));
    }

    [Fact]
    internal void IsInToggleArea_右端の操作領域だけを判定する()
    {
        Assert.False(ColorSelectorLayoutMath.IsInToggleArea(0, 300, 34));
        Assert.True(ColorSelectorLayoutMath.IsInToggleArea(266, 300, 34));
        Assert.True(ColorSelectorLayoutMath.IsInToggleArea(299, 300, 34));
    }

    [Fact]
    internal void ShouldShowTabStrip_タブが複数なら設定に関わらず出す()
    {
        Assert.True(ColorSelectorLayoutMath.ShouldShowTabStrip(2, false));
        Assert.False(ColorSelectorLayoutMath.ShouldShowTabStrip(1, false));
        Assert.True(ColorSelectorLayoutMath.ShouldShowTabStrip(1, true));
    }
}
