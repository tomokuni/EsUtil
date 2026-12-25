using EsUtil.Platform.Core.Geometry;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Geometry;

/// <summary><see cref="EsRectInt"/> の純粋計算テスト（UI 非依存・並列実行）。</summary>
/// <remarks>
/// 値型の算術のみを検証するため、UI フレームワークの初期化に依存せず <c>[Fact]</c> で並列実行する。
/// </remarks>
public class EsRectIntTests
{
    // ====================================================================
    // 境界（Right / Bottom / TopLeft / BottomRight / Center）
    // ====================================================================

    [Fact]
    internal void Right_左端と幅の和を返す()
    {
        var rect = new EsRectInt(10, 20, 100, 50);

        Assert.Equal(110, rect.Right);
    }

    [Fact]
    internal void Bottom_上端と高さの和を返す()
    {
        var rect = new EsRectInt(10, 20, 100, 50);

        Assert.Equal(70, rect.Bottom);
    }

    [Fact]
    internal void BottomRight_右端と下端を返す()
    {
        var rect = new EsRectInt(10, 20, 100, 50);

        Assert.Equal(new EsPointInt(110, 70), rect.BottomRight);
    }

    [Fact]
    internal void TopLeft_左端と上端を返す()
    {
        // 矩形の原点（画像の原点等）を UI が座標を手組みせず取り出せるようにする（BottomRight と対称）
        var rect = new EsRectInt(10, 20, 100, 50);

        Assert.Equal(new EsPointInt(10, 20), rect.TopLeft);
    }

    [Fact]
    internal void TopLeft_原点が負値でも座標をそのまま返す()
    {
        // マルチモニタ（仮想スクリーン原点が負値）でも原点を取り出せる
        var rect = new EsRectInt(-1920, -200, 100, 50);

        Assert.Equal(new EsPointInt(-1920, -200), rect.TopLeft);
    }

    [Fact]
    internal void Center_中心座標を返す()
    {
        var rect = new EsRectInt(10, 20, 100, 50);

        // 幅・高さを 2 で割った整数を左上に加算する
        Assert.Equal(new EsPointInt(60, 45), rect.Center);
    }

    [Fact]
    internal void Center_端数は切り捨てる()
    {
        var rect = new EsRectInt(0, 0, 101, 51);

        Assert.Equal(new EsPointInt(50, 25), rect.Center);
    }

    // ====================================================================
    // Contains
    // ====================================================================

    [Fact]
    internal void Contains_内側の点を含む()
    {
        var rect = new EsRectInt(10, 20, 100, 50);

        Assert.True(rect.Contains(new EsPointInt(50, 40)));
    }

    [Fact]
    internal void Contains_左端と上端を含む()
    {
        var rect = new EsRectInt(10, 20, 100, 50);

        // 左端・上端は含む（半開区間の開始側）
        Assert.True(rect.Contains(new EsPointInt(10, 20)));
    }

    [Fact]
    internal void Contains_右端と下端は含まない()
    {
        var rect = new EsRectInt(10, 20, 100, 50);

        // 右端・下端は含まない（半開区間の終端側）
        Assert.False(rect.Contains(new EsPointInt(110, 70)));
        Assert.True(rect.Contains(new EsPointInt(109, 69)));
    }

    [Fact]
    internal void Contains_外側の点を含まない()
    {
        var rect = new EsRectInt(10, 20, 100, 50);

        Assert.False(rect.Contains(new EsPointInt(9, 40)));
        Assert.False(rect.Contains(new EsPointInt(50, 19)));
    }

    [Fact]
    internal void Contains_空の矩形は常に含まない()
    {
        var rect = new EsRectInt(10, 20, 0, 0);

        Assert.False(rect.Contains(new EsPointInt(10, 20)));
    }

    // ====================================================================
    // Union（仮想スクリーン境界の算出）
    // ====================================================================

    [Fact]
    internal void Union_両者を包含する最小の矩形を返す()
    {
        var a = new EsRectInt(0, 0, 100, 100);
        var b = new EsRectInt(200, 50, 100, 100);

        var result = a.Union(b);

        Assert.Equal(new EsRectInt(0, 0, 300, 150), result);
    }

    [Fact]
    internal void Union_負の原点を持つ矩形も包含する()
    {
        // プライマリモニタが (0,0) にないマルチモニタ構成を模擬する
        var a = new EsRectInt(-1920, 0, 1920, 1080);
        var b = new EsRectInt(0, 0, 2560, 1440);

        var result = a.Union(b);

        Assert.Equal(new EsRectInt(-1920, 0, 4480, 1440), result);
    }

    [Fact]
    internal void Union_自身が空なら相手を返す()
    {
        var empty = new EsRectInt(10, 10, 0, 0);
        var other = new EsRectInt(0, 0, 100, 100);

        Assert.Equal(other, empty.Union(other));
    }

    [Fact]
    internal void Union_相手が空なら自身を返す()
    {
        var self = new EsRectInt(0, 0, 100, 100);
        var empty = new EsRectInt(10, 10, 0, 0);

        Assert.Equal(self, self.Union(empty));
    }

    [Fact]
    internal void ResolveUnion_nullまたは空はEmptyを返す()
    {
        Assert.Equal(EsRectInt.Empty, EsRectInt.ResolveUnion(null));
        Assert.Equal(EsRectInt.Empty, EsRectInt.ResolveUnion([]));
        Assert.Equal(EsRectInt.Empty, EsRectInt.ResolveUnion([EsRectInt.Empty, new EsRectInt(10, 10, 0, 10)]));
    }

    [Fact]
    internal void ResolveUnion_有効な矩形を含む最小の矩形を返す()
    {
        EsRectInt[] rects =
        [
            EsRectInt.Empty,
            new EsRectInt(-1920, 0, 1920, 1080),
            new EsRectInt(0, 0, 2560, 1440),
        ];

        Assert.Equal(new EsRectInt(-1920, 0, 4480, 1440), EsRectInt.ResolveUnion(rects));
    }

    // ====================================================================
    // Empty / Size / 生成
    // ====================================================================

    [Fact]
    internal void Empty_は全て0()
    {
        Assert.Equal(new EsRectInt(0, 0, 0, 0), EsRectInt.Empty);
    }

    [Fact]
    internal void Size_幅と高さを返す()
    {
        Assert.Equal(new EsSizeInt(100, 50), new EsRectInt(10, 20, 100, 50).Size);
    }

    [Fact]
    internal void TopRight_BottomLeft_残る二つの角を返す()
    {
        var rect = new EsRectInt(10, 20, 100, 50);

        Assert.Equal(new EsPointInt(110, 20), rect.TopRight);
        Assert.Equal(new EsPointInt(10, 70), rect.BottomLeft);
    }

    [Fact]
    internal void FromLTRB_四辺から幅と高さを求める()
    {
        Assert.Equal(new EsRectInt(10, 20, 30, 40), EsRectInt.FromLTRB(10, 20, 40, 60));
    }

    [Fact]
    internal void FromPoints_二点を対角とする矩形を返す()
    {
        Assert.Equal(new EsRectInt(10, 20, 30, 40), EsRectInt.FromPoints(new EsPointInt(10, 20), new EsPointInt(40, 60)));
    }

    [Fact]
    internal void FromEsRect_既定は四捨五入で成分ごとに丸める()
    {
        Assert.Equal(new EsRectInt(2, 3, 4, 5), EsRectInt.FromEsRect(new EsRect(1.5, 2.5, 3.5, 4.5)));
    }

    [Fact]
    internal void FromEsRect_丸め方法を指定できる()
    {
        Assert.Equal(new EsRectInt(1, 1, 1, 1), EsRectInt.FromEsRect(new EsRect(1.9, 1.9, 1.9, 1.9), EsRounding.Truncate));
    }

    // ====================================================================
    // With系 / Offset / Inflate
    // ====================================================================

    [Fact]
    internal void With系_指定した成分だけを差し替える()
    {
        var rect = new EsRectInt(1, 2, 3, 4);

        Assert.Equal(new EsRectInt(9, 2, 3, 4), rect.WithX(9));
        Assert.Equal(new EsRectInt(1, 9, 3, 4), rect.WithY(9));
        Assert.Equal(new EsRectInt(1, 2, 9, 4), rect.WithWidth(9));
        Assert.Equal(new EsRectInt(1, 2, 3, 9), rect.WithHeight(9));
    }

    [Fact]
    internal void Offset_位置だけを平行移動する()
    {
        Assert.Equal(new EsRectInt(11, 22, 3, 4), new EsRectInt(1, 2, 3, 4).Offset(10, 20));
    }

    [Fact]
    internal void Inflate_四辺を広げる()
    {
        Assert.Equal(new EsRectInt(-2, -3, 9, 14), new EsRectInt(1, 2, 3, 4).Inflate(3, 5));
    }

    [Fact]
    internal void ClampToArea_領域内の矩形は変更しない()
        => Assert.Equal(new EsRectInt(10, 20, 30, 40), new EsRectInt(10, 20, 30, 40).ClampToArea(new EsSizeInt(200, 100)));

    [Fact]
    internal void ClampToArea_領域外の矩形を交差部分へ縮める()
        => Assert.Equal(new EsRectInt(0, 0, 195, 95), new EsRectInt(-5, -5, 200, 100).ClampToArea(new EsSizeInt(200, 100)));

    [Fact]
    internal void ClampToArea_領域の外にある矩形は0へなる()
        => Assert.Equal(new EsRectInt(200, 100, 0, 0), new EsRectInt(250, 120, 30, 40).ClampToArea(new EsSizeInt(200, 100)));

    // ====================================================================
    // Contains(Rect) / Intersects / Intersect
    // ====================================================================

    [Fact]
    internal void Contains_矩形を完全に含むかを判定する()
    {
        var rect = new EsRectInt(0, 0, 100, 100);

        Assert.True(rect.Contains(new EsRectInt(10, 10, 20, 20)));
        Assert.False(rect.Contains(new EsRectInt(90, 90, 20, 20)));
    }

    [Theory]
    [InlineData(50, 50, 100, 100, true)]
    [InlineData(100, 0, 50, 50, false)]
    [InlineData(200, 0, 50, 50, false)]
    internal void Intersects_接触のみは偽(int x, int y, int w, int h, bool expected)
    {
        Assert.Equal(expected, new EsRectInt(0, 0, 100, 100).Intersects(new EsRectInt(x, y, w, h)));
    }

    [Fact]
    internal void Intersect_重なる部分を返す()
    {
        Assert.Equal(new EsRectInt(50, 60, 50, 40), new EsRectInt(0, 0, 100, 100).Intersect(new EsRectInt(50, 60, 100, 100)));
    }

    [Fact]
    internal void Intersect_重なりが無ければ左上を保った空の矩形を返す()
    {
        var result = new EsRectInt(0, 0, 100, 100).Intersect(new EsRectInt(200, 200, 50, 50));

        Assert.True(result.IsEmpty);
        Assert.Equal(200, result.X);
        Assert.Equal(200, result.Y);
    }

    // ====================================================================
    // Union(Point) / ToEsRect / タプル
    // ====================================================================

    [Fact]
    internal void Union_点を含む矩形を返す()
    {
        Assert.Equal(new EsRectInt(0, 0, 150, 150), new EsRectInt(0, 0, 100, 100).Union(new EsPointInt(150, 150)));
    }

    [Fact]
    internal void Union_空の矩形と点は面積0の矩形を返す()
    {
        Assert.Equal(new EsRectInt(5, 6, 0, 0), EsRectInt.Empty.Union(new EsPointInt(5, 6)));
    }

    [Fact]
    internal void ToEsRect_成分をそのまま引き継ぐ()
    {
        Assert.Equal(new EsRect(10, 20, 30, 40), new EsRectInt(10, 20, 30, 40).ToEsRect());
    }

    [Fact]
    internal void FromTuple_ToTuple_タプルと往復する()
    {
        Assert.Equal(new EsRectInt(1, 2, 3, 4), EsRectInt.FromTuple((1, 2, 3, 4)));
        Assert.Equal((1, 2, 3, 4), new EsRectInt(1, 2, 3, 4).ToTuple());
    }

    [Fact]
    internal void Deconstruct_タプルへ分解できる()
    {
        var (x, y, width, height) = new EsRectInt(1, 2, 3, 4);

        Assert.Equal(1, x);
        Assert.Equal(2, y);
        Assert.Equal(3, width);
        Assert.Equal(4, height);
    }
}
