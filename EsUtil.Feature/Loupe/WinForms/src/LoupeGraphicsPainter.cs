using DrawingBrush = System.Drawing.SolidBrush;
using DrawingColor = System.Drawing.Color;
using DrawingCompositingMode = System.Drawing.Drawing2D.CompositingMode;
using DrawingGraphics = System.Drawing.Graphics;
using DrawingGraphicsUnit = System.Drawing.GraphicsUnit;
using DrawingImage = System.Drawing.Image;
using DrawingInterpolationMode = System.Drawing.Drawing2D.InterpolationMode;
using DrawingPixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode;
using DrawingRectangleF = System.Drawing.RectangleF;
using DrawingSmoothingMode = System.Drawing.Drawing2D.SmoothingMode;
using EsUtil.Platform.WinForms;
using EsUtil.Platform.WinForms.Imaging;
using EsUtil.Feature.Loupe.WinForms.Logging;
using Microsoft.Extensions.Logging;
using EsUtil.Platform.Core.Coord;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;

namespace EsUtil.Feature.Loupe.WinForms;

/// <summary>描画計画（<see cref="LoupeDrawPlan"/>）を GDI+ の描画 API へ写す描画実装。</summary>
/// <remarks>
/// <b>位置付け</b>: 描く層とその順序は描画層（<see cref="LoupePresenter"/>）が <see cref="LoupeDrawPlan.Layers"/> として単一所有する。<br/>
/// 本クラスは順序を判断せず、層ごとに GDI+ の描画 API を呼ぶだけである（座標・色・寸法はすべて計画に解決済み）。<br/>
/// <br/>
/// <b>キャンバスの抽象化を持たない</b>: 描画 API は本クラスが直接呼ぶ（UI フレームワークをまたぐ描画の抽象は、<br/>
/// フレームワークごとの描画モデルの差を吸収しきれないため導入しない）。 共有できるプリミティブは<br/>
/// <see cref="EsGeometryInterop"/>（<c>EsUtil.Platform.WinForms</c>）と、<see cref="GdiText"/> が所有する。<br/>
/// <br/>
/// <b>文字も本クラスが描く</b>: WinForms の子コントロールは半透明の背景を持てないため、<br/>
/// ラベルを要素として置くと背景のアルファ（既定は黒 60%）を再現できない。 したがって<br/>
/// <see cref="LoupeDrawLayer.Label"/> の層では、計画の配置指示（<see cref="LoupeLabelPlacement"/>）から<br/>
/// 背景と文字を GDI+ で描く（配置指示の矩形は DIP であるため、計画が持つ倍率で物理ピクセルへ換算する）。<br/>
/// <br/>
/// <b>透明の扱い</b>: ペーストボード（描画面の塗り）の色が透明の場合は<b>描画面を置き換えない</b>。<br/>
/// WinForms は画面へアルファを伝えられないため、透明は「下地（コントロールの背景色）を見せる」ことを意味する<br/>
/// （透明で塗ると未定義の下地が残る。<see cref="LoupeAppearance.ResolvePasteboardColor"/> が透明を返すのは<br/>
/// ペーストボードを非表示にした場合である）。<br/>
/// <br/>
/// <b>引数の検証</b>: 描画先の <see cref="DrawingGraphics"/> は必須である（null の場合は例外）。<br/>
/// 拡大元の画像は null を許す（画像が無い場合は拡大画像の層を描かない）。<br/>
/// <br/>
/// <b>UI 非依存のテスト</b>: 画素の検証は本クラスで行う（<see cref="DrawingGraphics"/> はビットマップから作れるため、<br/>
/// ウィンドウもメッセージ ループも要らない）。
/// </remarks>
internal static class LoupeGraphicsPainter
{
    /// <summary>描画計画を描画順に描く。</summary>
    /// <param name="graphics">描画先の描画面（物理ピクセル）。 null 不可。</param>
    /// <param name="source">拡大元の 100% 画像。 null の場合は拡大画像を描かない（画像外の色のみ）。</param>
    /// <param name="plan">描画層が解決した描画計画（層の順序・矩形・色を持つ）。</param>
    /// <param name="display">表示用の射影（ホストが表示に使っている画像。 省略可）。 拡大元と寸法が一致する場合だけ使う。</param>
    /// <param name="logger">描画中に画像が破棄されたことを記録するロガー（省略時は記録しない）。</param>
    /// <param name="regionCache">切り出し領域のGDI+ビットマップのキャッシュ（省略時は毎回複製する）。</param>
    /// <param name="logPrefix">ログの接頭辞。未指定または空白の場合は既定値を使う。</param>
    /// <exception cref="ArgumentNullException"><paramref name="graphics"/> が null の場合。</exception>
    /// <remarks>
    /// <b>層ごとに外観の表示可否（<c>Show*</c>）を見て描く</b>: 計画は表示可否で値を消さないため、<br/>
    /// 描くかどうかの判断は本クラス（描画側）が行う（色のアルファを「描かない」の代用にしない）。<br/>
    /// ペーストボード（描画面の消去）と拡大画像は表示可否を持たず、常に描く（ペーストボードは色が透明の場合だけ下地を残す）。<br/>
    /// <b>描画の前後で描画先の状態を保存・復帰する</b>（拡大画像の補間方法や塗りの合成方法を変えるため、<br/>
    /// 呼び出し側が同じ描画面へ続けて描いても影響が残らない。 描画完了通知のオーバーレイ描画が該当する）。
    /// </remarks>
    public static void Paint(
        DrawingGraphics graphics,
        EsReadOnlyBitmap? source,
        in LoupeDrawPlan plan,
        DrawingImage? display = null,
        ILogger? logger = null,
        LoupeRegionCache? regionCache = null,
        string? logPrefix = null)
    {
        ArgumentNullException.ThrowIfNull(graphics);

        var appearance = plan.Appearance;
        var state = graphics.Save();
        try
        {
            // 描画順は描画層（Layers）が単一所有する。 本クラスは順に写すだけで、順序を判断しない
            foreach (var layer in plan.Layers)
            {
                switch (layer)
                {
                    case LoupeDrawLayer.Pasteboard:
                        PaintPasteboard(graphics, in plan);
                        break;

                    case LoupeDrawLayer.Image:
                        PaintMagnifiedImage(graphics, source, in plan, display, logger, regionCache, logPrefix);
                        break;

                    case LoupeDrawLayer.Crosshair when appearance.ShowCrosshair:
                        PaintRects(graphics, plan.CrosshairPixelRects, appearance.CrossColor);
                        break;

                    case LoupeDrawLayer.Border when appearance.ShowBorder:
                        PaintRects(graphics, plan.BorderPixelRects, appearance.BorderColor);
                        break;

                    case LoupeDrawLayer.Label:
                        PaintLabels(graphics, in plan);
                        break;
                }
            }
        }
        finally
        {
            graphics.Restore(state);
        }
    }

    /// <summary>描画面をペーストボード（画像外の色）で置き換える。</summary>
    /// <param name="graphics">描画先の描画面。</param>
    /// <param name="plan">描画計画（描画面の矩形と外観を持つ）。</param>
    /// <remarks>
    /// <b>色をそのまま置き換える</b>（重ね塗りしない）: 半透明のペーストボードを前のフレームの上へ重ねると、<br/>
    /// 残像が透けて見える（描画面を保持する UI では前のフレームが残るため）。 そのため合成方法を「コピー」にして塗る。<br/>
    /// 透明（アルファ 0）の場合は塗らない（WinForms では下地を見せることが透明の意味になる）。
    /// </remarks>
    private static void PaintPasteboard(DrawingGraphics graphics, in LoupeDrawPlan plan)
    {
        var color = plan.Appearance.ResolvePasteboardColor();
        if (color.A == 0)
        {
            return;
        }

        using var brush = new DrawingBrush(color);
        var previous = graphics.CompositingMode;
        graphics.CompositingMode = DrawingCompositingMode.SourceCopy;
        try
        {
            graphics.FillRectangle(brush, plan.ClientPixelRect.ToRectangleF());
        }
        finally
        {
            graphics.CompositingMode = previous;
        }
    }

    /// <summary>十字線（縦・横）を同じ色で塗る。</summary>
    /// <param name="graphics">描画先の描画面。</param>
    /// <param name="rects">塗る矩形（物理ピクセル。 十字線の縦・横）。</param>
    /// <param name="color">塗り色（アルファを含む）。</param>
    private static void PaintRects(DrawingGraphics graphics, in LoupeCrosshairRects rects, DrawingColor color)
    {
        if (color.A == 0)
        {
            return;
        }

        var previous = graphics.SmoothingMode;
        graphics.SmoothingMode = DrawingSmoothingMode.None;
        using var brush = new DrawingBrush(color);
        try
        {
            for (var index = 0; index < LoupeCrosshairRects.Count; index++)
            {
                graphics.FillRectangle(brush, rects[index].ToRectangleF());
            }
        }
        finally
        {
            graphics.SmoothingMode = previous;
        }
    }

    /// <summary>枠線の矩形を同じ色で塗る。</summary>
    /// <param name="graphics">描画先の描画面。</param>
    /// <param name="rects">塗る矩形（物理ピクセル。 ホストが差し替えられる一覧）。</param>
    /// <param name="color">塗り色（アルファを含む）。</param>
    private static void PaintRects(DrawingGraphics graphics, IReadOnlyList<EsRect> rects, DrawingColor color)
    {
        if (rects.Count == 0 || color.A == 0)
        {
            return;
        }

        var previous = graphics.SmoothingMode;
        graphics.SmoothingMode = DrawingSmoothingMode.None;
        using var brush = new DrawingBrush(color);
        try
        {
            for (var index = 0; index < rects.Count; index++)
            {
                graphics.FillRectangle(brush, rects[index].ToRectangleF());
            }
        }
        finally
        {
            graphics.SmoothingMode = previous;
        }
    }

    /// <summary>ソース画像の切り出し領域を拡大描画する（ソースまたは切り出し領域が無い場合は何もしない）。</summary>
    /// <param name="graphics">描画先の描画面。</param>
    /// <param name="source">拡大元の 100% 画像。</param>
    /// <param name="plan">描画計画（切り出し領域と描画の矩形を持つ）。</param>
    /// <param name="display">表示用の射影（拡大元と寸法が一致する場合だけ使う。 省略可）。</param>
    /// <param name="logger">描画中に画像が破棄されたことを記録するロガー（省略時は記録しない）。</param>
    /// <param name="regionCache">切り出し領域のGDI+ビットマップのキャッシュ（省略時は毎回複製する）。</param>
    /// <remarks>
    /// <b>切り出しの領域は「描画の元矩形」で渡す</b>（切り出した画像を全体として作らない）: 切り出しが画像の外へ出る場合も、<br/>
    /// <b>画像と交差する部分だけ</b>を対応する描画先の部分矩形へ写し、外側は描かない（ペーストボードが出る）。<br/>
    /// 拡大は最近傍で行い、拡大率の整数倍をそのまま画素の区切りとして写す（滑らかにすると拡大した画素がぼやける）。<br/>
    /// 描画中にソースが破棄された場合（<see cref="ObjectDisposedException"/>）は何も描かずに戻る<br/>
    /// （ホストの状態と競合しても描画を継続できる。 画像外のみが残る）。
    /// </remarks>
    /// <param name="logPrefix">ログの接頭辞。未指定または空白の場合は既定値を使う。</param>
    private static void PaintMagnifiedImage(
        DrawingGraphics graphics,
        EsReadOnlyBitmap? source,
        in LoupeDrawPlan plan,
        DrawingImage? display,
        ILogger? logger,
        LoupeRegionCache? regionCache,
        string? logPrefix)
    {
        if (source is null || plan.MagnifiedImage is not { } image)
        {
            return;
        }

        try
        {
            var (crop, draw) = EsImageDrawMath.ClipToImage(source.Size, image.CropSourceRect, image.DrawClientPixelRect);
            if (crop.Width <= 0 || crop.Height <= 0)
            {
                return;
            }

            var previousInterpolation = graphics.InterpolationMode;
            var previousOffset = graphics.PixelOffsetMode;
            var previousSmoothing = graphics.SmoothingMode;
            graphics.InterpolationMode = DrawingInterpolationMode.NearestNeighbor;
            // 画素の中心を半ピクセルずらす（ずらさないと整数倍の拡大で端の区画が 1 画素ぶんずれる）
            graphics.PixelOffsetMode = DrawingPixelOffsetMode.Half;
            graphics.SmoothingMode = DrawingSmoothingMode.None;
            try
            {
                if (display is not null && IsUsableProjection(display, source))
                {
                    // 表示用の射影をそのまま使う（切り出しの複製も表示用の変換も作らない）
                    graphics.DrawImage(
                        display,
                        draw.ToRectangleF(),
                        new DrawingRectangleF(crop.X, crop.Y, crop.Width, crop.Height),
                        DrawingGraphicsUnit.Pixel);
                }
                else
                {
                    if (regionCache is not null)
                    {
                        var cropRect = new EsRectInt(crop.X, crop.Y, crop.Width, crop.Height);
                        var region = regionCache.Get(source, cropRect);
                        graphics.DrawImage(region, draw.ToRectangleF());
                    }
                    else
                    {
                        // キャッシュを使わない単発の描画経路（テスト・公開の単発描画）では
                        // 切り出しの領域だけを複製し、その場で解放する。
                        using var region = EsBitmapDrawingInterop.CopyRegion(source, crop.X, crop.Y, crop.Width, crop.Height);
                        graphics.DrawImage(region, draw.ToRectangleF());
                    }
                }
            }
            finally
            {
                graphics.InterpolationMode = previousInterpolation;
                graphics.PixelOffsetMode = previousOffset;
                graphics.SmoothingMode = previousSmoothing;
            }
        }
        catch (ObjectDisposedException ex)
        {
            // 描画中にソースが破棄された: 画像の層を描かずに戻る（ペーストボードのみが残る）
            // ホストの状態と競合する経路であり、調査できるよう記録する（静的入口からの描画では記録しない）
            logger?.LogSourceDisposed(ex, prefix: logPrefix);
        }
    }

    /// <summary>表示用の射影をそのまま使えるかどうかを判定する。</summary>
    /// <param name="display">表示用の射影。</param>
    /// <param name="source">拡大元の画像。</param>
    /// <returns>寸法（画素）が拡大元と一致する場合は true。 破棄済みの場合は false。</returns>
    /// <remarks>射影の画素の座標系が拡大元と一致するときだけ使う（一致しない射影は無視して拡大元から描く）。</remarks>
    private static bool IsUsableProjection(DrawingImage display, EsReadOnlyBitmap source)
    {
        try
        {
            return EsImageDrawMath.IsSameSize(new EsSizeInt(display.Width, display.Height), source.Size);
        }
        catch (Exception ex) when (ex is ObjectDisposedException or ArgumentException)
        {
            // 破棄済みの射影: 寸法を取得できないため「使えないヒント」として扱う（拡大元から描く）
            return false;
        }
    }

    /// <summary>中心座標ラベルの背景と文字を描く（表示する指示だけを描く）。</summary>
    /// <param name="graphics">描画先の描画面。</param>
    /// <param name="plan">描画計画（配置指示とスケーリング係数を持つ）。</param>
    /// <remarks>
    /// <b>表示可否は配置指示が持つ</b>: 計画は表示を止めても指示を消さないため、<br/>
    /// 描くかどうかは <see cref="LoupeLabelPlacement.IsVisible"/> を見て本クラスが判断する。<br/>
    /// 配置指示の矩形・余白・角丸・フォントサイズは DIP であるため、計画が持つ倍率で物理ピクセルへ換算する<br/>
    /// （文字は測る側と描く側で同じ画素サイズのフォントを使う。 <see cref="GdiText"/>）。
    /// </remarks>
    private static void PaintLabels(DrawingGraphics graphics, in LoupeDrawPlan plan)
    {
        if (plan.Label is not { IsVisible: true } label)
        {
            return;
        }

        var scaling = DpiScaler.NormalizeScaling(plan.ClientToPixelScaling);
        var bounds = ToPixelRect(label.DipRect, scaling);
        if (label.BackgroundColor.A != 0)
        {
            GdiFill.FillRoundRect(
                graphics,
                new EsRect(bounds.X, bounds.Y, bounds.Width, bounds.Height),
                label.CornerRadius * scaling,
                label.BackgroundColor);
        }

        if (label.Text.Length == 0)
        {
            return;
        }

        var origin = new PointF(
            bounds.X + (float)(label.PaddingX * scaling),
            bounds.Y + (float)(label.PaddingY * scaling));
        GdiText.Draw(graphics, label.Text, origin.X, origin.Y, label.FontSize, label.TextColor, scaling);
    }

    /// <summary>DIP の矩形を物理ピクセルの矩形へ換算する。</summary>
    /// <param name="rect">換算する矩形（DIP）。</param>
    /// <param name="scaling">表示 DIP → 物理ピクセルのスケーリング係数。</param>
    /// <returns>物理ピクセルの矩形（端数は保持する）。</returns>
    /// <remarks>位置は丸めない（丸めると同じ大きさのラベルでも倍率によって 1 画素ずれる）。</remarks>
    private static DrawingRectangleF ToPixelRect(EsRect rect, double scaling)
        => new(
            (float)(rect.X * scaling),
            (float)(rect.Y * scaling),
            (float)(rect.Width * scaling),
            (float)(rect.Height * scaling));

}