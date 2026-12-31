using Avalonia.Media;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Feature.AreaSelector.Core.Internal;
using EsUtil.Platform.AvaloniaUI.Imaging;
using EsUtil.Platform.AvaloniaUI;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Feature.AreaSelector.AvaloniaUI;

/// <summary>選択矩形の破線オーバーレイを Avalonia の描画コンテキストへ描画するレンダラー。</summary>
/// <remarks>
/// 破線の幾何（位置・長さ・色の種別）はコアの <c>AreaSelectorOutlineRasterizer.EnumerateDashes</c> が単一所有するため、<br/>
/// 本クラスは列挙された 1 ピクセル厚の矩形を色ごとに塗るだけである（MewUI 版と同じ破線になる）。<br/>
/// 塗りは 2 色ぶんのブラシ（<see cref="SolidColorBrushCache"/> が共有する）で行う。
/// </remarks>
internal static class AreaSelectorOutlineContextRenderer
{
    /// <summary>選択矩形の 4 辺を 2 色の破線で描画する。</summary>
    /// <param name="context">描画先の描画コンテキスト（描画中のみ有効）。 null 不可。</param>
    /// <param name="selectionSourceRect">選択矩形（対象座標系・半開区間）。</param>
    /// <param name="captureTopLeft">ルーペの切り出し領域の左上（対象座標系）。</param>
    /// <param name="scale">対象座標 → ルーペ画像ピクセル座標の変換係数。</param>
    /// <param name="pixelSize">ルーペ画像の一辺のサイズ（ピクセル）。</param>
    /// <param name="colorA">破線の色 A（描画開始色）。</param>
    /// <param name="colorB">破線の色 B（色 A と交互に使用する）。</param>
    /// <remarks>可視域へ絞った列挙は破線ラスタライザーが単一所有する。</remarks>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> が null の場合。</exception>
    public static void DrawSelectionRect(
        DrawingContext context,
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
        DrawingContext context,
        EsRect selectionSourceRect,
        EsPoint captureTopLeft,
        double scale,
        int pixelSize,
        DrawingColor colorA,
        DrawingColor colorB,
        IReadOnlyList<AreaSelectorOutlineRasterizer.Dash>? dashes)
    {
        ArgumentNullException.ThrowIfNull(context);

        // 破線は 2 色を交互に使うため、ブラシは 2 つだけ取得して使い回す
        var brushA = SolidColorBrushCache.GetOrCreate(colorA);
        var brushB = SolidColorBrushCache.GetOrCreate(colorB);

        dashes ??= AreaSelectorOutlineRasterizer.EnumerateVisibleDashes(
            selectionSourceRect, captureTopLeft, scale, pixelSize);
        foreach (var dash in dashes)
        {
            context.FillRectangle(dash.IsColorA ? brushA : brushB, dash.Bounds.ToAvaloniaRect());
        }
    }
}
