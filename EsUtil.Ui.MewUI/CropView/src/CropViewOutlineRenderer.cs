using Aprillz.MewUI.Rendering;
using EsUtil.Feature.SelectionOverlay.Core.Internal;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Ui.MewUI.Interop;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Ui.MewUI.CropView;

/// <summary>選択矩形の破線オーバーレイを MewUI の描画コンテキストへ描画するレンダラー。</summary>
internal static class CropViewOutlineRenderer
{
    /// <summary>選択矩形の 4 辺を 2 色の破線で描画する。</summary>
    /// <param name="context">描画先のコンテキスト（ピクセル等倍で描画できる状態であること）。 null 不可。</param>
    /// <param name="selectionSourceRect">選択矩形（対象座標系・半開区間）。</param>
    /// <param name="captureTopLeft">ルーペの切り出し領域の左上（対象座標系）。</param>
    /// <param name="scale">対象座標 → ルーペ画像ピクセル座標の変換係数。</param>
    /// <param name="pixelSize">ルーペ画像の一辺のサイズ（ピクセル）。</param>
    /// <param name="colorA">破線の色 A（描画開始色）。</param>
    /// <param name="colorB">破線の色 B（色 A と交互に使用する）。</param>
    /// <remarks>破線の幾何はコアの <see cref="SelectionOutlineRasterizer"/> が単一所有する。</remarks>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> が null の場合。</exception>
    public static void DrawSelectionRect(
        IGraphicsContext context,
        EsRect selectionSourceRect,
        EsPoint captureTopLeft,
        double scale,
        int pixelSize,
        DrawingColor colorA,
        DrawingColor colorB)
    {
        ArgumentNullException.ThrowIfNull(context);

        var mewA = colorA.ToMewUIColor();
        var mewB = colorB.ToMewUIColor();

        foreach (var dash in SelectionOutlineRasterizer.EnumerateVisibleDashes(selectionSourceRect, captureTopLeft, scale, pixelSize))
        {
            context.FillRectangle(dash.Bounds.ToMewUIRect(), dash.IsColorA ? mewA : mewB);
        }
    }
}
