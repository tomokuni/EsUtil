namespace EsUtil.Platform.Core.Geometry;

/// <summary>矩形の 1 辺を破線の区間へ分割する画素幾何。</summary>
/// <remarks>
/// 色の交互切替・ダッシュの刻み・端の丸めをコアの 1 箇所へ集約する。<br/>
/// 負の方向へ向かう辺や退化した辺は通知しない。
/// </remarks>
public static class EsPixelDashWalk
{
    /// <summary>矩形の 1 辺を破線の区間へ分割して通知する。</summary>
    /// <param name="from">始点（画素座標）。</param>
    /// <param name="to">終点（画素座標）。</param>
    /// <param name="dashed">破線の場合は true。 実線の場合は false。</param>
    /// <param name="dashLength">ダッシュの長さ（画素。 実線では参照しない）。</param>
    /// <param name="gapLength">隙間の長さ（画素。 実線では参照しない）。</param>
    /// <param name="sink">区間を受け取る処理。</param>
    /// <exception cref="ArgumentNullException"><paramref name="sink"/> が null の場合。</exception>
    public static void ForEach(
        EsPoint from,
        EsPoint to,
        bool dashed,
        int dashLength,
        int gapLength,
        Action<EsPixelDashSpan> sink)
    {
        ArgumentNullException.ThrowIfNull(sink);

        var horizontal = Math.Abs(to.Y - from.Y) < Math.Abs(to.X - from.X);
        var length = horizontal ? to.X - from.X : to.Y - from.Y;
        var start = horizontal ? from.X : from.Y;
        var fixedCoord = horizontal ? from.Y : from.X;
        var sign = length >= 0 ? 1 : -1;
        var distance = Math.Abs(length);
        var step = dashed ? dashLength + gapLength : 1;

        var index = 0;
        for (var pos = 0.0; pos < distance; pos += step)
        {
            var segmentStart = start + (sign * pos);
            var segmentEnd = start + (sign * (dashed ? Math.Min(pos + dashLength, distance) : pos + 1));
            var first = EsPointInt.FromEsPoint(new EsPoint(segmentStart, 0)).X;
            var last = EsPointInt.FromEsPoint(new EsPoint(segmentEnd, 0)).X;

            if (last < first)
            {
                continue;
            }

            sink(new EsPixelDashSpan(horizontal, first, last, fixedCoord, index));
            index++;
        }
    }
}
