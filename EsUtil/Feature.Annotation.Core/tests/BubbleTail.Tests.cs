using EsUtil.Platform.Core.Geometry;
using Xunit;
using EsUtil.Feature.Annotation.Core.Defaults;

namespace EsUtil.Feature.Annotation.Core.Tests;

/// <summary><see cref="BubbleTail"/> の仕様テスト（付け根の位置と辺の自動選択）。</summary>
public class BubbleTailTests
{
    /// <summary>付け根の線分を渡された矩形の内側へ収めることを検証する。</summary>
    /// <param name="offset">辺上の位置（0〜1）。</param>
    /// <param name="edge">付け根を置く辺。</param>
    [Theory]
    [InlineData(0.0, BubbleEdge.Top)]
    [InlineData(1.0, BubbleEdge.Bottom)]
    [InlineData(0.0, BubbleEdge.Left)]
    [InlineData(1.0, BubbleEdge.Right)]
    internal void 付け根_線分を矩形の内側へ収める(double offset, BubbleEdge edge)
    {
        var body = new EsRect(10, 20, 200, 100);
        var tail = new BubbleTail(new EsPoint(0, 0), edge, offset, 28);

        var (from, to) = tail.ResolveBase(body);

        Assert.InRange(from.X, body.X, body.Right);
        Assert.InRange(to.X, body.X, body.Right);
        Assert.InRange(from.Y, body.Y, body.Bottom);
        Assert.InRange(to.Y, body.Y, body.Bottom);
    }

    /// <summary>付け根の幅が辺より広いときも、線分を矩形の内側へ収めることを検証する。</summary>
    [Fact]
    internal void 付け根_辺より広い幅でも矩形の内側へ収める()
    {
        var body = new EsRect(10, 20, 20, 100);
        var tail = new BubbleTail(new EsPoint(0, 0), BubbleEdge.Top, 0.5, 100);

        var (from, to) = tail.ResolveBase(body);

        Assert.Equal(body.X, from.X);
        Assert.Equal(body.Right, to.X);
    }

    /// <summary>しっぽの辺の既定が自動であることを検証する。</summary>
    [Fact]
    internal void 辺_既定は自動()
    {
        Assert.Equal(BubbleEdge.Auto, AnnotationDefaults.TailEdgeDefault);
        Assert.Equal(BubbleEdge.Auto, BubbleTail.Default.BaseEdge);
        Assert.Equal(BubbleEdge.Auto, AnnotationDraftDefaults.Default.TailEdge);
    }

    /// <summary>自動は先端のある方向の辺を選ぶことを検証する。</summary>
    /// <param name="x">先端の X 座標。</param>
    /// <param name="y">先端の Y 座標。</param>
    /// <param name="expected">選ばれる辺。</param>
    [Theory]
    [InlineData(110, -50, BubbleEdge.Top)]
    [InlineData(110, 200, BubbleEdge.Bottom)]
    [InlineData(-50, 70, BubbleEdge.Left)]
    [InlineData(300, 70, BubbleEdge.Right)]
    [InlineData(110, 70, BubbleEdge.Bottom)]
    internal void 自動_先端のある方向の辺を選ぶ(double x, double y, BubbleEdge expected)
    {
        var body = new EsRect(10, 20, 200, 100);
        var tail = new BubbleTail(new EsPoint(x, y));

        Assert.Equal(expected, tail.ResolveEdge(body));
    }

    /// <summary>固定した辺は先端の位置に依らず変わらないことを検証する。</summary>
    [Fact]
    internal void 辺_固定した辺は先端に依らず変わらない()
    {
        var body = new EsRect(10, 20, 200, 100);
        var tail = new BubbleTail(new EsPoint(0, 0), BubbleEdge.Right, 0.5, 20);

        Assert.Equal(BubbleEdge.Right, tail.ResolveEdge(body));
    }

    /// <summary>自動のときの付け根は先端を辺へ射影した位置になることを検証する。</summary>
    [Fact]
    internal void 自動_付け根は先端の射影へ置く()
    {
        var body = new EsRect(0, 0, 200, 100);
        var tail = new BubbleTail(new EsPoint(160, 300), BubbleEdge.Auto, 0.5, 20);

        var (from, to) = tail.ResolveBase(body);

        // 先端は下辺の下。 付け根は下辺の X = 160 を中心に幅 20 で並ぶ
        Assert.Equal(body.Bottom, from.Y);
        Assert.Equal(body.Bottom, to.Y);
        Assert.Equal(160, (from.X + to.X) / 2, 3);
        Assert.Equal(20, to.X - from.X, 3);
    }

    /// <summary>自動のときの付け根は辺の端で内側へ寄せることを検証する。</summary>
    [Fact]
    internal void 自動_辺の端では付け根を内側へ寄せる()
    {
        var body = new EsRect(0, 0, 200, 100);
        var tail = new BubbleTail(new EsPoint(500, 300), BubbleEdge.Auto, 0.5, 20);

        var (from, to) = tail.ResolveBase(body);

        Assert.Equal(body.Right, to.X);
        Assert.Equal(body.Right - 20, from.X);
    }

    /// <summary>固定した辺では比率（BaseOffset）を使うことを検証する。</summary>
    [Fact]
    internal void 辺_固定した辺では比率を使う()
    {
        var body = new EsRect(0, 0, 200, 100);
        var tail = new BubbleTail(new EsPoint(500, 300), BubbleEdge.Bottom, 0.25, 20);

        var (from, to) = tail.ResolveBase(body);

        Assert.Equal(50, (from.X + to.X) / 2, 3);
    }
}

