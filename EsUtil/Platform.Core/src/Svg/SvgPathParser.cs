using System.Globalization;

namespace EsUtil.Platform.Core.Svg;

/// <summary>SVG のパス データ（<c>d</c> 属性）を UI に依存しない図形の列へ変換する。</summary>
/// <remarks>
/// <b>なぜ自前で解析するか</b>: Fluent System Icons の SVG は 4 つの UI 版が共有するが、WinUI 3 には<br/>
/// SVG を読む API が無く、XAML の型変換（文字列 → <c>Geometry</c>）はリフレクション経路のため AOT で使えない。<br/>
/// 本クラスは<b>共有する SVG ファイルを唯一の出所にする</b>ために最小限の部分集合だけを解析する<br/>
/// （直線 <c>M</c> / <c>L</c> / <c>H</c> / <c>V</c>、曲線 <c>C</c> / <c>S</c> / <c>Q</c> / <c>T</c>、閉じる <c>Z</c>）。<br/>
/// <br/>
/// <b>2 次ベジェは 3 次へ変換する</b>: 図形は線分と 3 次ベジェだけで表すため、<c>Q</c> / <c>T</c> は<br/>
/// 等価な 3 次ベジェ（制御点を 2/3 の位置へ置く）へ直してから返す。<br/>
/// <br/>
/// <b>UI に依存しない形で返す理由</b>: 画素への展開（<see cref="SvgPathRasterizer"/>）と WinUI 3 の<br/>
/// 形状への変換（<see cref="SvgIconSource"/> と各 UI の <c>IconLoader</c>）が同じ解析結果を使う。 WinUI 3 の <c>PathGeometry</c> の<br/>
/// コレクションは<b>列挙できない</b>（<c>IList</c> の列挙子の取得が実行時に失敗する）ため、<br/>
/// 図形は<b>追加するだけ</b>にする。<br/>
/// <br/>
/// <b>未対応のコマンド</b>（円弧 <c>A</c> 等）が現れた場合は解析を失敗させ、呼び出し側は空の形状で代替する<br/>
/// （誤った形を描くより、描かない方が安全である）。
/// </remarks>
public static class SvgPathParser
{
    /// <summary>SVG のパス データを図形の列へ変換する。</summary>
    /// <param name="data">パス データ（<c>d</c> 属性の値）。</param>
    /// <returns>図形の列。 解析できない場合は空。</returns>
    /// <remarks>例外は投げない（アイコンの欠落・書式の相違で UI を壊さないため）。</remarks>
    public static IReadOnlyList<SvgPathFigure> Parse(string? data)
    {
        if (string.IsNullOrWhiteSpace(data))
        {
            return [];
        }

        try
        {
            return Build(data);
        }
        catch (FormatException)
        {
            // 未対応・壊れたパス データは空で代替する（描画は何も現れない）
            return [];
        }
    }

    /// <summary>パス データを読み、図形を組み立てる。</summary>
    /// <param name="data">パス データ。</param>
    /// <returns>図形の列。</returns>
    /// <exception cref="FormatException">未対応のコマンドが現れた場合、または数値を読み取れない場合。</exception>
    private static List<SvgPathFigure> Build(string data)
    {
        var figures = new List<SvgPathFigure>();

        // 現在位置と部分パスの開始位置（Z で戻る先）
        double x = 0, y = 0, startX = 0, startY = 0;

        // 直前の 3 次ベジェの第 2 制御点（S の第 1 制御点はこの点の反射）と、直前の 2 次ベジェの制御点
        double cubicX = 0, cubicY = 0;
        double quadX = 0, quadY = 0;

        SvgPathFigureBuilder? figure = null;

        // 直前のコマンド（大文字）。 S / T の制御点を反射できるかを決める
        var lastCommand = '\0';

        var index = 0;
        while (true)
        {
            SkipSeparators(data, ref index);
            if (index >= data.Length)
            {
                break;
            }

            var command = data[index];
            if (!char.IsAsciiLetter(command))
            {
                throw new FormatException("コマンドの位置に文字以外があります。");
            }

            index++;
            var relative = char.IsAsciiLetterLower(command);
            switch (char.ToUpperInvariant(command))
            {
                case 'M':
                    {
                        ReadPoint(data, ref index, out var mx, out var my);
                        if (relative)
                        {
                            mx += x;
                            my += y;
                        }

                        AddFigure(figures, ref figure, mx, my);
                        x = mx;
                        y = my;
                        startX = mx;
                        startY = my;

                        // M の後ろに続く座標は L として扱う（SVG の規則）
                        while (TryReadPoint(data, ref index, out var lx, out var ly))
                        {
                            var nx = relative ? x + lx : lx;
                            var ny = relative ? y + ly : ly;
                            Require(figure).AddLine(nx, ny);
                            x = nx;
                            y = ny;
                        }

                        break;
                    }

                case 'L':
                    while (TryReadPoint(data, ref index, out var lx, out var ly))
                    {
                        var nx = relative ? x + lx : lx;
                        var ny = relative ? y + ly : ly;
                        Require(figure).AddLine(nx, ny);
                        x = nx;
                        y = ny;
                    }

                    break;

                case 'H':
                    while (TryReadNumber(data, ref index, out var hx))
                    {
                        var nx = relative ? x + hx : hx;
                        Require(figure).AddLine(nx, y);
                        x = nx;
                    }

                    break;

                case 'V':
                    while (TryReadNumber(data, ref index, out var vy))
                    {
                        var ny = relative ? y + vy : vy;
                        Require(figure).AddLine(x, ny);
                        y = ny;
                    }

                    break;

                case 'C':
                    while (TryReadPoint(data, ref index, out var c1x, out var c1y))
                    {
                        if (!TryReadPoint(data, ref index, out var c2x, out var c2y)
                            || !TryReadPoint(data, ref index, out var ex, out var ey))
                        {
                            throw new FormatException("3 次ベジェの座標が不足しています。");
                        }

                        if (relative)
                        {
                            c1x += x; c1y += y;
                            c2x += x; c2y += y;
                            ex += x; ey += y;
                        }

                        Require(figure).AddCubic(c1x, c1y, c2x, c2y, ex, ey);
                        cubicX = c2x;
                        cubicY = c2y;
                        x = ex;
                        y = ey;
                    }

                    break;

                case 'S':
                    while (TryReadPoint(data, ref index, out var s2x, out var s2y))
                    {
                        if (!TryReadPoint(data, ref index, out var sex, out var sey))
                        {
                            throw new FormatException("3 次ベジェの座標が不足しています。");
                        }

                        if (relative)
                        {
                            s2x += x; s2y += y;
                            sex += x; sey += y;
                        }

                        // 第 1 制御点は直前の第 2 制御点の現在点に対する反射（直前が 3 次でなければ現在点）
                        var hasReflection = lastCommand is 'C' or 'S';
                        var s1x = hasReflection ? (2 * x) - cubicX : x;
                        var s1y = hasReflection ? (2 * y) - cubicY : y;
                        Require(figure).AddCubic(s1x, s1y, s2x, s2y, sex, sey);
                        cubicX = s2x;
                        cubicY = s2y;
                        x = sex;
                        y = sey;
                    }

                    break;

                case 'Q':
                    while (TryReadPoint(data, ref index, out var qx, out var qy))
                    {
                        if (!TryReadPoint(data, ref index, out var qex, out var qey))
                        {
                            throw new FormatException("2 次ベジェの座標が不足しています。");
                        }

                        if (relative)
                        {
                            qx += x; qy += y;
                            qex += x; qey += y;
                        }

                        AddQuadratic(Require(figure), x, y, qx, qy, qex, qey);
                        quadX = qx;
                        quadY = qy;
                        x = qex;
                        y = qey;
                    }

                    break;

                case 'T':
                    while (TryReadPoint(data, ref index, out var tex, out var tey))
                    {
                        if (relative)
                        {
                            tex += x; tey += y;
                        }

                        // 制御点は直前の制御点の現在点に対する反射（直前が 2 次でなければ現在点）
                        var hasReflection = lastCommand is 'Q' or 'T';
                        var tx = hasReflection ? (2 * x) - quadX : x;
                        var ty = hasReflection ? (2 * y) - quadY : y;
                        AddQuadratic(Require(figure), x, y, tx, ty, tex, tey);
                        quadX = tx;
                        quadY = ty;
                        x = tex;
                        y = tey;
                    }

                    break;

                case 'Z':
                    Require(figure).Close();
                    x = startX;
                    y = startY;
                    break;

                default:
                    throw new FormatException($"未対応のコマンドです: {command}");
            }

            lastCommand = char.ToUpperInvariant(command);
        }

        if (figure is not null)
        {
            figures.Add(figure.Build());
        }

        return figures;
    }

    /// <summary>図形を確定して次の図形を開始する。</summary>
    /// <param name="figures">確定済みの図形の一覧。</param>
    /// <param name="figure">組み立て中の図形。</param>
    /// <param name="x">開始点の X 座標。</param>
    /// <param name="y">開始点の Y 座標。</param>
    private static void AddFigure(
        List<SvgPathFigure> figures, ref SvgPathFigureBuilder? figure, double x, double y)
    {
        if (figure is not null)
        {
            figures.Add(figure.Build());
        }

        figure = SvgPathFigureBuilder.Start(x, y);
    }

    /// <summary>組み立て中の図形があることを確かめる。</summary>
    /// <param name="figure">組み立て中の図形。</param>
    /// <returns>組み立て中の図形。</returns>
    /// <exception cref="FormatException">先頭の <c>M</c> より前に描画コマンドが現れた場合。</exception>
    private static SvgPathFigureBuilder Require(SvgPathFigureBuilder? figure)
        => figure ?? throw new FormatException("M より前に描画コマンドがあります。");

    /// <summary>2 次ベジェを等価な 3 次ベジェへ直して追加する。</summary>
    /// <param name="figure">追加先の図形。</param>
    /// <param name="x">始点の X 座標。</param>
    /// <param name="y">始点の Y 座標。</param>
    /// <param name="cx">制御点の X 座標。</param>
    /// <param name="cy">制御点の Y 座標。</param>
    /// <param name="ex">終点の X 座標。</param>
    /// <param name="ey">終点の Y 座標。</param>
    /// <remarks>
    /// <b>図形は 3 次ベジェだけで表す</b>: 2 次ベジェを持たせると、画素への展開（<see cref="SvgPathRasterizer"/>）と<br/>
    /// 各 UI の形状への変換が種別ごとの分岐を持つことになる。 制御点を両端から 2/3 の位置へ置くと形は変わらない。
    /// </remarks>
    private static void AddQuadratic(
        SvgPathFigureBuilder figure, double x, double y, double cx, double cy, double ex, double ey)
    {
        var c1x = x + ((2.0 / 3.0) * (cx - x));
        var c1y = y + ((2.0 / 3.0) * (cy - y));
        var c2x = ex + ((2.0 / 3.0) * (cx - ex));
        var c2y = ey + ((2.0 / 3.0) * (cy - ey));
        figure.AddCubic(c1x, c1y, c2x, c2y, ex, ey);
    }

    /// <summary>区切り文字（空白・カンマ）を読み飛ばす。</summary>
    /// <param name="data">パス データ。</param>
    /// <param name="index">読み取り位置。</param>
    private static void SkipSeparators(string data, ref int index)
    {
        while (index < data.Length && (char.IsWhiteSpace(data[index]) || data[index] == ','))
        {
            index++;
        }
    }

    /// <summary>座標の組を読む。</summary>
    /// <param name="data">パス データ。</param>
    /// <param name="index">読み取り位置。</param>
    /// <param name="x">読み取った X 座標。</param>
    /// <param name="y">読み取った Y 座標。</param>
    /// <returns>読み取れた場合は true。</returns>
    private static bool TryReadPoint(string data, ref int index, out double x, out double y)
    {
        var position = index;
        if (TryReadNumber(data, ref index, out x) && TryReadNumber(data, ref index, out y))
        {
            return true;
        }

        index = position;
        x = 0;
        y = 0;
        return false;
    }

    /// <summary>座標の組を読み、読めない場合は例外にする。</summary>
    /// <param name="data">パス データ。</param>
    /// <param name="index">読み取り位置。</param>
    /// <param name="x">読み取った X 座標。</param>
    /// <param name="y">読み取った Y 座標。</param>
    /// <exception cref="FormatException">座標を読み取れない場合。</exception>
    private static void ReadPoint(string data, ref int index, out double x, out double y)
    {
        if (!TryReadPoint(data, ref index, out x, out y))
        {
            throw new FormatException("座標を読み取れません。");
        }
    }

    /// <summary>数値を 1 つ読む。</summary>
    /// <param name="data">パス データ。</param>
    /// <param name="index">読み取り位置（読めた分だけ進む）。</param>
    /// <param name="value">読み取った値。</param>
    /// <returns>読み取れた場合は true。</returns>
    /// <remarks>符号・小数・指数表記に対応する（<c>1.5e-3</c> など）。</remarks>
    private static bool TryReadNumber(string data, ref int index, out double value)
    {
        SkipSeparators(data, ref index);

        var start = index;
        if (index < data.Length && (data[index] == '+' || data[index] == '-'))
        {
            index++;
        }

        var digits = false;
        while (index < data.Length && char.IsAsciiDigit(data[index]))
        {
            index++;
            digits = true;
        }

        if (index < data.Length && data[index] == '.')
        {
            index++;
            while (index < data.Length && char.IsAsciiDigit(data[index]))
            {
                index++;
                digits = true;
            }
        }

        if (!digits)
        {
            index = start;
            value = 0;
            return false;
        }

        // 指数部（符号付き）
        if (index < data.Length && (data[index] == 'e' || data[index] == 'E'))
        {
            var exponentStart = index;
            index++;
            if (index < data.Length && (data[index] == '+' || data[index] == '-'))
            {
                index++;
            }

            if (index < data.Length && char.IsAsciiDigit(data[index]))
            {
                while (index < data.Length && char.IsAsciiDigit(data[index]))
                {
                    index++;
                }
            }
            else
            {
                index = exponentStart;
            }
        }

        value = double.Parse(data.AsSpan(start, index - start), NumberStyles.Float, CultureInfo.InvariantCulture);
        return true;
    }

    /// <summary>図形の組み立て（解析中の中間状態）。</summary>
    /// <remarks>構造体にして、解析のたびに新しいリストを作らないようにする。</remarks>
    private sealed class SvgPathFigureBuilder
    {
        /// <summary>開始点。</summary>
        private double _startX;

        /// <summary>開始点。</summary>
        private double _startY;

        /// <summary>線分・曲線の列。</summary>
        private List<SvgPathSegment>? _segments;

        /// <summary>図形が閉じられているかどうか。</summary>
        private bool _isClosed;

        /// <summary>組み立て中の図形があるかどうか。</summary>
        public bool IsOpen => _segments is not null;

        /// <summary>図形を開始する。</summary>
        /// <param name="x">開始点の X 座標。</param>
        /// <param name="y">開始点の Y 座標。</param>
        /// <returns>開始した図形。</returns>
        public static SvgPathFigureBuilder Start(double x, double y)
            => new() { _startX = x, _startY = y, _segments = [] };

        /// <summary>線分を追加する。</summary>
        /// <param name="x">終点の X 座標。</param>
        /// <param name="y">終点の Y 座標。</param>
        public void AddLine(double x, double y)
            => _segments!.Add(SvgPathSegment.CreateLine(x, y));

        /// <summary>3 次ベジェを追加する。</summary>
        /// <param name="c1x">第 1 制御点の X 座標。</param>
        /// <param name="c1y">第 1 制御点の Y 座標。</param>
        /// <param name="c2x">第 2 制御点の X 座標。</param>
        /// <param name="c2y">第 2 制御点の Y 座標。</param>
        /// <param name="x">終点の X 座標。</param>
        /// <param name="y">終点の Y 座標。</param>
        public void AddCubic(double c1x, double c1y, double c2x, double c2y, double x, double y)
            => _segments!.Add(SvgPathSegment.CreateCubic(c1x, c1y, c2x, c2y, x, y));

        /// <summary>図形を閉じる。</summary>
        public void Close() => _isClosed = true;

        /// <summary>図形を確定する。</summary>
        /// <returns>確定した図形。</returns>
        public SvgPathFigure Build()
            => new(_startX, _startY, _segments ?? [], _isClosed);
    }
}
