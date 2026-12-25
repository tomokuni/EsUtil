using EsUtil.Platform.Core.Geometry;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Geometry;

/// <summary><see cref="EsVector"/> の計算テスト（UI 非依存・並列実行）。</summary>
/// <remarks>
/// ベクターの演算はパン・ズームの各所で使われるため、長さ・正規化・内積・外積の結果を固定する。<br/>
/// UI フレームワークの初期化に依存せず <c>[Fact]</c> で並列実行する。
/// </remarks>
public class EsVectorTests
{
    // ====================================================================
    // 定数
    // ====================================================================

    [Fact]
    internal void Zero_One_UnitX_UnitY_は既定のベクター()
    {
        Assert.Equal(new EsVector(0, 0), EsVector.Zero);
        Assert.Equal(new EsVector(1, 1), EsVector.One);
        Assert.Equal(new EsVector(1, 0), EsVector.UnitX);
        Assert.Equal(new EsVector(0, 1), EsVector.UnitY);
    }

    // ====================================================================
    // Length / LengthSquared
    // ====================================================================

    [Fact]
    internal void LengthとLengthSquared_長さと二乗を返す()
    {
        Assert.Equal(5, new EsVector(3, 4).Length);
        Assert.Equal(25, new EsVector(3, 4).LengthSquared);
        Assert.True(double.IsPositiveInfinity(new EsVector(1e200, 1e200).Length));
    }

    // ====================================================================
    // Normalize
    // ====================================================================

    [Fact]
    internal void Normalize_向きを保って単位長と安全な端点を返す()
    {
        var normalized = new EsVector(3, 4).Normalize();

        Assert.Equal(0.6, normalized.X, 10);
        Assert.Equal(0.8, normalized.Y, 10);
        Assert.Equal(1, normalized.Length, 10);
        Assert.Equal(EsVector.Zero, EsVector.Zero.Normalize());
        var negative = new EsVector(-3, 0).Normalize();
        Assert.Equal(new EsVector(-1, 0), negative);
    }

    // ====================================================================
    // Dot / Cross
    // ====================================================================

    [Theory]
    [InlineData(1, 0, 0, 1, 0)]
    [InlineData(1, 2, 3, 4, 11)]
    [InlineData(0, 0, 5, 5, 0)]
    [InlineData(-1, -2, 3, 4, -11)]
    internal void Dot_内積を返す(double ax, double ay, double bx, double by, double expected)
    {
        Assert.Equal(expected, EsVector.Dot(new EsVector(ax, ay), new EsVector(bx, by)));
    }

    [Theory]
    [InlineData(1, 0, 0, 1, 1)]
    [InlineData(1, 0, 0, -1, -1)]
    [InlineData(0, 0, 5, 5, 0)]
    internal void Cross_外積を返す(double ax, double ay, double bx, double by, double expected)
    {
        Assert.Equal(expected, EsVector.Cross(new EsVector(ax, ay), new EsVector(bx, by)));
    }

    // ====================================================================
    // Min / Max / Abs
    // ====================================================================

    [Fact]
    internal void 成分操作_MinMaxAbsと差し替えを適用する()
    {
        Assert.Equal(new EsVector(1, 2), EsVector.Min(new EsVector(1, 5), new EsVector(3, 2)));
        Assert.Equal(new EsVector(3, 5), EsVector.Max(new EsVector(1, 5), new EsVector(3, 2)));
        Assert.Equal(new EsVector(3, 4), new EsVector(-3, -4).Abs());
        var vector = new EsVector(1, 2);
        Assert.Equal(new EsVector(9, 2), vector.WithX(9));
        Assert.Equal(new EsVector(1, 9), vector.WithY(9));
    }

    // ====================================================================
    // 演算子
    // ====================================================================

    [Fact]
    internal void 算術演算_成分ごとに行う()
    {
        Assert.Equal(new EsVector(4, 6), new EsVector(1, 2) + new EsVector(3, 4));
        Assert.Equal(new EsVector(-2, -2), new EsVector(1, 2) - new EsVector(3, 4));
        Assert.Equal(new EsVector(-1, -2), -new EsVector(1, 2));
        Assert.Equal(new EsVector(2, 4), new EsVector(1, 2) * 2);
        Assert.Equal(new EsVector(2, 4), 2 * new EsVector(1, 2));
        Assert.Equal(new EsVector(1, 2), new EsVector(4, 8) / 4);
    }

    // ====================================================================
    // 型変換・タプル
    // ====================================================================

    [Fact]
    internal void 型変換とタプル_往復できる()
    {
        Assert.Equal(new EsPoint(3, 4), new EsVector(3, 4).ToEsPoint());
        Assert.Equal(new EsVector(3, 4), EsVector.FromEsPoint(new EsPoint(3, 4)));
        Assert.Equal(new EsVector(3, 4), EsVector.FromTuple((3, 4)));
        Assert.Equal((3, 4), new EsVector(3, 4).ToTuple());
        var (x, y) = new EsVector(3, 4);
        Assert.Equal(3, x);
        Assert.Equal(4, y);
    }

    [Fact]
    internal void 等価性は値で判定される()
    {
        Assert.Equal(new EsVector(3, 4), new EsVector(3, 4));
        Assert.NotEqual(new EsVector(3, 4), new EsVector(4, 3));
    }
}
