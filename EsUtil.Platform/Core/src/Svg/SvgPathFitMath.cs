using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Platform.Core.Svg;

/// <summary>SVG の図形の外接矩形を正方形の枠いっぱいへ内接させる変換を求める（純粋計算）。</summary>
/// <remarks>
/// <b>規則</b>: 外接矩形の縦横比を保って枠へ内接させ（拡大率は縦横の小さい方）、余白を均等に割り付ける。<br/>
/// <b>なぜ公開するか</b>: <see cref="SvgPathRasterizer"/> が画素へ展開するときの規則と同じ変換を、
/// 各 UI が自前の描画 API（ジオメトリの変形・GDI+ の変換など）で描くときにも使うため
/// （UI ごとに式を書くとアイコンの大きさが見た目で食い違う）。<br/>
/// <b>viewBox 基準にしない理由</b>: SVG の図形は viewBox の中に余白を持つため、viewBox 基準で描くと
/// アイコンだけが小さく見える。 外接矩形を枠いっぱいへ広げる。
/// </remarks>
public static class SvgPathFitMath
{
    /// <summary>外接矩形を一辺 <paramref name="size"/> の枠いっぱいへ内接させる変換を求める。</summary>
    /// <param name="bounds">図形の外接矩形（SVG の座標系）。</param>
    /// <param name="size">枠の一辺（ピクセル）。 1 以上。</param>
    /// <returns>拡大率と平行移動。 退化した矩形（幅または高さが 0 以下）または <paramref name="size"/> が 0 以下の場合は null。</returns>
    /// <remarks>
    /// 変換の適用順は「拡大してから平行移動」である（<c>x' = x * Scale + OffsetX</c>）。<br/>
    /// 退化した矩形で null を返すのは、0 除算で無限大の拡大率を作らないためである
    /// （呼び出し側は空の画像で代替する）。
    /// </remarks>
    public static SvgPathFit? Resolve(EsRect bounds, int size)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0 || size <= 0)
        {
            return null;
        }

        var scale = Math.Min(size / bounds.Width, size / bounds.Height);
        var offsetX = ((size - (bounds.Width * scale)) / 2) - (bounds.X * scale);
        var offsetY = ((size - (bounds.Height * scale)) / 2) - (bounds.Y * scale);
        return new SvgPathFit(scale, offsetX, offsetY);
    }
}
