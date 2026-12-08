using System.Drawing.Drawing2D;
using EsUtil.Platform.Core.Svg;

namespace EsUtil.Ui.WinForms.Interop;

/// <summary>SVG の図形（コアの解析結果）を GDI+ のパスへ変換する。</summary>
/// <remarks>
/// <b>解析はコアが単一所有する</b>: パス データ（<c>d</c> 属性）の解釈は <see cref="SvgPathParser"/> が担い、<br/>
/// 本クラスは解析済みの図形を GDI+ の API へ写すだけである（UI 版ごとに解析を複製しない）。<br/>
/// <b>塗りの規則は nonzero</b>: SVG の既定は交差の向きで穴を表すため、<see cref="FillMode.Winding"/> で返す<br/>
/// （<see cref="FillMode.Alternate"/> で塗ると穴が埋まる）。<br/>
/// <b>解析できないデータで例外を投げない</b>: アイコンの欠落・非対応の書式で UI を壊さないよう、空のパスを返す。
/// </remarks>
public static class SvgPathInterop
{
    /// <summary>SVG アイコンのすべてのパス データを 1 つの GDI+ のパスへ変換する。</summary>
    /// <param name="icon">変換するアイコン。</param>
    /// <returns>変換したパス（図形の描画順は <see cref="SvgIcon.PathData"/> の順）。 破棄は呼び出し側が行う。</returns>
    /// <remarks>
    /// <b>複数のパス データは 1 つへまとめる</b>: SVG はアイコンを複数の <c>path</c> 要素で表すことがあり、<br/>
    /// 呼び出し側が結合の仕方（<c>AddPath</c> の接続可否）を選ばなくて済むようにする。
    /// </remarks>
    public static GraphicsPath ToGraphicsPath(SvgIcon icon)
    {
        var path = new GraphicsPath(FillMode.Winding);
        if (icon.PathData is not { Count: > 0 } data)
        {
            return path;
        }

        for (var i = 0; i < data.Count; i++)
        {
            using var part = ToGraphicsPath(data[i]);
            if (part.PointCount > 0)
            {
                // 図形として独立させる（前の図形の終点へ線でつながない）
                path.AddPath(part, connect: false);
            }
        }

        return path;
    }

    /// <summary>SVG のパス データ（<c>d</c> 属性）を GDI+ のパスへ変換する。</summary>
    /// <param name="pathData">パス データ。 null または空白の場合は空のパス。</param>
    /// <returns>変換したパス。 解析できない場合も空のパス（図形を含まない）。 破棄は呼び出し側が行う。</returns>
    public static GraphicsPath ToGraphicsPath(string? pathData)
        => ToGraphicsPath(SvgPathParser.Parse(pathData));

    /// <summary>コアが解析した図形の列を GDI+ のパスへ変換する。</summary>
    /// <param name="figures">変換する図形の列。 null の場合は空のパス。</param>
    /// <returns>変換したパス。 破棄は呼び出し側が行う。</returns>
    public static GraphicsPath ToGraphicsPath(IReadOnlyList<SvgPathFigure>? figures)
    {
        var path = new GraphicsPath(FillMode.Winding);
        if (figures is not { Count: > 0 })
        {
            return path;
        }

        for (var i = 0; i < figures.Count; i++)
        {
            AddFigure(path, figures[i]);
        }

        return path;
    }

    /// <summary>1 つの図形をパスへ追加する。</summary>
    /// <param name="path">追加先のパス。</param>
    /// <param name="figure">追加する図形。</param>
    /// <remarks>現在点は図形の開始点から始め、セグメントの終点へ進める（セグメントは終点だけを持つため）。</remarks>
    private static void AddFigure(GraphicsPath path, SvgPathFigure figure)
    {
        var x = figure.StartX;
        var y = figure.StartY;

        path.StartFigure();
        foreach (var segment in figure.Segments)
        {
            if (segment.IsCubic)
            {
                path.AddBezier(
                    (float)x, (float)y,
                    (float)segment.C1X, (float)segment.C1Y,
                    (float)segment.C2X, (float)segment.C2Y,
                    (float)segment.X, (float)segment.Y);
            }
            else
            {
                path.AddLine((float)x, (float)y, (float)segment.X, (float)segment.Y);
            }

            x = segment.X;
            y = segment.Y;
        }

        if (figure.IsClosed)
        {
            path.CloseFigure();
        }
    }
}
