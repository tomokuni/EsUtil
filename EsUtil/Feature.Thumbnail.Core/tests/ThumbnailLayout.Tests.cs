using EsUtil.Platform.Core.Geometry;
using Xunit;

namespace EsUtil.Feature.Thumbnail.Tests;

/// <summary>折り返し配置・行の高さ・下端揃え・可視範囲の単体テスト。</summary>
public class ThumbnailLayoutTests
{
    /// <summary>影を描かない前提の寸法（余白 0・名前の行 30 DIP）。</summary>
    private static readonly ThumbnailMetrics s_metrics = new(0, 30);

    /// <summary>既定の設定（画像の幅 96 DIP）で 4 件を幅 300 DIP へ並べる。</summary>
    /// <param name="heights">項目ごとの画像の高さ。</param>
    /// <param name="width">利用可能な幅。</param>
    /// <returns>配置の結果。</returns>
    private static ThumbnailLayoutResult Arrange(double[] heights, double width = 300)
        => ThumbnailCore.ResolveLayout(width, 96, heights, metrics: s_metrics);

    /// <summary>画像の高さが有限かつ0以上であることを検証する。</summary>
    /// <param name="height">検証する画像の高さ。</param>
    [Theory]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    internal void 画像の高さ_有限かつ0以上である(double height)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ThumbnailCore.ResolveLayout(300, 96, [height], metrics: s_metrics));
    }

    /// <summary>利用可能な幅に収まる列数で折り返すことを検証する。</summary>
    [Fact]
    public void 幅に収まる列数で折り返す()
    {
        // 外枠の幅 = 96（影を描かない設定では余白を持たない）。 幅 300 では 2 列（内容の余白 2 と列間 8 を確保する）
        var layout = Arrange([96, 96, 96, 96, 96]);

        Assert.Equal(2, layout.Columns);
        Assert.Equal(3, layout.Rows);
        Assert.Equal(96, layout.SlotWidth, 6);
    }

    /// <summary>利用可能な幅が項目より狭い場合でも 1 列は並べることを検証する。</summary>
    [Fact]
    public void 幅が項目より狭い場合は1列にする()
    {
        var layout = Arrange([96, 96], width: 50);

        Assert.Equal(1, layout.Columns);
    }

    /// <summary>行の高さが行内の最大の画像の高さで決まることを検証する。</summary>
    [Fact]
    public void 行の高さは行内の最大の画像の高さで決まる()
    {
        // 1 行目は高さ 40 と 100、2 行目は 40 と 40（2 列）
        var layout = Arrange([40, 100, 40, 40], width: 300);

        var first = layout.GetSlot(0);
        var second = layout.GetSlot(1);

        // 外枠の高さ = 画像 + 影の余白（片側 0）+ 名前の行（30）。 項目ごとの高さは自分の画像で決まる
        Assert.Equal(40 + 30, first.Height, 6);
        Assert.Equal(100 + 30, second.Height, 6);

        // 下端揃えにより、行の下端は行内の最大の画像の高さで決まる
        Assert.Equal(first.Bottom, second.Bottom, 6);
    }

    /// <summary>項目と名前が行内で下端揃えになることを検証する。</summary>
    [Fact]
    public void 項目は行内で下端が揃う()
    {
        var layout = Arrange([40, 100], width: 300);

        Assert.Equal(layout.GetSlot(0).Bottom, layout.GetSlot(1).Bottom, 6);
        Assert.Equal(layout.GetLabelRect(0).Bottom, layout.GetLabelRect(1).Bottom, 6);
    }

    /// <summary>行間と列間が互いに独立して効くことを検証する。</summary>
    [Fact]
    public void 行間と列間は別々に効く()
    {
        // 2 列 × 2 行になる幅。 行間だけを広げても横の間隔は変わらない
        var options = ThumbnailOptions.Default with { RowSpace = 20, ColumnSpace = 4 };
        var layout = ThumbnailCore.ResolveLayout(260, 96, [96, 96, 96, 96], options, s_metrics);

        Assert.Equal(2, layout.Columns);

        // 列間 = 列の間隔（外枠の右端から次の外枠の左端まで）
        var first = layout.GetSlot(0);
        var second = layout.GetSlot(1);
        Assert.Equal(4, second.X - first.Right, 6);

        // 行間 = 行の間隔（上の行の外枠の下端から次の行の外枠の下端まで - 行の高さ）
        var third = layout.GetSlot(2);
        Assert.Equal(20, third.Bottom - first.Bottom - first.Height, 6);
    }

    /// <summary>画像と名前の矩形が項目の外枠の内側に置かれることを検証する。</summary>
    [Fact]
    public void 画像と名前の矩形は外枠の内側に置かれる()
    {
        var layout = Arrange([96], width: 300);
        var slot = layout.GetSlot(0);

        Assert.True(slot.Contains(layout.GetImageRect(0)));
        Assert.True(slot.Contains(layout.GetLabelRect(0)));
        Assert.Equal(layout.GetImageRect(0).Bottom, layout.GetLabelRect(0).Y, 6);
    }

    /// <summary>位置から項目の添字を求めることを検証する。</summary>
    [Fact]
    public void 位置から項目の添字を求める()
    {
        var layout = Arrange([96, 96, 96], width: 300);

        Assert.Equal(0, layout.IndexAt(new EsPoint(10, 10)));
        Assert.Equal(1, layout.IndexAt(new EsPoint(layout.GetSlot(1).X + 1, layout.GetSlot(1).Y + 1)));
        Assert.Equal(-1, layout.IndexAt(new EsPoint(10_000, 10_000)));
    }

    /// <summary>複数行の配置でも、すべての項目の位置から正しい添字を求めることを検証する。</summary>
    /// <remarks>
    /// <b>行内で上端は揃わない</b>（下端を揃える）ため、上端だけを見て行を決めることはできない。
    /// 行内で高さが違う並びでも、すべての項目の位置から正しい添字が返ることを固定する。
    /// </remarks>
    [Fact]
    public void 複数行でも位置から正しい添字を求める()
    {
        // 行内で高さが違う並び（2 行目は 96 と 48 が混ざる）
        var layout = Arrange([96, 96, 96, 48, 96], width: 300);
        Assert.True(layout.Rows >= 2);

        for (var i = 0; i < layout.Count; i++)
        {
            var slot = layout.GetSlot(i);
            var center = new EsPoint(slot.X + (slot.Width / 2), slot.Y + (slot.Height / 2));
            Assert.Equal(i, layout.IndexAt(center));

            // 4 隅の内側 1 点でも同じ添字になる（丸めの境界を避けて 1 だけ内側）
            Assert.Equal(i, layout.IndexAt(new EsPoint(slot.X + 1, slot.Y + 1)));
            Assert.Equal(i, layout.IndexAt(new EsPoint(slot.Right - 1, slot.Bottom - 1)));
        }

        // すべての項目より下は「どこにも当たらない」
        var last = layout.GetSlot(layout.Count - 1);
        Assert.Equal(-1, layout.IndexAt(new EsPoint(last.X, last.Bottom + 1)));
    }

    /// <summary>ビューポートと交差する項目の範囲を返すことを検証する。</summary>
    [Fact]
    public void 見えている項目の範囲を返す()
    {
        var layout = Arrange([96, 96, 96, 96], width: 300);

        // 1 行目（0・1）の高さの途中まで見えている
        var range = layout.GetVisibleRange(0, layout.GetSlot(0).Height / 2);
        Assert.Equal(0, range.First);
        Assert.Equal(1, range.Last);

        // 2 行目だけが見えている
        var second = layout.GetSlot(2);
        var onlySecond = layout.GetVisibleRange(second.Y, second.Height);
        Assert.Equal(2, onlySecond.First);
        Assert.Equal(3, onlySecond.Last);
    }

    /// <summary>見えている項目の範囲が、すべての項目を調べた結果と一致することを検証する。</summary>
    /// <remarks>
    /// 行の境界を使って交差する行だけを調べるため、行の高さが不揃い・高さ 0・先頭より上・末尾より下でも
    /// 全件を調べた場合と同じ範囲になることを固定する。
    /// </remarks>
    [Fact]
    public void 見えている項目の範囲は全件を調べた結果と一致する()
    {
        // 行内・行間で高さが不揃いになる並び
        var heights = new[] { 96.0, 48.0, 120.0, 72.0, 96.0, 24.0, 96.0, 108.0, 60.0, 96.0, 96.0, 36.0 };

        foreach (var width in new[] { 300.0, 120.0, 2000.0 })
        {
            var layout = Arrange(heights, width);

            // スクロール位置は「項目の上端・下端・中央」と、その前後の端数を試す
            var offsets = new List<double> { -1000, -1, 0 };
            foreach (var slot in layout.Slots)
            {
                offsets.Add(slot.Y);
                offsets.Add(slot.Y + (slot.Height / 2));
                offsets.Add(slot.Bottom);
                offsets.Add(slot.Y - 0.5);
                offsets.Add(slot.Bottom + 0.5);
            }

            offsets.Add(layout.ContentSize.Height);
            offsets.Add(100_000);

            foreach (var offset in offsets)
            {
                foreach (var height in new[] { 0.0, 1.0, 50.0, 200.0, 10_000.0 })
                {
                    var expected = BruteForceVisibleRange(layout, offset, height);
                    var actual = layout.GetVisibleRange(offset, height);

                    var context = $"width={width} offset={offset} height={height} columns={layout.Columns} count={layout.Count}";
                    Assert.True(expected.First == actual.First, $"{context} 先頭 expected={expected.First} actual={actual.First}");
                    Assert.True(expected.Last == actual.Last, $"{context} 末尾 expected={expected.Last} actual={actual.Last}");
                }
            }
        }
    }

    /// <summary>すべての項目を調べて可視範囲を求める（期待値の計算）。</summary>
    /// <param name="layout">配置。</param>
    /// <param name="offsetY">スクロール位置。</param>
    /// <param name="viewportHeight">見えている高さ。</param>
    /// <returns>可視範囲。</returns>
    private static ThumbnailRange BruteForceVisibleRange(ThumbnailLayoutResult layout, double offsetY, double viewportHeight)
    {
        var top = offsetY;
        var bottom = offsetY + Math.Max(0, viewportHeight);
        var first = -1;
        var last = -1;
        for (var i = 0; i < layout.Count; i++)
        {
            var slot = layout.GetSlot(i);
            if (slot.Bottom <= top || slot.Y >= bottom)
            {
                continue;
            }

            if (first < 0)
            {
                first = i;
            }

            last = i;
        }

        if (first < 0)
        {
            for (var i = 0; i < layout.Count; i++)
            {
                var slot = layout.GetSlot(i);
                if (slot.Y <= top && top < slot.Bottom)
                {
                    return new ThumbnailRange(i, i);
                }
            }

            return ThumbnailRange.Empty;
        }

        return new ThumbnailRange(first, last);
    }

    /// <summary>項目が無い場合に空の配置と範囲を返すことを検証する。</summary>
    [Fact]
    public void 項目が無い場合は空の配置を返す()
    {
        var layout = ThumbnailCore.ResolveLayout(300, 96, []);

        Assert.Equal(0, layout.Count);
        Assert.Equal(ThumbnailRange.Empty, layout.GetVisibleRange(0, 100));
        Assert.Equal(-1, layout.IndexAt(new EsPoint(0, 0)));
    }

    /// <summary>画像の表示高さが縦横比を保つことを検証する。</summary>
    [Fact]
    public void 画像の表示高さは縦横比を保つ()
    {
        Assert.Equal(48, ThumbnailPresenter.ResolveImageHeight(96, 200, 100), 6);
        Assert.Equal(192, ThumbnailPresenter.ResolveImageHeight(96, 100, 200), 6);
        Assert.Equal(96, ThumbnailPresenter.ResolveImageHeight(96, 0, 0), 6);
    }

    /// <summary>負の画像の高さを拒否することを検証する。</summary>
    [Fact]
    public void 負の高さは拒否する()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Arrange([-1]));
    }
}
