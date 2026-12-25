using EsUtil.Platform.Core.Coord;
using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Ui.WinForms.Interop.Imaging;

/// <summary>GDI+ のテキスト描画（フォント解決・実寸測定・描画）を単一所有する。</summary>
/// <remarks>
/// テキストの実寸は描画に使う API で測らなければ一致しないため、測定と描画を本クラスに集約する。<br/>
/// レイアウト規則（余白・配置・縦積み）は各コントロールのコアが単一所有し、本クラスは描画のプリミティブのみを提供する。<br/>
/// 矩形の塗りは <see cref="GdiFill"/> が単一所有する（本クラスは文字のみ）。<br/>
/// <br/>
/// <b>測定に専用の描画面を使う理由</b>: 描画先の <see cref="Graphics"/> は DPI に応じて拡大されているため、<br/>
/// そのまま測ると DIP ではなく物理ピクセルの寸法が返る。 測定は基準 DPI（96）の専用描画面で行い、<br/>
/// 描画は与えられた描画面の変換（DPI の拡大）に従う（両者を同じフォント サイズで扱うことで寸法が一致する）。<br/>
/// <b>フォントの単位はピクセル</b>である（描画先の <c>PageUnit</c> に依存しない固定の単位で扱う）。<br/>
/// <br/>
/// <b>資源の共有</b>: 測定用の描画面・フォント・ブラシはスレッドごとに 1 つを持つ（<see cref="Graphics"/> と<br/>
/// <see cref="SolidBrush"/> は複数のスレッドで同時に使えないため、スレッド単位で分ける）。
/// </remarks>
public static class GdiText
{
    /// <summary>測定に使う描画面（スレッドごとに 1 つ）。</summary>
    [ThreadStatic]
    private static Graphics? s_measure;

    /// <summary>測定に使う描画面の下地（スレッドごとに 1 つ）。</summary>
    [ThreadStatic]
    private static Bitmap? s_probe;

    /// <summary>描画に使うフォント（スレッドごとに 1 つ。 大きさが変わったときだけ作り直す）。</summary>
    [ThreadStatic]
    private static Font? s_font;

    /// <summary><see cref="s_font"/> を作ったときのフォント サイズ。</summary>
    [ThreadStatic]
    private static float s_fontSize;

    /// <summary><see cref="s_font"/> を作ったときのフォント ファミリ名。</summary>
    [ThreadStatic]
    private static string? s_fontFamilyName;

    /// <summary><see cref="s_font"/> を作ったときのフォントの太さ。</summary>
    [ThreadStatic]
    private static FontStyle s_fontStyle;

    /// <summary><see cref="s_font"/> を作ったときのフォント単位。</summary>
    [ThreadStatic]
    private static GraphicsUnit s_fontUnit;

    /// <summary>描画に使うブラシ（スレッドごとに 1 つ。 色だけを書き換える）。</summary>
    [ThreadStatic]
    private static SolidBrush? s_text;

    /// <summary>測定と描画に使う書式（スレッドごとに 1 つ）。</summary>
    /// <remarks>
    /// <see cref="StringFormat.GenericTypographic"/> を測定と描画の両方で使う（余白の加算規則を一致させ、<br/>
    /// 測定した寸法で作った背景から文字がはみ出さないようにする）。
    /// </remarks>
    [ThreadStatic]
    private static StringFormat? s_format;

    /// <summary>描画に使うフォント ファミリ（既定の UI フォント。 取得できない場合はコントロールの既定フォント）。</summary>
    /// <remarks>
    /// <see cref="SystemFonts.MessageBoxFont"/> は null を返しうるため、フォールバックを 1 箇所に閉じる<br/>
    /// （<see cref="Control.DefaultFont"/> は非 null）。
    /// </remarks>
    private static readonly FontFamily s_family = (SystemFonts.MessageBoxFont ?? Control.DefaultFont).FontFamily;

    /// <summary>指定したフォント ファミリ・サイズ・太さでフォントを取得する。</summary>
    /// <param name="family">フォント ファミリ。</param>
    /// <param name="fontSize">フォント サイズ。</param>
    /// <param name="style">フォントの太さ・スタイル。</param>
    /// <param name="unit">フォント サイズの単位。</param>
    /// <returns>指定したフォント。</returns>
    public static Font GetFont(FontFamily family, float fontSize, FontStyle style, GraphicsUnit unit)
    {
        ArgumentNullException.ThrowIfNull(family);
        return ResolveFont(family, fontSize, style, unit);
    }

    /// <summary>テキストの実寸（幅・行高）を測定する。</summary>
    /// <param name="text">測定するテキスト。 null 不可。</param>
    /// <param name="fontSize">フォント サイズ（DIP）。</param>
    /// <returns>テキストの実寸（DIP）。</returns>
    /// <remarks>測定は基準 DPI の専用描画面で行う（描画先の DPI に影響されない DIP の寸法を返す）。</remarks>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> が null の場合。</exception>
    public static EsSize Measure(string text, double fontSize)
    {
        ArgumentNullException.ThrowIfNull(text);

        var size = ResolveMeasure().MeasureString(text, ResolveFont(fontSize), new PointF(0, 0), ResolveFormat());
        return new EsSize(size.Width, size.Height);
    }

    /// <summary>指定したフォント ファミリ・スタイルでテキストの実寸を測定する。</summary>
    /// <param name="text">測定するテキスト。 null 不可。</param>
    /// <param name="family">フォント ファミリ。 null 不可。</param>
    /// <param name="fontSize">フォント サイズ（DIP）。</param>
    /// <param name="style">フォントのスタイル。</param>
    /// <returns>テキストの実寸（DIP）。</returns>
    public static EsSize Measure(string text, FontFamily family, double fontSize, FontStyle style)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(family);

        var size = ResolveMeasure().MeasureString(
            text,
            ResolveFont(family, (float)fontSize, style, GraphicsUnit.Pixel),
            new PointF(0, 0),
            ResolveFormat());
        return new EsSize(size.Width, size.Height);
    }

    /// <summary>テキストを左上原点で描画する。</summary>
    /// <param name="graphics">描画先（DPI の拡大が適用されていてよい）。 null 不可。</param>
    /// <param name="text">描画するテキスト。 null 不可。</param>
    /// <param name="left">描画領域の左端。</param>
    /// <param name="top">描画領域の上端（ベースラインではない）。</param>
    /// <param name="fontSize">フォント サイズ（DIP）。</param>
    /// <param name="color">文字色。</param>
    /// <remarks>描画先の変換（DPI の拡大）に従うため、フォント サイズは DIP のまま渡す。</remarks>
    /// <exception cref="ArgumentNullException"><paramref name="graphics"/> または <paramref name="text"/> が null の場合。</exception>
    public static void Draw(Graphics graphics, string text, double left, double top, double fontSize, Color color)
    {
        ArgumentNullException.ThrowIfNull(graphics);
        ArgumentNullException.ThrowIfNull(text);

        graphics.DrawString(
            text, ResolveFont(fontSize), ResolveText(color), new PointF((float)left, (float)top), ResolveFormat());
    }

    /// <summary>表示倍率を適用してテキストの実寸（幅・行高）を測定する。</summary>
    /// <param name="text">測定するテキスト。 null 不可。</param>
    /// <param name="fontSize">フォント サイズ（DIP）。</param>
    /// <param name="scaling">表示倍率（物理ピクセル / DIP）。 0 以下の場合は 1 として扱う。</param>
    /// <returns>テキストの実寸（DIP）。</returns>
    /// <remarks>
    /// 物理ピクセルで測った寸法を表示倍率で割って DIP へ戻す（描画に使う画素サイズのフォントと一致させる）。
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> が null の場合。</exception>
    public static EsSize Measure(string text, double fontSize, double scaling)
    {
        ArgumentNullException.ThrowIfNull(text);

        var normalized = DpiScaler.NormalizeScaling(scaling);
        var size = ResolveMeasure().MeasureString(
            text, ResolveFont(fontSize * normalized), new PointF(0, 0), ResolveFormat());
        return new EsSize(size.Width / normalized, size.Height / normalized);
    }

    /// <summary>表示倍率を適用してテキストを左上原点で描画する。</summary>
    /// <param name="graphics">描画先（DPI の拡大が適用されていてよい）。 null 不可。</param>
    /// <param name="text">描画するテキスト。 null 不可。</param>
    /// <param name="left">描画領域の左端（物理ピクセル）。</param>
    /// <param name="top">描画領域の上端（物理ピクセル。 ベースラインではない）。</param>
    /// <param name="fontSize">フォント サイズ（DIP）。</param>
    /// <param name="color">文字色。</param>
    /// <param name="scaling">表示倍率（物理ピクセル / DIP）。 0 以下の場合は 1 として扱う。</param>
    /// <remarks>
    /// フォント サイズを表示倍率で掛けて物理ピクセルの大きさにし、<paramref name="left"/>・<paramref name="top"/> の位置へ描く。
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="graphics"/> または <paramref name="text"/> が null の場合。</exception>
    public static void Draw(
        Graphics graphics, string text, double left, double top, double fontSize, Color color, double scaling)
    {
        ArgumentNullException.ThrowIfNull(graphics);
        ArgumentNullException.ThrowIfNull(text);

        var normalized = DpiScaler.NormalizeScaling(scaling);
        graphics.DrawString(
            text, ResolveFont(fontSize * normalized), ResolveText(color), new PointF((float)left, (float)top), ResolveFormat());
    }

    /// <summary>測定に使う描画面を取得する。</summary>
    /// <returns>基準 DPI（96）の描画面。</returns>
    /// <remarks>
    /// 下地（<see cref="Bitmap"/>）は描画面の寿命の間保持する（破棄されると描画面が無効になる）。<br/>
    /// 保持はスレッドの寿命と同じである。
    /// </remarks>
    private static Graphics ResolveMeasure()
    {
        var probe = s_probe;
        if (probe is null)
        {
            probe = new Bitmap(1, 1);
            s_probe = probe;
        }

        return s_measure ??= Graphics.FromImage(probe);
    }

    /// <summary>文字を描くフォントを取得する（大きさが変わったときだけ作り直す）。</summary>
    /// <param name="fontSize">フォント サイズ（DIP）。</param>
    /// <returns>指定の大きさのフォント（スレッドごとに共有する 1 つ）。</returns>
    /// <remarks><see cref="Font.Size"/> は読み取り専用であるため、大きさごとに作り直し、古いフォントは破棄する。</remarks>
    private static Font ResolveFont(double fontSize)
        => ResolveFont(s_family, (float)fontSize, FontStyle.Regular, GraphicsUnit.Pixel);

    /// <summary>フォントの指定が変わったときだけフォントを作り直す。</summary>
    private static Font ResolveFont(FontFamily family, float fontSize, FontStyle style, GraphicsUnit unit)
    {
        fontSize = Math.Max(0.1f, fontSize);
        if (s_font is null
            || s_fontSize != fontSize
            || !string.Equals(s_fontFamilyName, family.Name, StringComparison.Ordinal)
            || s_fontStyle != style
            || s_fontUnit != unit)
        {
            s_font?.Dispose();
            s_font = new Font(family, fontSize, style, unit);
            s_fontSize = fontSize;
            s_fontFamilyName = family.Name;
            s_fontStyle = style;
            s_fontUnit = unit;
        }

        return s_font;
    }

    /// <summary>文字を描くブラシを取得する（色だけを書き換える）。</summary>
    /// <param name="color">文字色。</param>
    /// <returns>書き換え済みのブラシ（スレッドごとに共有する 1 つ）。</returns>
    private static SolidBrush ResolveText(Color color)
    {
        var brush = s_text ??= new SolidBrush(color);
        brush.Color = color;
        return brush;
    }

    /// <summary>測定と描画に使う書式を取得する。</summary>
    /// <returns>文字の送りを詰めた書式（スレッドごとに共有する 1 つ）。</returns>
    private static StringFormat ResolveFormat() => s_format ??= StringFormat.GenericTypographic;
}
