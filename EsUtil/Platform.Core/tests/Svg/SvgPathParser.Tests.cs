using EsUtil.Platform.Core.Svg;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Svg;

/// <summary><see cref="SvgPathParser"/> の単体テスト（SVG パス データの解析）。</summary>
/// <remarks>
/// 直線（<c>M</c> / <c>L</c> / <c>H</c> / <c>V</c>）・曲線（<c>C</c> / <c>S</c> / <c>Q</c> / <c>T</c>）・閉じる（<c>Z</c>）の<br/>
/// 解釈（絶対・相対・暗黙の繰り返し・制御点の反射・未対応コマンドの扱い）を固定する。
/// </remarks>
public class SvgPathParserTests
{
    /// <summary>絶対コマンドの図形が読めることを検証する。</summary>
    [Fact]
    internal void Parse_絶対コマンドの図形を読む()
    {
        var figures = SvgPathParser.Parse("M1 2 L3 4 H5 V6 C7 8 9 10 11 12 Z");

        var figure = Assert.Single(figures);
        Assert.Equal(1, figure.StartX);
        Assert.Equal(2, figure.StartY);
        Assert.True(figure.IsClosed);

        // L / H / V / C / Z の順に 4 つのセグメントが並ぶ
        Assert.Equal(4, figure.Segments.Count);
        Assert.False(figure.Segments[0].IsCubic);
        Assert.Equal(3, figure.Segments[0].X);
        Assert.Equal(4, figure.Segments[0].Y);

        Assert.False(figure.Segments[1].IsCubic);
        Assert.Equal(5, figure.Segments[1].X);
        Assert.Equal(4, figure.Segments[1].Y);

        Assert.False(figure.Segments[2].IsCubic);
        Assert.Equal(5, figure.Segments[2].X);
        Assert.Equal(6, figure.Segments[2].Y);

        Assert.True(figure.Segments[3].IsCubic);
        Assert.Equal(11, figure.Segments[3].X);
        Assert.Equal(12, figure.Segments[3].Y);
    }

    /// <summary>相対コマンドが直前の位置からの移動として読めることを検証する。</summary>
    [Fact]
    internal void Parse_相対コマンドを直前の位置からの移動として読む()
    {
        var figures = SvgPathParser.Parse("M10 10 l5 0 v5 h-5 z");

        var figure = Assert.Single(figures);
        Assert.Equal(10, figure.StartX);
        Assert.Equal(10, figure.StartY);
        Assert.Equal(15, figure.Segments[0].X);
        Assert.Equal(10, figure.Segments[0].Y);
        Assert.Equal(15, figure.Segments[1].X);
        Assert.Equal(15, figure.Segments[1].Y);
        Assert.Equal(10, figure.Segments[2].X);
        Assert.Equal(15, figure.Segments[2].Y);
        Assert.True(figure.IsClosed);
    }

    /// <summary>M の後に続く座標が線分として読めることを検証する。</summary>
    [Fact]
    internal void Parse_移動の後の座標を線分として読む()
    {
        var figures = SvgPathParser.Parse("M0 0 10 0 10 10");

        var figure = Assert.Single(figures);
        Assert.Equal(2, figure.Segments.Count);
        Assert.Equal(10, figure.Segments[1].X);
        Assert.Equal(10, figure.Segments[1].Y);
        Assert.False(figure.IsClosed);
    }

    /// <summary>複数の図形が別々に読めることを検証する。</summary>
    [Fact]
    internal void Parse_複数の図形を分けて読む()
    {
        var figures = SvgPathParser.Parse("M0 0 L1 1 Z M5 5 L6 6 Z");

        Assert.Equal(2, figures.Count);
        Assert.Equal(5, figures[1].StartX);
        Assert.Equal(6, figures[1].Segments[0].X);
    }

    /// <summary>未対応のコマンドが空の結果になることを検証する。</summary>
    [Fact]
    internal void Parse_未対応のコマンドは空を返す()
    {
        // 円弧（A）はアイコンに現れないため未対応である（誤った形を描くより描かない）
        Assert.Empty(SvgPathParser.Parse("M0 0 A5 5 0 0 1 10 10 Z"));
    }

    /// <summary>空の入力が空の結果になることを検証する。</summary>
    /// <param name="data">入力。</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    internal void Parse_空の入力は空を返す(string? data) => Assert.Empty(SvgPathParser.Parse(data));

    /// <summary>先頭の M より前の描画コマンドを拒否することを検証する。</summary>
    [Fact]
    internal void Parse_移動より前の描画コマンドは空を返す() => Assert.Empty(SvgPathParser.Parse("L1 1"));

    /// <summary>滑らかな 3 次ベジェ（S）が直前の制御点の反射を第 1 制御点にすることを検証する。</summary>
    [Fact]
    internal void Parse_滑らかな三次ベジェは直前の制御点を反射する()
    {
        // C の第 2 制御点は (8, 2)。 現在点 (10, 10) に対する反射は (12, 18)
        var figures = SvgPathParser.Parse("M0 0 C2 0 8 2 10 10 S18 20 20 30");

        var segment = Assert.Single(figures[0].Segments, s => s.IsCubic && s.X == 20);
        Assert.Equal(12, segment.C1X);
        Assert.Equal(18, segment.C1Y);
        Assert.Equal(18, segment.C2X);
        Assert.Equal(20, segment.C2Y);
        Assert.Equal(20, segment.X);
        Assert.Equal(30, segment.Y);
    }

    /// <summary>直線の直後の S が現在点を第 1 制御点にすることを検証する（直前が 3 次でない場合）。</summary>
    [Fact]
    internal void Parse_曲線の後でない滑らかな三次ベジェは現在点を使う()
    {
        var figures = SvgPathParser.Parse("M0 0 L10 0 S20 10 20 20");

        var segment = Assert.Single(figures[0].Segments, s => s.IsCubic);
        Assert.Equal(10, segment.C1X);
        Assert.Equal(0, segment.C1Y);
    }

    /// <summary>2 次ベジェ（Q）が等価な 3 次ベジェへ変換されることを検証する。</summary>
    [Fact]
    internal void Parse_二次ベジェを三次ベジェへ変換する()
    {
        // 始点 (0,0)・制御点 (10,20)・終点 (20,0) の等価な 3 次ベジェ
        var figures = SvgPathParser.Parse("M0 0 Q10 20 20 0");

        var segment = Assert.Single(figures[0].Segments);
        Assert.True(segment.IsCubic);
        Assert.Equal(20.0 / 3.0, segment.C1X, 9);
        Assert.Equal(40.0 / 3.0, segment.C1Y, 9);
        Assert.Equal(40.0 / 3.0, segment.C2X, 9);
        Assert.Equal(40.0 / 3.0, segment.C2Y, 9);
        Assert.Equal(20, segment.X);
        Assert.Equal(0, segment.Y);
    }

    /// <summary>滑らかな 2 次ベジェ（T）が直前の制御点の反射を制御点にすることを検証する。</summary>
    [Fact]
    internal void Parse_滑らかな二次ベジェは直前の制御点を反射する()
    {
        // Q の制御点は (10, 20)、現在点 (20, 0) に対する反射は (30, -20)。
        // 等価な 3 次ベジェの第 1 制御点は始点 (20,0) から制御点 (30,-20) の 2/3 の位置
        var figures = SvgPathParser.Parse("M0 0 Q10 20 20 0 T40 0");

        var segment = figures[0].Segments[^1];
        Assert.True(segment.IsCubic);
        Assert.Equal(20 + (20.0 / 3.0), segment.C1X, 9);
        Assert.Equal(-40.0 / 3.0, segment.C1Y, 9);
        Assert.Equal(40, segment.X);
        Assert.Equal(0, segment.Y);
    }

    /// <summary>相対の曲線コマンドが直前の位置からの移動として読めることを検証する。</summary>
    [Fact]
    internal void Parse_相対の曲線コマンドを直前の位置からの移動として読む()
    {
        var figures = SvgPathParser.Parse("M10 10 s5 0 10 0 q5 5 10 0 t10 0");

        var segments = figures[0].Segments;
        Assert.Equal(3, segments.Count);
        Assert.Equal(20, segments[0].X);
        Assert.Equal(10, segments[0].Y);
        Assert.Equal(30, segments[1].X);
        Assert.Equal(10, segments[1].Y);
        Assert.Equal(40, segments[2].X);
        Assert.Equal(10, segments[2].Y);
    }
}
