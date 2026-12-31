using Aprillz.MewUI.Rendering;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Feature.AreaSelector.Core.Internal;
using EsUtil.Platform.MewUI;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Feature.AreaSelector.MewUI;

/// <summary>選択矩形の破線オーバーレイを MewUI の描画コンテキストへ描画するレンダラー。</summary>
/// <remarks>
/// 破線の幾何（位置・長さ・色の種別）はコアの <c>AreaSelectorOutlineRasterizer.EnumerateDashes</c> が単一所有するため、<br/>
/// 本クラスは列挙された 1 ピクセル厚の矩形を色ごとに塗るだけである（Avalonia 版と同じ破線になる）。<br/>
/// 塗りは矩形の列として写すため、線種を持たない描画 API でも同じ見た目になる。
/// </remarks>
internal static class AreaSelectorRenderer
{
    /// <summary>選択矩形の 4 辺を 2 色の破線でコンテキストへ描画する。</summary>
    /// <param name="context">描画先のコンテキスト（ピクセル等倍で描画できる状態であること）。</param>
    /// <param name="selectionSourceRect">選択矩形（対象座標系・半開区間）。</param>
    /// <param name="captureTopLeft">ルーペの切り出し領域の左上（対象座標系）。</param>
    /// <param name="scale">対象座標 → ルーペ画像ピクセル座標の変換係数。</param>
    /// <param name="pixelSize">ルーペ画像の一辺のサイズ（ピクセル）。</param>
    /// <param name="colorA">破線の色 A（描画開始色）。</param>
    /// <param name="colorB">破線の色 B（色 A と交互に使用する）。</param>
    /// <remarks>可視域へ絞った列挙は破線ラスタライザーが単一所有する。</remarks>
    public static void DrawSelectionRect(
        IGraphicsContext context,
        EsRect selectionSourceRect,
        EsPoint captureTopLeft,
        double scale,
        int pixelSize,
        DrawingColor colorA,
        DrawingColor colorB)
        => DrawSelectionRect(
            context,
            selectionSourceRect,
            captureTopLeft,
            scale,
            pixelSize,
            colorA,
            colorB,
            dashes: null);

    /// <summary>再利用する破線を指定して選択矩形を描画する。</summary>
    internal static void DrawSelectionRect(
        IGraphicsContext context,
        EsRect selectionSourceRect,
        EsPoint captureTopLeft,
        double scale,
        int pixelSize,
        DrawingColor colorA,
        DrawingColor colorB,
        IReadOnlyList<AreaSelectorOutlineRasterizer.Dash>? dashes)
    {
        ArgumentNullException.ThrowIfNull(context);

        var mewA = colorA.ToMewUIColor();
        var mewB = colorB.ToMewUIColor();

        dashes ??= AreaSelectorOutlineRasterizer.EnumerateVisibleDashes(
            selectionSourceRect, captureTopLeft, scale, pixelSize);
        foreach (var dash in dashes)
        {
            context.FillRectangle(dash.Bounds.ToMewUIRect(), dash.IsColorA ? mewA : mewB);
        }
    }
}
