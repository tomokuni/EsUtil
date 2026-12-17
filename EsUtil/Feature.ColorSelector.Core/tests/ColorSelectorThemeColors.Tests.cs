using Xunit;

namespace EsUtil.Feature.ColorSelector.Tests;

/// <summary><see cref="ColorSelectorThemeColors"/> の単体テスト（テーマの色の項目化と共通の並び）。</summary>
public class ColorSelectorThemeColorsTests
{
    [Fact]
    internal void CreateItem_表示名と保存値と識別子を持つ()
    {
        var item = ColorSelectorThemeColors.CreateItem(new ColorSelectorThemeColor("背景", "#FFF7F8FA"));

        Assert.NotNull(item);
        Assert.Equal("テーマ: 背景", item.Label);
        Assert.Equal("#FFF7F8FA", item.Value);
        Assert.Equal(ColorSelectorCategory.Theme, item.Category);
        Assert.Equal("背景", item.ThemeKey);
    }

    [Theory]
    [InlineData("", "#FFF7F8FA")]
    [InlineData("背景", "NotAColor")]
    [InlineData("背景", "#00F7F8FA")]
    internal void CreateItem_透過や解析できない値は項目にしない(string key, string value)
    {
        Assert.Null(ColorSelectorThemeColors.CreateItem(new ColorSelectorThemeColor(key, value)));
    }

    [Fact]
    internal void CreateItems_項目にできない色を飛ばして順序を保つ()
    {
        var items = ColorSelectorThemeColors.CreateItems(
        [
            new ColorSelectorThemeColor("背景", "#FFF7F8FA"),
            new ColorSelectorThemeColor("無効", "#00000000"),
            new ColorSelectorThemeColor("文字", "#FF000000"),
        ]);

        Assert.Equal(["テーマ: 背景", "テーマ: 文字"], items.Select(item => item.Label));
    }

    [Fact]
    internal void CommonKeys_共通のテーマの色を重複なく持つ()
    {
        Assert.Equal(20, ColorSelectorThemeColors.CommonKeys.Count);
        Assert.Equal(ColorSelectorThemeColors.CommonKeys.Count, ColorSelectorThemeColors.CommonKeys.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    internal void GetLabel_接頭辞と識別子を連結する()
        => Assert.Equal("テーマ: 背景", ColorSelectorThemeColors.GetLabel("背景"));

    [Theory]
    [InlineData(" ")]
    [InlineData("\t")]
    internal void CreateItem_識別子が空白の色は項目にしない(string key)
        => Assert.Null(ColorSelectorThemeColors.CreateItem(new ColorSelectorThemeColor(key, "#FFF7F8FA")));

    [Fact]
    internal void CreateItem_識別子の前後の空白はそのまま保つ()
    {
        var item = ColorSelectorThemeColors.CreateItem(new ColorSelectorThemeColor(" 背景 ", "#FFF7F8FA"));

        Assert.NotNull(item);
        Assert.Equal("テーマ:  背景 ", item.Label);
        Assert.Equal(" 背景 ", item.ThemeKey);
    }

    [Fact]
    internal void CreateItems_nullの色の並びは例外を送出する()
        => Assert.Throws<ArgumentNullException>(() => ColorSelectorThemeColors.CreateItems(null!));

    [Fact]
    internal void CreateItems_空の並びは空を返す()
        => Assert.Empty(ColorSelectorThemeColors.CreateItems([]));
}
