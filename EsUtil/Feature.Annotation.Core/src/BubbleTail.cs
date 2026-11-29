using EsUtil.Platform.Core.Geometry;
using EsUtil.Feature.Annotation.Core.Defaults;

namespace EsUtil.Feature.Annotation;

/// <summary>吹き出しのしっぽ（吹き出し口）。</summary>
/// <remarks>
/// <b>先端は本体と独立して動かせる</b>（<see cref="Tip"/> は絶対座標）。 本体を移動しても先端は動かない。<br/>
/// <b>付け根は本体に追従する</b>（<see cref="BaseEdge"/> と <see cref="BaseOffset"/> は本体の辺に対する相対指定）。
/// 本体の大きさを変えても、しっぽは同じ辺の同じ割合の位置から出る。<br/>
/// <b>付け根は枠の内側へ置く</b>（<see cref="ResolveBase"/> は渡された矩形の内側へ線分を収める）。<br/>
/// <b>辺の既定は <see cref="BubbleEdge.Auto"/></b> である（先端のある方向の辺とその射影の位置を選ぶ）。
/// </remarks>
/// <param name="Tip">先端（指す位置。 元画像ピクセル）。</param>
/// <param name="BaseEdge">本体から出る辺（<see cref="BubbleEdge.Auto"/> は先端から決める）。</param>
/// <param name="BaseOffset">辺上の位置（0 = 辺の始点側、1 = 終点側）。 <see cref="BubbleEdge.Auto"/> のときは使わない。</param>
/// <param name="Width">付け根の幅（元画像ピクセル）。</param>
public sealed record BubbleTail(
    EsPoint Tip,
    BubbleEdge BaseEdge = AnnotationDefaults.TailEdgeDefault,
    double BaseOffset = AnnotationDefaults.TailBaseOffsetDefault,
    double Width = AnnotationDefaults.TailWidthDefault)
{
    /// <summary>既定のしっぽ（先端は原点、辺は自動、既定の幅）を取得する。</summary>
    /// <remarks>本体の位置は本体の矩形が決めるため、作成時は先端だけを決めればよい。</remarks>
    public static BubbleTail Default { get; } = new(new EsPoint(0, 0));

    /// <summary>安全域へ補正したしっぽを取得する。</summary>
    /// <returns>幅と付け根の位置を安全域へ補正したしっぽ。</returns>
    public BubbleTail Normalize() => this with
    {
        BaseOffset = AnnotationLimits.CoerceTailBaseOffset(BaseOffset),
        Width = AnnotationLimits.CoerceTailWidth(Width),
    };

    /// <summary>しっぽが出る辺を解決する。</summary>
    /// <param name="body">本体の矩形（元画像ピクセル）。</param>
    /// <returns>しっぽが出る辺（<see cref="BubbleEdge.Auto"/> の場合は先端のある方向の辺）。</returns>
    /// <remarks>
    /// <b>自動は先端がある方向の辺を選ぶ</b>: 本体の中心から見た先端の向きを、本体の幅と高さで割って比べる
    /// （横に長い本体でも、先端が右にあるなら右辺を使う）。 辺を先端と反対側に固定すると、しっぽが本体を
    /// 横切って描かれるため、既定は自動にする。<br/>
    /// 先端が本体の中心にある場合は下辺（固定した場合の既定と同じ）にする。
    /// </remarks>
    public BubbleEdge ResolveEdge(EsRect body)
    {
        if (BaseEdge != BubbleEdge.Auto)
        {
            return BaseEdge;
        }

        var horizontal = body.Width > 0 ? (Tip.X - body.Center.X) / (body.Width / 2) : 0;
        var vertical = body.Height > 0 ? (Tip.Y - body.Center.Y) / (body.Height / 2) : 0;

        if (horizontal == 0 && vertical == 0)
        {
            return BubbleEdge.Bottom;
        }

        if (Math.Abs(horizontal) >= Math.Abs(vertical))
        {
            return horizontal >= 0 ? BubbleEdge.Right : BubbleEdge.Left;
        }

        return vertical >= 0 ? BubbleEdge.Bottom : BubbleEdge.Top;
    }

    /// <summary>付け根を置く矩形から、しっぽの付け根（矩形の内側の 2 点）を求める。</summary>
    /// <param name="body">付け根を置く矩形（枠の内側。 元画像ピクセル）。</param>
    /// <returns>付け根の 2 点（始点・終点）。</returns>
    /// <remarks>
    /// <b>付け根の線分は渡された矩形の内側へ収める</b>: 辺の上や外へ置くと、先端が別の辺にあるときにもとの辺へ
    /// 付け根の線が見える（本体の塗りに隠れず、枠線が途中だけ太く見える）。<br/>
    /// 付け根の線分は矩形の辺に沿う（先端と結んで三角形にする）。 幅は保ち、辺の端では位置を内側へ寄せる。
    /// </remarks>
    public (EsPoint From, EsPoint To) ResolveBase(EsRect body)
    {
        var width = AnnotationLimits.CoerceTailWidth(Width);
        var edge = ResolveEdge(body);
        var offset = edge == BaseEdge
            ? AnnotationLimits.CoerceTailBaseOffset(BaseOffset)
            : ResolveAutoOffset(body, edge);

        return edge switch
        {
            BubbleEdge.Top => ResolveHorizontalBase(body, offset, width, body.Y),
            BubbleEdge.Bottom => ResolveHorizontalBase(body, offset, width, body.Bottom),
            BubbleEdge.Left => ResolveVerticalBase(body, offset, width, body.X),
            _ => ResolveVerticalBase(body, offset, width, body.Right),
        };
    }

    /// <summary>自動のときの付け根の位置（先端を辺へ射影した比率）を求める。</summary>
    /// <param name="body">本体の矩形。</param>
    /// <param name="edge">解決した辺。</param>
    /// <returns>辺上の比率（0〜1）。 辺の長さが 0 のときは中央。</returns>
    private double ResolveAutoOffset(EsRect body, BubbleEdge edge)
    {
        var (start, length, value) = edge switch
        {
            BubbleEdge.Top or BubbleEdge.Bottom => (body.X, body.Width, Tip.X),
            _ => (body.Y, body.Height, Tip.Y),
        };

        return length > 0 ? Math.Clamp((value - start) / length, 0, 1) : AnnotationDefaults.TailBaseOffsetDefault;
    }

    /// <summary>上下の辺に沿う付け根を求める。</summary>
    /// <param name="body">付け根を置く矩形。</param>
    /// <param name="offset">辺上の位置（0〜1）。</param>
    /// <param name="width">付け根の幅。</param>
    /// <param name="y">付け根を置く辺の Y 座標。</param>
    /// <returns>付け根の 2 点。</returns>
    private static (EsPoint From, EsPoint To) ResolveHorizontalBase(EsRect body, double offset, double width, double y)
    {
        var (from, to) = ResolveSpan(body.X, Math.Max(0, body.Width), offset, width);
        return (new EsPoint(from, y), new EsPoint(to, y));
    }

    /// <summary>左右の辺に沿う付け根を求める。</summary>
    /// <param name="body">付け根を置く矩形。</param>
    /// <param name="offset">辺上の位置（0〜1）。</param>
    /// <param name="width">付け根の幅。</param>
    /// <param name="x">付け根を置く辺の X 座標。</param>
    /// <returns>付け根の 2 点。</returns>
    private static (EsPoint From, EsPoint To) ResolveVerticalBase(EsRect body, double offset, double width, double x)
    {
        var (from, to) = ResolveSpan(body.Y, Math.Max(0, body.Height), offset, width);
        return (new EsPoint(x, from), new EsPoint(x, to));
    }

    /// <summary>辺に沿う付け根の始点・終点を求める（幅を保ったまま辺の内側へ寄せる）。</summary>
    /// <param name="start">辺の始点の座標。</param>
    /// <param name="length">辺の長さ。</param>
    /// <param name="offset">辺上の位置（0〜1）。</param>
    /// <param name="width">付け根の幅。</param>
    /// <returns>始点・終点の座標（辺に沿う軸）。</returns>
    private static (double From, double To) ResolveSpan(double start, double length, double offset, double width)
    {
        var half = Math.Min(width / 2, length / 2);
        var center = length <= width
            ? start + (length / 2)
            : Math.Clamp(start + (length * offset), start + half, start + length - half);
        return (center - half, center + half);
    }
}
