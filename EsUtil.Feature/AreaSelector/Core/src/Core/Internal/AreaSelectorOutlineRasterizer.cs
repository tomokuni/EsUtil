using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.AreaSelector.Core.Internal;

/// <summary>選択矩形の破線オーバーレイの幾何（位置・長さ・色の種別）を提供する静的クラス。</summary>
/// <remarks>
/// 選択矩形（対象座標）をルーペ画像ピクセル座標へ変換し、4 辺を 2 色の破線として<b>列挙</b>する。<br/>
/// 描画そのものは UI 層が行う（列挙された 1 ピクセル厚の矩形を、自 UI の描画 API で塗る）。<br/>
/// 幾何がコアの単一所有であるため、UI が違っても同じ破線になる。<br/>
/// ウィンドウを必要としない純粋計算のため、UI 初期化なしの <c>[Fact]</c> で並列検証できる。
/// </remarks>
internal static class AreaSelectorOutlineRasterizer
{
    /// <summary>破線の描画長（ピクセル）。</summary>
    private const int DashLength = 1;

    /// <summary>破線の空白長（ピクセル）。</summary>
    private const int GapLength = 1;

    /// <summary>破線を描画する最小のズーム倍率（1 倍では破線が潰れるため描画しない）。</summary>
    private const double MinimumScale = 2.0;

    /// <summary>選択矩形の 4 辺の破線を 1 ピクセル厚の矩形として列挙する。</summary>
    /// <param name="selectionSourceRect">選択矩形（対象座標系。 区間の流儀（<see cref="EsRect.Interval"/>）で覆う画素数が決まる）。</param>
    /// <param name="captureTopLeft">ルーペの切り出し領域の左上（対象座標系）。</param>
    /// <param name="scale">対象座標 → ルーペ画像ピクセル座標の変換係数。</param>
    /// <param name="pixelSize">ルーペ画像の一辺のサイズ（ピクセル）。 切り出し領域との交差判定に使用する。 0 以下の場合は交差判定しない。</param>
    /// <returns>破線の一覧（上辺 → 下辺 → 左辺 → 右辺の順。 色は辺ごとに色 A から始まり交互に切り替わる）。</returns>
    /// <remarks>
    /// 1. 倍率が <see cref="MinimumScale"/> 未満の場合は空を返す（破線が潰れるため）。<br/>
    /// 2. 選択矩形（対象座標）をルーペ画像ピクセル座標へ変換する。 覆う画素数は区間の流儀が単一所有する<br/>
    /// （閉区間は終点を含むため 1 画素多い。 本メソッドは再判定しない）。<br/>
    /// 3. 切り出し領域と交差しない場合は空を返す。<br/>
    /// 4. <b>破線は選択が覆う画素の外側（+1 画素）へ引く</b>。<br/>
    /// ルーペの十字線はドラッグ中の点（＝選択の角）を指し、その画素から拡大率ぶんの幅を持つため、<br/>
    /// 破線を覆う画素の内側へ引くと十字線の帯に重なる（終点が左上のときに重なって見える）。<br/>
    /// 外側へ引けば<b>ドラッグの向きで見え方が変わらない</b>（常に十字線の帯の外側に接する）。<br/>
    /// 5. 各辺を 1 ピクセル描画 → 1 ピクセル空白の周期で列挙する（色は 1 ダッシュごとに交互に切り替える）。
    /// </remarks>
    public static IReadOnlyList<Dash> EnumerateDashes(
        EsRect selectionSourceRect, EsPoint captureTopLeft, double scale, int pixelSize)
    {
        if (scale < MinimumScale)
        {
            return [];
        }

        // 対象座標 → ルーペ画像ピクセル座標（覆う画素数に直す際の +1 は区間の流儀が単一所有する）
        double x = (selectionSourceRect.X - captureTopLeft.X) * scale;
        double y = (selectionSourceRect.Y - captureTopLeft.Y) * scale;
        double coveredWidth = PixelCount(selectionSourceRect.Width, selectionSourceRect.Interval) * scale;
        double coveredHeight = PixelCount(selectionSourceRect.Height, selectionSourceRect.Interval) * scale;

        // 選択が覆う画素の外側（左上は 1 画素外側、右下は覆う画素の終端 = どちらも 1 画素外側）
        double left = x - 1;
        double top = y - 1;
        double right = x + coveredWidth;
        double bottom = y + coveredHeight;

        // ルーペの切り出し領域（正方形）と交差しない場合は描画しない
        if (right < 0 || bottom < 0 || left > pixelSize || top > pixelSize)
        {
            return [];
        }

        var dashes = new List<Dash>(8);
        AppendEdge(dashes, new EsPoint(left, top), new EsPoint(right, top));
        AppendEdge(dashes, new EsPoint(left, bottom), new EsPoint(right, bottom));
        AppendEdge(dashes, new EsPoint(left, top), new EsPoint(left, bottom));
        AppendEdge(dashes, new EsPoint(right, top), new EsPoint(right, bottom));
        return dashes;
    }

    /// <summary>ルーペに写る範囲へ絞った破線を列挙する（どの UI でも同じ範囲・同じ破線になる）。</summary>
    /// <param name="selectionSourceRect">選択矩形（対象座標系）。</param>
    /// <param name="captureTopLeft">ルーペの切り出し領域の左上（対象座標系）。</param>
    /// <param name="scale">対象座標 → ルーペ画像ピクセル座標の変換係数。</param>
    /// <param name="pixelSize">ルーペ画像の一辺のサイズ（ピクセル）。</param>
    /// <returns>破線の一覧（面の外へ完全に出たものは含まない）。</returns>
    /// <remarks>
    /// <b>絞り込みをコアが単一所有する</b>: 破線は 1 ピクセル刻みで列挙されるため、選択矩形が大きいと<br/>
    /// 1 フレームで数千個になる。 ルーペの外は見えないため、可視域との交差と面の外の除外を行ってから返す<br/>
    /// （各 UI が同じ絞り込みを書き写すと、UI によって重さと破線の端が変わる）。<br/>
    /// 倍率が <see cref="MinimumScale"/> 未満の場合は空を返す（既定の破線列挙が単一所有する判断）。
    /// </remarks>
    public static IReadOnlyList<Dash> EnumerateVisibleDashes(
        EsRect selectionSourceRect, EsPoint captureTopLeft, double scale, int pixelSize)
    {
        if (scale <= 0 || pixelSize <= 0)
        {
            return [];
        }

        var visibleSource = new EsRect(captureTopLeft.X, captureTopLeft.Y, pixelSize / scale, pixelSize / scale);
        if (!selectionSourceRect.Intersects(visibleSource))
        {
            return [];
        }
        var visible = new List<Dash>(8);
        foreach (var dash in EnumerateDashes(selectionSourceRect.Intersect(visibleSource), captureTopLeft, scale, pixelSize))
        {
            // 交差判定の外側（面の外）に掛かる破線も落とす（描く要素を増やさない）
            if (dash.Bounds.X + dash.Bounds.Width <= 0 || dash.Bounds.Y + dash.Bounds.Height <= 0
                || dash.Bounds.X >= pixelSize || dash.Bounds.Y >= pixelSize)
            {
                continue;
            }

            visible.Add(dash);
        }

        return visible;
    }

    /// <summary>ルーペに写る破線を呼び出し側が保持する一覧へ再利用して列挙する。</summary>
    /// <param name="selectionSourceRect">選択矩形（対象座標系）。</param>
    /// <param name="captureTopLeft">ルーペの切り出し領域の左上（対象座標系）。</param>
    /// <param name="scale">対象座標 → ルーペ画像ピクセル座標の変換係数。</param>
    /// <param name="pixelSize">ルーペ画像の一辺のサイズ（ピクセル）。</param>
    /// <param name="destination">再利用する一覧。 メソッド実行前に内容をクリアする。</param>
    internal static void EnumerateVisibleDashes(
        EsRect selectionSourceRect,
        EsPoint captureTopLeft,
        double scale,
        int pixelSize,
        List<Dash> destination)
    {
        ArgumentNullException.ThrowIfNull(destination);
        destination.Clear();

        if (scale <= 0 || pixelSize <= 0)
        {
            return;
        }

        var visibleSource = new EsRect(captureTopLeft.X, captureTopLeft.Y, pixelSize / scale, pixelSize / scale);
        if (!selectionSourceRect.Intersects(visibleSource))
        {
            return;
        }

        var clipped = selectionSourceRect.Intersect(visibleSource);
        EnumerateDashes(clipped, captureTopLeft, scale, pixelSize, destination);

        for (var i = destination.Count - 1; i >= 0; i--)
        {
            var dash = destination[i];
            if (dash.Bounds.X + dash.Bounds.Width <= 0
                || dash.Bounds.Y + dash.Bounds.Height <= 0
                || dash.Bounds.X >= pixelSize
                || dash.Bounds.Y >= pixelSize)
            {
                destination.RemoveAt(i);
            }
        }
    }

    /// <summary>破線を呼び出し側が保持する一覧へ再利用して列挙する。</summary>
    private static void EnumerateDashes(
        EsRect selectionSourceRect,
        EsPoint captureTopLeft,
        double scale,
        int pixelSize,
        List<Dash> destination)
    {
        if (scale < MinimumScale)
        {
            return;
        }

        double x = (selectionSourceRect.X - captureTopLeft.X) * scale;
        double y = (selectionSourceRect.Y - captureTopLeft.Y) * scale;
        double coveredWidth = PixelCount(selectionSourceRect.Width, selectionSourceRect.Interval) * scale;
        double coveredHeight = PixelCount(selectionSourceRect.Height, selectionSourceRect.Interval) * scale;

        double left = x - 1;
        double top = y - 1;
        double right = x + coveredWidth;
        double bottom = y + coveredHeight;

        if (right < 0 || bottom < 0 || left > pixelSize || top > pixelSize)
        {
            return;
        }

        AppendEdge(destination, new EsPoint(left, top), new EsPoint(right, top));
        AppendEdge(destination, new EsPoint(left, bottom), new EsPoint(right, bottom));
        AppendEdge(destination, new EsPoint(left, top), new EsPoint(left, bottom));
        AppendEdge(destination, new EsPoint(right, top), new EsPoint(right, bottom));
    }

    /// <summary>矩形の幅が覆う画素数を取得する。</summary>
    /// <param name="width">矩形の幅（対象座標）。</param>
    /// <param name="interval">区間の流儀。</param>
    /// <returns>覆う画素数。</returns>
    /// <remarks>
    /// <c>+1</c> の判断は区間の流儀が単一所有する（<see cref="EsRectInterval.Closed"/> は終点を含むため 1 画素多い）。<br/>
    /// 下流の層が再判定しないよう、本メソッドが唯一の入口になる。
    /// </remarks>
    private static double PixelCount(double width, EsRectInterval interval)
        => interval == EsRectInterval.Closed ? width + 1 : width;

    /// <summary>1 辺分の破線を列挙して追加する。</summary>
    /// <param name="dashes">追加先の一覧。</param>
    /// <param name="from">始点（画像ピクセル座標）。</param>
    /// <param name="to">終点（画像ピクセル座標）。</param>
    /// <remarks>
    /// 辺の軸の判定・ダッシュの刻み・端のクランプ・丸めは <see cref="AreaSelectorOutlineDashWalk"/> が単一所有する。<br/>
    /// 色はダッシュごとに色 A → 色 B → 色 A … と交互に切り替える（辺ごとに色 A から始まる）。
    /// </remarks>
    private static void AppendEdge(List<Dash> dashes, EsPoint from, EsPoint to)
    {
        AreaSelectorOutlineDashWalk.ForEach(from, to, dashed: true, DashLength, GapLength, span =>
        {
            var thicknessStart = AreaSelectorOutlineDashWalk.RoundToPixel(span.FixedCoord);
            var isColorA = span.Index % 2 == 0;
            dashes.Add(span.Horizontal
                ? new Dash(span.From, thicknessStart, span.To - span.From + 1, 1, isColorA)
                : new Dash(thicknessStart, span.From, 1, span.To - span.From + 1, isColorA));
        });
    }

    /// <summary>破線の 1 ダッシュ（1 ピクセル厚の矩形と色の種別）。</summary>
    /// <param name="X">左上 X 座標（画像ピクセル）。</param>
    /// <param name="Y">左上 Y 座標（画像ピクセル）。</param>
    /// <param name="Width">幅（ピクセル。 最低 1）。</param>
    /// <param name="Height">高さ（ピクセル。 最低 1）。</param>
    /// <param name="IsColorA">true の場合は色 A、false の場合は色 B で描画する。</param>
    /// <remarks>水平な辺は高さ 1、垂直な辺は幅 1 になる。 画像の外側へはみ出す場合は描画側が無視する。</remarks>
    internal readonly record struct Dash(int X, int Y, int Width, int Height, bool IsColorA)
    {
        /// <summary>破線 1 個分の矩形（左上と寸法）を取得する。</summary>
        /// <value>破線の矩形（ピクセル座標）。</value>
        /// <remarks>描画層が Skia / Avalonia の矩形へ写すための入口（座標を 1 つずつ取り出さない）。</remarks>
        internal EsRect Bounds => new(X, Y, Width, Height);
    }
}
