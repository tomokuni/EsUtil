using Aprillz.MewUI;
using Aprillz.MewUI.Rendering;
using Aprillz.MewUI.Text;
using EsUtil.Platform.Core.Coord;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Ui.MewUI.Interop.Imaging;

/// <summary>MewUI の描画 API で単純な 1 行の文字を描く。</summary>
/// <remarks>
/// <b>折り返しと行の配置は扱わない</b>: 書式付き文字列の描画は各コントロールの描画クラスが担う。<br/>
/// <b>文字の体裁は固定する</b>（太字・斜体は扱わない）。
/// </remarks>
public static class MewText
{
    private static readonly Dictionary<(string Text, double FontSize, uint Dpi), ITextLayout> s_layouts = [];

    private const int CacheLimit = 64;

    /// <summary>文字列を 1 行で描く（空文字列の場合は何もしない）。</summary>
    /// <param name="context">描画先のコンテキスト。</param>
    /// <param name="text">描く文字列。</param>
    /// <param name="left">文字の左上の位置（DIP）。</param>
    /// <param name="top">文字の左上の位置（DIP）。</param>
    /// <param name="fontSize">文字の大きさ（DIP）。</param>
    /// <param name="color">文字色。</param>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> が null の場合。</exception>
    public static void Draw(
        IGraphicsContext context, string text, double left, double top, double fontSize, DrawingColor color)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (text.Length == 0)
        {
            return;
        }

        var layout = ResolveLayout(context, text, fontSize);
        var options = new TextDrawOptions { Foreground = color.ToMewUIColor() };
        context.Text.Draw(layout, new Point(left, top), in options);
    }

    private static ITextLayout ResolveLayout(IGraphicsContext context, string text, double fontSize)
    {
        var dpi = (uint)Math.Round(DpiScaler.ToDpi(context.DpiScale));
        var key = (text, fontSize, dpi);
        if (s_layouts.TryGetValue(key, out var cached))
        {
            return cached;
        }

        if (s_layouts.Count >= CacheLimit)
        {
            s_layouts.Clear();
        }

        var request = new TextLayoutRequest
        {
            Text = text.AsMemory(),
            Dpi = dpi,
            DefaultStyle = new TextRunStyle
            {
                FontFamily = "Segoe UI",
                FontSize = fontSize,
                Weight = FontWeight.Normal,
            },
        };

        var layout = Application.DefaultGraphicsFactory.TextEngine.CreateLayout(request);
        s_layouts[key] = layout;
        return layout;
    }
}
