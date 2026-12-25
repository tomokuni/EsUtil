using EsUtil.Platform.Core.Geometry;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Geometry;

/// <summary><see cref="EsPoint"/> の表示整形と領域クランプのテスト（UI 非依存・並列実行）。</summary>
/// <remarks>
/// 座標ラベルの文言と領域クランプのみを検証するため、UI フレームワークのヘッドレス初期化に依存せず<br/>
/// <c>[Fact]</c> で並列実行する。
/// </remarks>
public class EsPointTests
{
    // ====================================================================
    // Format（表示用の整形）
    // ====================================================================

    [Fact]
    internal void Format_標準桁数と特殊値を整形する()
    {
        Assert.Equal("(123, 457)", new EsPoint(123.4, 456.7).Format());
        Assert.Equal("(123.40, 456.70)", new EsPoint(123.4, 456.7).Format(2));
        Assert.Equal("(0, 0)", new EsPoint(0, 0).Format());
        Assert.Equal("(-5, -10)", new EsPoint(-5, -10).Format());

        var point = new EsPoint(12.6, -3.4);
        Assert.Equal(point.Format(), point.Format(0));
    }

    [Fact]
    internal void Format_最大桁数を指定できる()
    {
        var text = new EsPoint(1.5, 2.5).Format(15);

        Assert.StartsWith("(1.5", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-10)]
    [InlineData(16)]
    [InlineData(int.MaxValue)]
    internal void Format_表示できない桁数は例外(int decimals)
        => Assert.Throws<ArgumentOutOfRangeException>(() => new EsPoint(1, 2).Format(decimals));

    // ====================================================================
    // IsEmpty / Zero
    // ====================================================================

    [Fact]
    internal void Zero_は原点()
    {
        Assert.Equal(new EsPoint(0, 0), EsPoint.Zero);
    }

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(0, 1, false)]
    [InlineData(1, 0, false)]
    internal void IsEmpty_XとYがともに0の場合のみ真(double x, double y, bool expected)
    {
        Assert.Equal(expected, new EsPoint(x, y).IsEmpty);
    }

    [Fact]
    internal void IsEmpty_負のゼロも空として扱う()
    {
        var point = new EsPoint(-0.0, 0);

        // 値が本当に負のゼロであることを確かめてから判定する（0 と同じ値であることを前提にしない）
        Assert.True(double.IsNegative(point.X));
        Assert.True(point.IsEmpty);
    }

    // ====================================================================
    // WithX / WithY / Offset
    // ====================================================================

    [Fact]
    internal void 成分と位置_差し替えを適用する()
    {
        var point = new EsPoint(1, 2);

        Assert.Equal(new EsPoint(9, 2), point.WithX(9));
        Assert.Equal(new EsPoint(1, 9), point.WithY(9));
        Assert.Equal(new EsPoint(11, 22), new EsPoint(1, 2).Offset(10, 20));
    }

    [Fact]
    internal void クランプ_領域外と負の座標を内側へ収める()
    {
        Assert.Equal(new EsPoint(200, 100), new EsPoint(250, 150).ClampToArea(new EsSize(200, 100)));
        Assert.Equal(new EsPoint(10, 20), new EsPoint(-5, -10).ClampTo(new EsRect(10, 20, 100, 50)));
    }

    // ====================================================================
    // DistanceTo
    // ====================================================================

    [Fact]
    internal void DistanceTo_座標間と自分自身の距離を返す()
    {
        var point = new EsPoint(7, 8);
        Assert.Equal(5, new EsPoint(0, 0).DistanceTo(new EsPoint(3, 4)));
        Assert.Equal(0, point.DistanceTo(point));
    }

    // ====================================================================
    // NearlyEquals
    // ====================================================================

    [Fact]
    internal void NearlyEquals_許容誤差内と差が大きい場合を判定する()
    {
        Assert.True(new EsPoint(1, 2).NearlyEquals(new EsPoint(1 + 1e-12, 2)));
        Assert.False(new EsPoint(1, 2).NearlyEquals(new EsPoint(1.001, 2)));
    }

    // ====================================================================
    // 演算子
    // ====================================================================

    [Fact]
    internal void Add_座標とベクターを成分ごとに加算する()
    {
        Assert.Equal(new EsPoint(4, 6), new EsPoint(1, 2) + new EsPoint(3, 4));
        Assert.Equal(new EsPoint(11, 22), new EsPoint(1, 2) + new EsVector(10, 20));
    }

    [Fact]
    internal void Subtract_座標とベクターを成分ごとに計算する()
    {
        Assert.Equal(new EsVector(2, 2), new EsPoint(3, 4) - new EsPoint(1, 2));
        Assert.Equal(new EsPoint(-9, -18), new EsPoint(1, 2) - new EsVector(10, 20));
    }

    [Fact]
    internal void UnaryNegate_成分の符号を反転する()
    {
        Assert.Equal(new EsPoint(-1, -2), -new EsPoint(1, 2));
    }

    [Fact]
    internal void Multiply_係数倍を両側で許容する()
    {
        Assert.Equal(new EsPoint(2, 4), new EsPoint(1, 2) * 2);
        Assert.Equal(new EsPoint(2, 4), 2 * new EsPoint(1, 2));
    }

    [Fact]
    internal void Divide_成分ごとに除算する()
    {
        Assert.Equal(new EsPoint(1, 2), new EsPoint(4, 8) / 4);
    }

    // ====================================================================
    // 型変換・タプル
    // ====================================================================

    [Fact]
    internal void ToEsVector_成分をそのまま引き継ぐ()
    {
        Assert.Equal(new EsVector(3, 4), new EsPoint(3, 4).ToEsVector());
    }

    [Fact]
    internal void FromTuple_ToTuple_タプルと往復する()
    {
        Assert.Equal(new EsPoint(3, 4), EsPoint.FromTuple((3, 4)));
        Assert.Equal((3, 4), new EsPoint(3, 4).ToTuple());
    }

    [Fact]
    internal void Deconstruct_タプルへ分解できる()
    {
        var (x, y) = new EsPoint(3, 4);

        Assert.Equal(3, x);
        Assert.Equal(4, y);
    }
}
