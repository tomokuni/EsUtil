using Xunit;

namespace EsUtil.Feature.ColorSelector.Tests.Presenter.Drawing;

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
    internal void ResolveTabColumnWidths_余白だけで幅が埋まる場合も幅を負にしない()
    {
        var tabs = (ColorSelectorTabSpec[])[
            new("代表", "representative", 0, []),
            new("色名", "named", 0, []),
        ];

        var widths = ColorSelectorLayoutMath.ResolveTabColumnWidths(tabs, 4, minimumTabWidth: 56, tabSpacing: 4);

        Assert.All(widths, width => Assert.Equal(0, width));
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

    [Fact]
    internal void ApproximateTabTitleWidth_文字数から幅を近似する()
    {
        Assert.Equal(8, ColorSelectorLayoutMath.ApproximateTabTitleWidth(""));
        Assert.Equal((2 * 11 * 0.6) + 8, ColorSelectorLayoutMath.ApproximateTabTitleWidth("代表"), precision: 6);
    }

    [Fact]
    internal void ResolveTabStripWidth_最小幅と間隔を含めて合計する()
    {
        var tabs = (ColorSelectorTabSpec[])
        [
            new("ab", "a", 0, []),
            new("abcdef", "b", 0, []),
            new("x", "c", 0, []),
        ];

        // 幅: max(56, 20) + max(56, 60) + max(56, 10) + 間隔 4 × 2
        Assert.Equal(56 + 60 + 56 + 8, ColorSelectorLayoutMath.ResolveTabStripWidth(tabs, title => title.Length * 10));
        Assert.Equal(0, ColorSelectorLayoutMath.ResolveTabStripWidth([]));
    }

    [Fact]
    internal void ResolveTabStripWidth_計測関数を省略すると文字数の近似を使う()
    {
        var tabs = (ColorSelectorTabSpec[])[new("代表", "representative", 0, [])];

        // 近似幅 21.2 は既定の最小幅 56 を下回るため、最小幅へ切り上げる
        Assert.Equal(56, ColorSelectorLayoutMath.ResolveTabStripWidth(tabs));
        Assert.Equal(
            ColorSelectorLayoutMath.ApproximateTabTitleWidth("代表"),
            ColorSelectorLayoutMath.ResolveTabStripWidth(tabs, minimumTabWidth: 1),
            precision: 6);
    }

    [Fact]
    internal void ResolvePopupWidth_タブの行を出すならタブ行の幅も含める()
    {
        var tabs = (ColorSelectorTabSpec[])
        [
            new("a", "a", 0, []),
            new("b", "b", 0, []),
            new("c", "c", 0, []),
        ];

        // タブ行: 100 × 3 + 間隔 4 × 2 = 308（格子 8 列分の 256 を超える）
        Assert.Equal(308, ColorSelectorLayoutMath.ResolvePopupWidth(0, showTabStrip: true, tabs, contentWidth: 0, title => 100));
        Assert.Equal(256, ColorSelectorLayoutMath.ResolvePopupWidth(0, showTabStrip: false, tabs, contentWidth: 0, title => 100));
        Assert.Equal(308, ColorSelectorLayoutMath.ResolvePopupWidth(0, showTabStrip: true, tabs, contentWidth: 0, title => 100, minimumTabWidth: 50, tabSpacing: 4));
    }

    [Fact]
    internal void CalculateSwatchRows_0件や負の入力は0行にする()
    {
        Assert.Equal(0, ColorSelectorLayoutMath.CalculateSwatchRows(0, 6));
        Assert.Equal(0, ColorSelectorLayoutMath.CalculateSwatchRows(-3, 6));
    }

    [Fact]
    internal void CalculateSwatchRows_列数が1未満なら1列として折り返す()
    {
        Assert.Equal(5, ColorSelectorLayoutMath.CalculateSwatchRows(5, 0));
        Assert.Equal(5, ColorSelectorLayoutMath.CalculateSwatchRows(5, -2));
    }

    [Theory]
    [InlineData(0, 32)]
    [InlineData(-1, 32)]
    [InlineData(1, 32)]
    [InlineData(20, 640)]
    internal void CalculateSwatchGridWidth_列数が1未満なら1列分にする(int columns, double expected)
    {
        Assert.Equal(expected, ColorSelectorLayoutMath.CalculateSwatchGridWidth(columns));
    }

    [Theory]
    [InlineData(8, 256)]
    [InlineData(20, 640)]
    internal void ResolveSwatchGridWidth_上限が無ければセル数へ並べる(int columns, double expected)
    {
        Assert.Equal(expected, ColorSelectorLayoutMath.ResolveSwatchGridWidth(columns, 0));
    }

    [Fact]
    internal void ResolveSwatchGridWidth_表示領域より広いときは表示領域へ丸める()
    {
        Assert.Equal(300, ColorSelectorLayoutMath.ResolveSwatchGridWidth(20, 300));
    }

    [Fact]
    internal void ResolveTabColumnWidths_空のタブ一覧は空を返す()
    {
        Assert.Empty(ColorSelectorLayoutMath.ResolveTabColumnWidths([], 400));
    }

    [Fact]
    internal void ResolveTabColumnWidths_幅が余るときは各タブへ均等に配る()
    {
        var tabs = (ColorSelectorTabSpec[])
        [
            new("代表", "representative", 0, []),
            new("色名", "named", 0, []),
        ];

        // 最低幅 56 × 2 + 間隔 4 = 116。 余り 484 を 2 等分して各 242 を足す
        var widths = ColorSelectorLayoutMath.ResolveTabColumnWidths(tabs, 600);
        Assert.Equal(2, widths.Count);
        Assert.Equal(298, widths[0], precision: 6);
        Assert.Equal(298, widths[1], precision: 6);
        Assert.Equal(600, widths.Sum() + 4, precision: 6);
    }

    [Fact]
    internal void ResolveTabColumnWidths_計測関数の値を使う()
    {
        var tabs = (ColorSelectorTabSpec[])
        [
            new("a", "a", 0, []),
            new("bbbbbb", "b", 0, []),
        ];

        // 幅 400、最低幅 56: 1 つ目 56、2 つ目 120、合計 176 + 間隔 4 = 180。 余り 220 を 2 等分して +110
        var widths = ColorSelectorLayoutMath.ResolveTabColumnWidths(tabs, 400, title => title.Length * 20, minimumTabWidth: 56, tabSpacing: 4);
        Assert.Equal(166, widths[0], precision: 6);
        Assert.Equal(230, widths[1], precision: 6);
    }

    [Fact]
    internal void ResolveTabStripWidth_nullのタブ一覧は例外を送出する()
        => Assert.Throws<ArgumentNullException>(() => ColorSelectorLayoutMath.ResolveTabStripWidth(null!));

    [Fact]
    internal void ResolveTabColumnWidths_nullのタブ一覧は例外を送出する()
        => Assert.Throws<ArgumentNullException>(() => ColorSelectorLayoutMath.ResolveTabColumnWidths(null!, 400));

    [Fact]
    internal void ResolvePopupWidth_nullのタブ一覧は例外を送出する()
        => Assert.Throws<ArgumentNullException>(() => ColorSelectorLayoutMath.ResolvePopupWidth(0, false, null!, 0));

    [Fact]
    internal void ResolvePopupWidth_内容が広いときは上限を設けず内容の幅にする()
        => Assert.Equal(900, ColorSelectorLayoutMath.ResolvePopupWidth(320, false, [], contentWidth: 900));

    [Fact]
    internal void ResolveTabStripWidth_右端のボタンの幅とその前の余白を含める()
    {
        var tabs = (ColorSelectorTabSpec[])
        [
            new("代表", "representative", 0, []),
            new("色名", "named", 0, []),
        ];

        // タブ 56 × 2 + 間隔 4 = 116。 ボタン 22 とその前の間隔 4 を足して 142
        Assert.Equal(142, ColorSelectorLayoutMath.ResolveTabStripWidth(tabs, minimumTabWidth: 56, trailingWidth: 22));

        // タブが無ければ行を出さないため 0
        Assert.Equal(0, ColorSelectorLayoutMath.ResolveTabStripWidth([], trailingWidth: 22));
    }

    [Fact]
    internal void ResolveTabColumnWidths_右端のボタンの幅はタブへ配らない()
    {
        var tabs = (ColorSelectorTabSpec[])
        [
            new("代表", "representative", 0, []),
            new("色名", "named", 0, []),
        ];

        // 幅 600、ボタン 22 + その前の間隔 4 + タブ間の間隔 4 を除いた 570 を 2 タブへ均等割りする
        var widths = ColorSelectorLayoutMath.ResolveTabColumnWidths(tabs, 600, minimumTabWidth: 56, tabSpacing: 4, trailingWidth: 22);

        Assert.Equal(285, widths[0], precision: 6);
        Assert.Equal(285, widths[1], precision: 6);
        Assert.Equal(600, widths.Sum() + 4 + 4 + 22, precision: 6);
    }

    [Fact]
    internal void ResolvePopupWidth_右端のボタンの幅も含める()
    {
        var tabs = (ColorSelectorTabSpec[])[new("a", "a", 0, [])];

        // タブ 100 + 間隔 4 + ボタン 22 = 126 だが、格子 8 列分の 256 が下限になる
        Assert.Equal(256, ColorSelectorLayoutMath.ResolvePopupWidth(0, showTabStrip: true, tabs, contentWidth: 0, title => 100, trailingWidth: 22));

        var wideTabs = (ColorSelectorTabSpec[])
        [
            new("a", "a", 0, []),
            new("b", "b", 0, []),
            new("c", "c", 0, []),
        ];

        // タブ 100 × 3 + 間隔 4 × 3（タブ間 2 + ボタンの前 1）+ ボタン 22 = 334
        Assert.Equal(334, ColorSelectorLayoutMath.ResolvePopupWidth(0, showTabStrip: true, wideTabs, contentWidth: 0, title => 100, trailingWidth: 22));
    }

    [Fact]
    internal void ResolveTabMinimumWidth_標準タブの最大幅と共通の下限の大きい方にする()
    {
        Assert.Equal(56, ColorSelectorLayoutMath.ResolveTabMinimumWidth(_ => 20));
        Assert.Equal(120, ColorSelectorLayoutMath.ResolveTabMinimumWidth(title => title == "テーマ" ? 120 : 20));
        Assert.Equal(
            Math.Max(
                ColorSelectorMetrics.MinTabWidth,
                ColorSelectorPresenter.StandardTabTitles.Select(static title => ColorSelectorLayoutMath.ApproximateTabTitleWidth(title)).Max()),
            ColorSelectorLayoutMath.ResolveTabMinimumWidth(),
            precision: 6);
    }

    [Theory]
    [InlineData(-10, 28, 4, 0)]
    [InlineData(0, 28, 4, 0)]
    [InlineData(27, 28, 4, 0)]
    [InlineData(28, 28, 4, 1)]
    [InlineData(70, 28, 4, 2)]
    [InlineData(1000, 28, 4, 3)]
    [InlineData(10, 28, 0, -1)]
    internal void ResolveDropIndex_行の間隔から移動先の位置を求める(double y, double stride, int count, int expected)
        => Assert.Equal(expected, ColorSelectorLayoutMath.ResolveDropIndex(y, stride, count));

    [Fact]
    internal void ResolveDropIndex_行の間隔が0以下なら例外を送出する()
        => Assert.Throws<ArgumentOutOfRangeException>(() => ColorSelectorLayoutMath.ResolveDropIndex(10, 0, 3));

    [Theory]
    [InlineData(10, 10, false)]
    [InlineData(10, 13, false)]
    [InlineData(10, 14, true)]
    [InlineData(10, 6, true)]
    internal void ShouldStartDrag_しきい値以上の移動で開始する(double startY, double currentY, bool expected)
        => Assert.Equal(expected, ColorSelectorLayoutMath.ShouldStartDrag(startY, currentY));

    [Fact]
    internal void ResolvePopupContentWidth_リストの計測結果と格子幅の大きい方を返す()
    {
        var tabs = (ColorSelectorTabSpec[])
        [
            new("代表", "representative", 8, []),
            new("色名", "named", 0, []),
            new("枠線", "custom:枠線", 0, []),
            new("Picker", "picker", 0, [], IsPicker: true),
        ];

        Assert.Equal(8 * ColorSelectorMetrics.SwatchCellSize, ColorSelectorLayoutMath.ResolvePopupContentWidth(tabs, static _ => 120));
        Assert.Equal(400, ColorSelectorLayoutMath.ResolvePopupContentWidth(tabs, static tab => tab.Key == "custom:枠線" ? 400 : 0));
        Assert.Equal(256, ColorSelectorLayoutMath.ResolvePopupContentWidth(tabs));
        Assert.Equal(0, ColorSelectorLayoutMath.ResolvePopupContentWidth([new("Picker", "picker", 0, [], IsPicker: true)]));
        Assert.Throws<ArgumentNullException>(() => ColorSelectorLayoutMath.ResolvePopupContentWidth(null!));
    }

    [Fact]
    internal void ResolvePopupWidth_計測関数から内容幅とタブ行の幅を求める()
    {
        var tabs = (ColorSelectorTabSpec[])
        [
            new("色名", "named", 0, []),
        ];

        var width = ColorSelectorLayoutMath.ResolvePopupWidth(0, showTabStrip: false, tabs, static _ => 400);

        Assert.Equal(400, width);
        Assert.Equal(256, ColorSelectorLayoutMath.ResolvePopupWidth(0, showTabStrip: false, tabs, null));

        var wide = (ColorSelectorTabSpec[])
        [
            new("とても長いタブの題名", "custom:長い", 0, []),
            new("色名", "named", 0, []),
        ];

        // タブ行: 200 × 2 + 間隔 4 = 404（内容 300・格子 8 列分 256 より広い）
        Assert.Equal(
            404,
            ColorSelectorLayoutMath.ResolvePopupWidth(0, showTabStrip: true, wide, static _ => 300, static _ => 200));
    }

    [Fact]
    internal void ApproximateTabTitleWidth_文字幅を指定できる()
    {
        Assert.Equal((3 * 7.0) + ColorSelectorMetrics.CategoryTabHorizontalPadding, ColorSelectorLayoutMath.ApproximateTabTitleWidth("あいう", 7.0), precision: 6);
        Assert.Equal(
            ColorSelectorLayoutMath.ApproximateTabTitleWidth("代表", ColorSelectorMetrics.CategoryTabFontSize * 0.6),
            ColorSelectorLayoutMath.ApproximateTabTitleWidth("代表"),
            precision: 6);
    }

    [Fact]
    internal void ResolvePopupWidth_コントロールの幅を使わない()
    {
        var tabs = (ColorSelectorTabSpec[])[new("とても長いタブの題名 1", "custom1", 0, [])];

        var width400 = ColorSelectorLayoutMath.ResolvePopupWidth(400, true, tabs, contentWidth: 0);
        var width120 = ColorSelectorLayoutMath.ResolvePopupWidth(120, true, tabs, contentWidth: 0);

        Assert.Equal(width400, width120);
    }
}
