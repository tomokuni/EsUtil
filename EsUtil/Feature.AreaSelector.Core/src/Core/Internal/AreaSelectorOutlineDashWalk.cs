using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.AreaSelector.Core.Internal;

/// <summary>矩形の 1 辺を破線の区間（画像ピクセル座標）へ分割する。</summary>
/// <remarks>
/// <b>本機能だけが使う破線の歩進（意図的な複製）</b>: 破線の刻み・端のクランプ・画素座標の丸めを本クラスが単一所有する。<br/>
/// 選択矩形の破線オーバーレイの幾何（<see cref="AreaSelectorOutlineRasterizer"/>）が本クラスを使う。<br/>
/// 画素座標の丸めは Platform.Core の <see cref="EsPointInt.FromEsPoint"/> が単一所有する（0.5 は切り上げ）。<br/>
/// 呼び出しは 1 矩形あたり 4 辺であり毎フレームではないため、区間の通知にコールバックを使う。
/// </remarks>
internal static class AreaSelectorOutlineDashWalk
{
    /// <summary>1 ダッシュ分の区間（画像ピクセル座標）。</summary>
    /// <param name="Horizontal">水平辺の場合は true（垂直辺は false）。</param>
    /// <param name="From">区間の先頭（水平辺は X、垂直辺は Y。 終点を含む）。</param>
    /// <param name="To">区間の末尾（水平辺は X、垂直辺は Y。 終点を含む）。</param>
    /// <param name="FixedCoord">固定座標（水平辺は Y、垂直辺は X。 小数を保持する）。</param>
    /// <param name="Index">ダッシュの通し番号（辺ごとに 0 から。 色の交互切替に使う）。</param>
    internal readonly record struct Span(bool Horizontal, int From, int To, double FixedCoord, int Index);

    /// <summary>座標を四捨五入して整数へ直す。</summary>
    /// <param name="value">対象の座標。</param>
    /// <returns>四捨五入した値（0.5 は切り上げ）。</returns>
    internal static int RoundToPixel(double value)
        => EsPointInt.FromEsPoint(new EsPoint(value, 0)).X;

    /// <summary>1 辺を破線の区間へ分割して通知する。</summary>
    /// <param name="from">始点（画像ピクセル座標）。</param>
    /// <param name="to">終点（画像ピクセル座標）。</param>
    /// <param name="dashed">破線の場合は true。 実線（1 画素刻み）の場合は false。</param>
    /// <param name="dashLength">ダッシュの長さ（画素。 実線では参照しない）。</param>
    /// <param name="gapLength">隙間の長さ（画素。 実線では参照しない）。</param>
    /// <param name="sink">区間を受け取るコールバック。 描画するダッシュだけが通知される。</param>
    /// <remarks>
    /// 負の方向へ向かう辺（終点が始点より小さい）は区間を通知しない<br/>
    /// （矩形の幅・高さは常に 0 以上のため通常は発生しない）。<br/>
    /// 実線は 1 画素刻みで、区間の端を距離でクランプしない。
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="sink"/> が null の場合。</exception>
    internal static void ForEach(
        EsPoint from, EsPoint to, bool dashed, int dashLength, int gapLength, Action<Span> sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        EsPixelDashWalk.ForEach(from, to, dashed, dashLength, gapLength, span =>
            sink(new Span(span.Horizontal, span.From, span.To, span.FixedCoord, span.Index)));
    }
}
