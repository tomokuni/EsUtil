using EsUtil.Platform.Core.Palette;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Palette;

/// <summary><see cref="RepresentativeColorPalette"/> の純粋計算テスト（UI 非依存・並列実行）。</summary>
public class RepresentativeColorPaletteTests
{
    [Fact]
    internal void All_代表色を色相順の固定順で返す()
    {
        var names = RepresentativeColorPalette.All.Select(entry => entry.Name).ToArray();

        Assert.Equal(
            ["黒", "炭黒", "濃灰色", "灰色", "薄灰色", "明灰色", "薄白", "白",
             "極濃赤", "濃赤", "赤", "灰赤", "明赤", "薄赤", "淡赤", "最薄赤",
             "極濃橙", "濃橙", "橙", "灰橙", "明橙", "薄橙", "淡橙", "最薄橙",
             "極濃茶", "濃茶", "茶", "灰茶", "明茶", "薄茶", "淡茶", "最薄茶",
             "極濃ベージュ", "濃ベージュ", "ベージュ", "灰ベージュ", "明ベージュ", "薄ベージュ", "淡ベージュ", "最薄ベージュ",
             "極濃黄", "濃黄", "黄", "灰黄", "明黄", "薄黄", "淡黄", "最薄黄",
             "極濃黄緑", "濃黄緑", "黄緑", "灰黄緑", "明黄緑", "薄黄緑", "淡黄緑", "最薄黄緑",
             "極濃緑", "濃緑", "緑", "灰緑", "明緑", "薄緑", "淡緑", "最薄緑",
             "極濃青緑", "濃青緑", "青緑", "灰青緑", "明青緑", "薄青緑", "淡青緑", "最薄青緑",
             "極濃水色", "濃水色", "水色", "灰水色", "明水色", "薄水色", "淡水色", "最薄水色",
             "極濃青", "濃青", "青", "灰青", "明青", "薄青", "淡青", "最薄青",
             "極濃藍", "濃藍", "藍", "灰藍", "明藍", "薄藍", "淡藍", "最薄藍",
             "極濃紫", "濃紫", "紫", "灰紫", "明紫", "薄紫", "淡紫", "最薄紫",
             "極濃桃", "濃桃", "桃", "灰桃", "明桃", "薄桃", "淡桃", "最薄桃"],
            names);
    }

    [Fact]
    internal void All_代表色は112色で名前も値も重複しない()
    {
        Assert.Equal(112, RepresentativeColorPalette.All.Count);
        Assert.Equal(112, RepresentativeColorPalette.All.Select(entry => entry.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(112, RepresentativeColorPalette.All.Select(entry => entry.Color.ToArgb()).Distinct().Count());
    }

    [Fact]
    internal void All_色相の系統が赤から桃へ昇順に並ぶ()
    {
        string[] hueOrder = ["赤", "橙", "茶", "ベージュ", "黄", "黄緑", "緑", "青緑", "水色", "青", "藍", "紫", "桃"];
        var indexes = hueOrder.Select(name => IndexOfName(name)).ToArray();

        for (var i = 1; i < indexes.Length; i++)
        {
            Assert.True(indexes[i - 1] < indexes[i], $"{hueOrder[i - 1]} は {hueOrder[i]} より前にある必要があります。");
        }

        Assert.True(IndexOfName("白") < indexes[0], "無彩色は有彩色より前にある必要があります。");
    }

    [Fact]
    internal void Rows_色相の系統ごとの行に分かれている()
    {
        var rows = RepresentativeColorPalette.Rows;

        Assert.Equal(14, rows.Count);
        Assert.Equal([8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8], rows.Select(static row => row.Count));
        Assert.Equal(112, rows.Sum(static row => row.Count));
        Assert.Equal(RepresentativeColorPalette.All, rows.SelectMany(static row => row));
        Assert.All(rows[0], static entry => Assert.Equal(entry.Color.R, entry.Color.G));
        Assert.All(rows[0], static entry => Assert.Equal(entry.Color.G, entry.Color.B));
        Assert.All(rows.Skip(1), static row => Assert.Contains(row, static entry => entry.Color.R != entry.Color.G || entry.Color.G != entry.Color.B));
    }

    [Fact]
    internal void EsColor_代表色の一覧を窓口で返す()
        => Assert.Same(RepresentativeColorPalette.All, EsColor.GetRepresentativePalette());

    [Fact]
    internal void EsColor_代表色の行ごとの一覧を窓口で返す()
        => Assert.Same(RepresentativeColorPalette.Rows, EsColor.GetRepresentativeRows());

    /// <summary>代表色の一覧から、指定した色名の位置を返す。</summary>
    private static int IndexOfName(string name)
    {
        for (var i = 0; i < RepresentativeColorPalette.All.Count; i++)
        {
            if (string.Equals(RepresentativeColorPalette.All[i].Name, name, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }
}
