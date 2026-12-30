using EsUtil.Platform.Core.Palette;
using Xunit;

namespace EsUtil.Feature.ColorSelector.Tests;

/// <summary><see cref="ColorSelectorTabSpec"/> の単体テスト（行・列の解釈と列数の差し替え）。</summary>
public class ColorSelectorTabSpecTests
{
    private static ColorSelectorItem Item(string label) => new(label, label, ColorSelectorCategory.Named);

    [Theory]
    [InlineData(0, true)]
    [InlineData(-1, true)]
    [InlineData(1, false)]
    [InlineData(8, false)]
    internal void IsList_列数が0以下なら一覧表示になる(int columns, bool expected)
        => Assert.Equal(expected, new ColorSelectorTabSpec("t", "k", columns, []).IsList);

    [Fact]
    internal void HasRows_行の並びが空ならfalseになる()
    {
        Assert.False(new ColorSelectorTabSpec("t", "k", 0, []).HasRows);
        Assert.False(new ColorSelectorTabSpec("t", "k", 0, [], Rows: []).HasRows);
        Assert.True(new ColorSelectorTabSpec("t", "k", 0, [], Rows: [[Item("a")]]).HasRows);
    }

    [Fact]
    internal void GridColumns_行が無ければ列数を1以上に丸める()
    {
        Assert.Equal(8, new ColorSelectorTabSpec("t", "k", 8, []).GridColumns);
        Assert.Equal(1, new ColorSelectorTabSpec("t", "k", 0, []).GridColumns);
        Assert.Equal(1, new ColorSelectorTabSpec("t", "k", -2, []).GridColumns);
    }

    [Fact]
    internal void GridColumns_行があれば最も長い行の数になる()
    {
        var tab = new ColorSelectorTabSpec(
            "t",
            "k",
            3,
            [Item("a"), Item("b"), Item("c")],
            Rows: [[Item("a")], [Item("b"), Item("c"), Item("d")]]);

        Assert.Equal(3, tab.GridColumns);
    }

    [Fact]
    internal void GridRows_行が無ければ列数で折り返す()
    {
        var tab = new ColorSelectorTabSpec("t", "k", 2, [Item("a"), Item("b"), Item("c")]);

        var rows = tab.GridRows;

        Assert.Equal(2, rows.Count);
        Assert.Equal(["a", "b"], rows[0].Select(static item => item.Label));
        Assert.Equal(["c"], rows[1].Select(static item => item.Label));
    }

    [Fact]
    internal void GridRows_列数が0なら1列ずつ折り返す()
    {
        var tab = new ColorSelectorTabSpec("t", "k", 0, [Item("a"), Item("b")]);

        var rows = tab.GridRows;

        Assert.Equal(2, rows.Count);
        Assert.All(rows, row => Assert.Single(row));
    }

    [Fact]
    internal void GridRows_項目が無ければ空を返す()
        => Assert.Empty(new ColorSelectorTabSpec("t", "k", 4, []).GridRows);

    [Fact]
    internal void GridRows_行があれば行の並びをそのまま返す()
    {
        IReadOnlyList<IReadOnlyList<ColorSelectorItem>> rows = [[Item("a")], [Item("b"), Item("c")]];
        var tab = new ColorSelectorTabSpec("t", "k", 0, [Item("a"), Item("b"), Item("c")], Rows: rows);

        Assert.Same(rows, tab.GridRows);
    }

    [Theory]
    [InlineData("representative", false, true)]
    [InlineData("named", false, true)]
    [InlineData("custom:枠線", false, true)]
    [InlineData("theme", false, false)]
    [InlineData("picker", true, false)]
    [InlineData("other", false, false)]
    internal void CanSwitchViewMode_表示モードを切り替えられるタブかを返す(string key, bool isPicker, bool expected)
        => Assert.Equal(expected, new ColorSelectorTabSpec("t", key, 0, [], IsPicker: isPicker).CanSwitchViewMode);

    [Theory]
    [InlineData("representative", 0, ColorSelectorViewMode.List, ColorSelectorViewMode.SwatchGrid, ColorSelectorViewMode.List)]
    [InlineData("named", 0, ColorSelectorViewMode.List, ColorSelectorViewMode.SwatchGrid, ColorSelectorViewMode.SwatchGrid)]
    [InlineData("custom:枠線", 4, ColorSelectorViewMode.List, ColorSelectorViewMode.List, ColorSelectorViewMode.SwatchGrid)]
    [InlineData("custom:枠線", 0, ColorSelectorViewMode.SwatchGrid, ColorSelectorViewMode.SwatchGrid, ColorSelectorViewMode.List)]
    [InlineData("theme", 0, ColorSelectorViewMode.SwatchGrid, ColorSelectorViewMode.SwatchGrid, ColorSelectorViewMode.List)]
    internal void ResolveViewMode_タブの種別に応じた現在の表示モードを返す(
        string key,
        int columns,
        ColorSelectorViewMode representativeMode,
        ColorSelectorViewMode namedMode,
        ColorSelectorViewMode expected)
    {
        var tab = new ColorSelectorTabSpec("t", key, columns, []);

        Assert.Equal(expected, tab.ResolveViewMode(representativeMode, namedMode));
    }

    [Fact]
    internal void WithColumns_同じ列数なら同じインスタンスを返す()
    {
        var tab = new ColorSelectorTabSpec("t", "k", 8, [Item("a")]);

        Assert.Same(tab, tab.WithColumns(8));
    }

    [Fact]
    internal void WithColumns_列数だけを差し替えた別のタブを返す()
    {
        IReadOnlyList<IReadOnlyList<ColorSelectorItem>> rows = [[Item("a")], [Item("b")]];
        var items = new[] { Item("a"), Item("b") };
        var tab = new ColorSelectorTabSpec("代表", "representative", 8, items, IsPicker: true, Rows: rows);

        var changed = tab.WithColumns(0);

        Assert.NotSame(tab, changed);
        Assert.Equal(0, changed.Columns);
        Assert.Equal(tab.Title, changed.Title);
        Assert.Equal(tab.Key, changed.Key);
        Assert.Same(items, changed.Items);
        Assert.True(changed.IsPicker);
        Assert.Same(rows, changed.Rows);
        Assert.Equal(8, tab.Columns);
    }
}
