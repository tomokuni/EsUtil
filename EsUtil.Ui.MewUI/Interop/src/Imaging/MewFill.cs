using Aprillz.MewUI.Rendering;
using EsUtil.Platform.Core.Geometry;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Ui.MewUI.Interop.Imaging;

/// <summary>MewUI の描画 API で矩形・角丸矩形を単色で塗る。</summary>
/// <remarks>
/// <b>色と座標の変換を 1 か所に閉じる</b>: コントロール側はコアの矩形と色を渡すだけで、MewUI の型へ写す規則を書き写さない。<br/>
/// <b>アルファを含む色はそのまま渡す</b>: 透過の扱いは MewUI の描画 API が行う。
/// </remarks>
public static class MewFill
{
    /// <summary>矩形を単色で塗る。</summary>
    /// <param name="context">描画先のコンテキスト。</param>
    /// <param name="rect">塗る矩形（DIP）。</param>
    /// <param name="color">塗り色。</param>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> が null の場合。</exception>
    public static void FillRect(IGraphicsContext context, EsRect rect, DrawingColor color)
    {
        ArgumentNullException.ThrowIfNull(context);

        context.FillRectangle(rect.ToMewUIRect(), color.ToMewUIColor());
    }

    /// <summary>複数の矩形をすべて同じ色で塗る。</summary>
    /// <param name="context">描画先のコンテキスト。</param>
    /// <param name="rects">塗る矩形の一覧（DIP）。</param>
    /// <param name="color">塗り色。</param>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> または <paramref name="rects"/> が null の場合。</exception>
    public static void FillRects(IGraphicsContext context, IReadOnlyList<EsRect> rects, DrawingColor color)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(rects);

        if (rects.Count == 0)
        {
            return;
        }

        var mewColor = color.ToMewUIColor();
        for (var index = 0; index < rects.Count; index++)
        {
            context.FillRectangle(rects[index].ToMewUIRect(), mewColor);
        }
    }

    /// <summary>角丸矩形を単色で塗る（角丸が 0 以下の場合は矩形として塗る）。</summary>
    /// <param name="context">描画先のコンテキスト。</param>
    /// <param name="rect">塗る矩形（DIP）。</param>
    /// <param name="cornerRadius">角丸の半径（DIP）。</param>
    /// <param name="color">塗り色。</param>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> が null の場合。</exception>
    public static void FillRoundRect(IGraphicsContext context, EsRect rect, double cornerRadius, DrawingColor color)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (cornerRadius > 0)
        {
            context.FillRoundedRectangle(rect.ToMewUIRect(), cornerRadius, cornerRadius, color.ToMewUIColor());
            return;
        }

        context.FillRectangle(rect.ToMewUIRect(), color.ToMewUIColor());
    }
}
