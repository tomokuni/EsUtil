using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Svg;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Svg;

/// <summary><see cref="SvgPathFitMath"/> の単体テスト（外接矩形を枠いっぱいへ内接させる変換）。</summary>
/// <remarks>
/// 各 UI の描画層が同じ拡大率・平行移動を使えるようにするための規則を固定する。<br/>
/// 枠へ内接させる式（拡大率は縦横の小さい方・余白を均等に割り付ける）と、退化した入力の扱いを検証する。
/// </remarks>
public class SvgPathFitMathTests
{
    /// <summary>横長の外接矩形が上下へ均等に余白を残して枠いっぱいへ広がることを検証する。</summary>
    [Fact]
    internal void Resolve_横長の矩形は上下へ均等な余白を残す()
    {
        var fit = SvgPathFitMath.Resolve(new EsRect(0, 0, 20, 10), 40);

        Assert.NotNull(fit);
        Assert.Equal(2.0, fit.Value.Scale);
        Assert.Equal(0.0, fit.Value.OffsetX);
        Assert.Equal(10.0, fit.Value.OffsetY);
    }

    /// <summary>原点から離れた矩形でも中央へ寄せることを検証する。</summary>
    [Fact]
    internal void Resolve_原点から離れた矩形も中央へ寄せる()
    {
        var fit = SvgPathFitMath.Resolve(new EsRect(4, 4, 16, 16), 32);

        Assert.NotNull(fit);
        Assert.Equal(2.0, fit.Value.Scale);
        Assert.Equal(-8.0, fit.Value.OffsetX);
        Assert.Equal(-8.0, fit.Value.OffsetY);
    }

    /// <summary>退化した矩形では null を返すことを検証する。</summary>
    [Theory]
    [InlineData(0, 10)]
    [InlineData(10, 0)]
    [InlineData(-1, 10)]
    internal void Resolve_退化した矩形はnullを返す(double width, double height)
        => Assert.Null(SvgPathFitMath.Resolve(new EsRect(0, 0, width, height), 32));

    /// <summary>枠の一辺が 0 以下の場合は null を返すことを検証する。</summary>
    [Fact]
    internal void Resolve_枠が空の場合はnullを返す()
        => Assert.Null(SvgPathFitMath.Resolve(new EsRect(0, 0, 10, 10), 0));
}
