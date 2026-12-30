using Xunit;

namespace EsUtil.Feature.ColorSelector.Tests;

/// <summary><see cref="ColorSelectorCustomTab"/> の単体テスト（並べ方の判定と行からの構築）。</summary>
public class ColorSelectorCustomTabTests
{
    [Fact]
    internal void IsList_列数が0以下で行が無ければ一覧表示になる()
    {
        var colors = (ColorSelectorCustomColor[])[new("赤", "#FF0000")];

        Assert.True(new ColorSelectorCustomTab("タブ", colors).IsList);
        Assert.True(new ColorSelectorCustomTab("タブ", colors, 0).IsList);
        Assert.True(new ColorSelectorCustomTab("タブ", colors, -1).IsList);
    }

    [Fact]
    internal void IsList_列数が1以上なら一覧表示にならない()
    {
        var colors = (ColorSelectorCustomColor[])[new("赤", "#FF0000")];

        Assert.False(new ColorSelectorCustomTab("タブ", colors, 1).IsList);
        Assert.False(new ColorSelectorCustomTab("タブ", colors, 8).IsList);
    }

    [Fact]
    internal void IsList_行の並びがあるなら一覧表示にならない()
    {
        var tab = new ColorSelectorCustomTab(
            "タブ",
            rows: [[new ColorSelectorCustomColor("赤", "#FF0000")]]);

        Assert.False(tab.IsList);
    }

    [Fact]
    internal void 行から構築すると色を平坦化し行の並びを保持する()
    {
        IReadOnlyList<IReadOnlyList<ColorSelectorCustomColor>> rows =
        [
            [new("赤", "#FF0000"), new("緑", "#00FF00")],
            [new("青", "#0000FF")],
        ];

        var tab = new ColorSelectorCustomTab("タブ", rows);

        Assert.Same(rows, tab.Rows);
        Assert.Equal(3, tab.Colors.Count);
        Assert.Equal(["赤", "緑", "青"], tab.Colors.Select(static color => color.Name));
        Assert.Equal(0, tab.Columns);
    }

    [Fact]
    internal void 行から構築するとnullの行は空の行として平坦化する()
    {
        var rows = (IReadOnlyList<IReadOnlyList<ColorSelectorCustomColor>>)[null!, [new("赤", "#FF0000")]];

        var tab = new ColorSelectorCustomTab("タブ", rows);

        Assert.Equal(2, tab.Rows.Count);
        Assert.Equal(["赤"], tab.Colors.Select(static color => color.Name));
    }

    [Fact]
    internal void 行から構築するときnullの並びは空として扱う()
    {
        IReadOnlyList<IReadOnlyList<ColorSelectorCustomColor>> rows = null!;
        var tab = new ColorSelectorCustomTab("タブ", rows);

        Assert.Empty(tab.Rows);
        Assert.Empty(tab.Colors);
        Assert.True(tab.IsList);
    }
}
