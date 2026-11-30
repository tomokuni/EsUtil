using System.Collections.Immutable;
using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.TextRecognition.Core.Geometry;

/// <summary>文字の位置を除いたマスク（半透明で覆う領域）を矩形の集まりへ分解する（純粋関数）。</summary>
/// <remarks>
/// <b>穴あきの矩形を 1 つの図形で表さない</b>: 偶数・奇数規則の塗りやクリッピングは UI ごとに API が異なる。
/// 「覆う矩形の一覧」へ分解すれば、4 つの UI は矩形を塗るだけで同じ見た目になる。<br/>
/// <b>縦の帯へ分ける</b>: 穴の左右の端を境界にして縦の帯を作り、帯ごとに穴の間を覆う矩形を出す
/// （重なりは縦方向の区間を併合して 1 つにする）。
/// </remarks>
internal static class TextRecognitionMaskGeometry
{
    /// <summary>境界の同一視に使う許容差（DIP）。 これ未満の幅の矩形は作らない。</summary>
    private const double Epsilon = 0.01;

    /// <summary>領域から穴を除いた矩形の一覧を求める。</summary>
    /// <param name="area">覆う領域（表示座標）。 幅と高さは正であること。</param>
    /// <param name="holes">除く領域（表示座標）。 領域の外へはみ出した部分は無視する。</param>
    /// <returns>覆う矩形の一覧。 穴が無い場合は空（全面を覆わない）。</returns>
    internal static ImmutableArray<EsRect> Resolve(EsRect area, IReadOnlyList<EsRect> holes)
    {
        if (holes.Count == 0)
        {
            return [];
        }

        var left = area.X;
        var top = area.Y;
        var right = area.Right;
        var bottom = area.Bottom;
        if (right - left <= Epsilon || bottom - top <= Epsilon)
        {
            return [];
        }

        var edges = CreateEdges(left, right, holes);
        var result = ImmutableArray.CreateBuilder<EsRect>();
        for (var i = 0; i < edges.Count - 1; i++)
        {
            var x0 = edges[i];
            var x1 = edges[i + 1];
            if (x1 - x0 <= Epsilon)
            {
                continue;
            }

            AppendBand(result, x0, x1, left, top, right, bottom, holes);
        }

        return result.ToImmutable();
    }

    /// <summary>縦の帯の境界（領域の端と穴の左右の端）を昇順で作る。</summary>
    /// <param name="left">領域の左端。</param>
    /// <param name="right">領域の右端。</param>
    /// <param name="holes">穴の一覧。</param>
    /// <returns>重複を除いた境界。</returns>
    private static List<double> CreateEdges(double left, double right, IReadOnlyList<EsRect> holes)
    {
        var edges = new List<double>(holes.Count * 2 + 2) { left, right };
        foreach (var hole in holes)
        {
            if (hole.Width <= 0 || hole.Height <= 0)
            {
                continue;
            }

            AddEdge(edges, Math.Clamp(hole.X, left, right));
            AddEdge(edges, Math.Clamp(hole.Right, left, right));
        }

        edges.Sort();
        return edges;
    }

    /// <summary>境界を追加する（ほぼ同じ値は追加しない）。</summary>
    /// <param name="edges">追加先。</param>
    /// <param name="value">追加する値。</param>
    private static void AddEdge(List<double> edges, double value)
    {
        foreach (var edge in edges)
        {
            if (Math.Abs(edge - value) <= Epsilon)
            {
                return;
            }
        }

        edges.Add(value);
    }

    /// <summary>1 つの帯について、穴の間を覆う矩形を追加する。</summary>
    /// <param name="result">追加先。</param>
    /// <param name="x0">帯の左端。</param>
    /// <param name="x1">帯の右端。</param>
    /// <param name="left">領域の左端。</param>
    /// <param name="top">領域の上端。</param>
    /// <param name="right">領域の右端。</param>
    /// <param name="bottom">領域の下端。</param>
    /// <param name="holes">穴の一覧。</param>
    private static void AppendBand(
        ImmutableArray<EsRect>.Builder result,
        double x0,
        double x1,
        double left,
        double top,
        double right,
        double bottom,
        IReadOnlyList<EsRect> holes)
    {
        var intervals = new List<(double Top, double Bottom)>();
        foreach (var hole in holes)
        {
            if (hole.Width <= 0 || hole.Height <= 0)
            {
                continue;
            }

            var holeLeft = Math.Clamp(hole.X, left, right);
            var holeRight = Math.Clamp(hole.Right, left, right);
            if (holeRight <= x0 + Epsilon || holeLeft >= x1 - Epsilon)
            {
                continue;
            }

            var holeTop = Math.Clamp(hole.Y, top, bottom);
            var holeBottom = Math.Clamp(hole.Bottom, top, bottom);
            if (holeBottom > holeTop)
            {
                intervals.Add((holeTop, holeBottom));
            }
        }

        if (intervals.Count == 0)
        {
            result.Add(EsRect.FromLTRB(x0, top, x1, bottom));
            return;
        }

        intervals.Sort((a, b) => a.Top.CompareTo(b.Top));
        var cursor = top;
        foreach (var (intervalTop, intervalBottom) in intervals)
        {
            if (intervalTop > cursor + Epsilon)
            {
                result.Add(EsRect.FromLTRB(x0, cursor, x1, intervalTop));
            }

            if (intervalBottom > cursor)
            {
                cursor = intervalBottom;
            }
        }

        if (cursor < bottom - Epsilon)
        {
            result.Add(EsRect.FromLTRB(x0, cursor, x1, bottom));
        }
    }
}
