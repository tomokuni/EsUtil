using Aprillz.MewUI.Rendering;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.MewUI.Imaging;
using EsUtil.Feature.Loupe.MewUI.Logging;
using Microsoft.Extensions.Logging;

namespace EsUtil.Feature.Loupe.MewUI;

/// <summary>描画計画（<see cref="LoupeDrawPlan"/>）を MewUI の描画 API へ写す描画実装。</summary>
/// <remarks>
/// <b>位置付け</b>: 描く層とその順序は描画層（<see cref="LoupePresenter"/>）が <see cref="LoupeDrawPlan.Layers"/> として単一所有する。<br/>
/// 本クラスは順序を判断せず、層ごとに描画 API を呼ぶだけである（座標・色・寸法はすべて計画に解決済み）。<br/>
/// <b>キャンバスの抽象化を持たない</b>: 描画 API は本クラスが直接呼ぶ（フレームワーク標準の <see cref="IGraphicsContext"/>）。<br/>
/// <b>画素の検証</b>: 画素の比較はテストが行う（バックエンドのオフスクリーン表面を読み戻す）。
/// </remarks>
internal static class LoupePainter
{
    /// <summary>画像の変換結果を保持する結び付け（<see cref="LoupeControl.DrawPlan"/> 用の共有のもの）。</summary>
    /// <remarks>
    /// <b>コントロールの描画では使わない</b>: 本クラスは複数のルーペで共有されるため、1 つの結び付けだと
    /// ルーペを 2 つ描くたびに画像（画素数分）を作り直す（<see cref="LoupeControl"/> は自前の結び付けを渡す）。
    /// </remarks>
    [ThreadStatic]
    private static ImageBinding? s_images;

    /// <summary>描画計画を描画先へ写す。</summary>
    /// <param name="context">描画先のコンテキスト。</param>
    /// <param name="source">拡大元の 100% 画像。 null の場合は画像の層を描かない（ペーストボードのみ）。</param>
    /// <param name="plan">描画計画（層の順序・矩形・色を持つ）。</param>
    /// <param name="binding">
    /// 画像の変換結果を保持する結び付け。 <b>呼び出し元（ルーペ 1 つ）が所有するものを渡す</b>。
    /// null の場合は共有のものを使う（<see cref="LoupeControl.DrawPlan"/> のような単発の描画用）。
    /// </param>
    /// <param name="display">表示用の射影（ホストが表示に使っている画像。 省略可）。 拡大元と寸法が一致する場合だけ使う。</param>
    /// <param name="logger">描画中に画像が破棄されたことを記録するロガー（省略時は記録しない）。</param>
    /// <param name="logPrefix">ログの接頭辞。未指定または空白の場合は既定値を使う。</param>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> が null の場合。</exception>
    /// <remarks>
    /// <b>層ごとに外観の表示可否（<c>Show*</c>）を見て描く</b>: 計画は表示可否で値を消さないため、<br/>
    /// 描くかどうかの判断は本クラス（描画側）が行う（色のアルファを「描かない」の代用にしない）。<br/>
    /// ペーストボード（描画面の消去）と拡大画像は表示可否を持たず、常に描く。<br/>
    /// <b>結び付けを呼び出し元から受け取る理由</b>: 共有の結び付けは最後に変換した 1 枚しか保持しないため、
    /// ソースの異なるルーペを同じフレームで描くと<b>毎フレーム両方の画像を作り直す</b>。
    /// </remarks>
    public static void Paint(
        IGraphicsContext context, EsReadOnlyBitmap? source, in LoupeDrawPlan plan, ImageBinding? binding = null, IImage? display = null,
        ILogger? logger = null,
        string? logPrefix = null)
    {
        ArgumentNullException.ThrowIfNull(context);

        var appearance = plan.Appearance;
        var images = binding ?? (s_images ??= new ImageBinding());

        // 描画順は描画層（Layers）が単一所有する。 本クラスは順に写すだけで、順序を判断しない
        foreach (var layer in plan.Layers)
        {
            switch (layer)
            {
                case LoupeDrawLayer.Pasteboard:
                    // 描画面（ルーペの矩形）だけを塗る。 コンテキスト全体を消す Clear は使わない
                    // （Clear はウィンドウの描画面全体を消すため、背後の撮影画像まで消える）
                    MewFill.FillRect(context, plan.ClientPixelRect, appearance.ResolvePasteboardColor());
                    break;

                case LoupeDrawLayer.Image:
                    DrawMagnifiedImage(context, images, source, in plan, display, logger, logPrefix);
                    break;

                case LoupeDrawLayer.Crosshair when appearance.ShowCrosshair:
                    for (var index = 0; index < LoupeCrosshairRects.Count; index++)
                    {
                        MewFill.FillRect(context, plan.CrosshairPixelRects[index], appearance.CrossColor);
                    }

                    break;

                case LoupeDrawLayer.Border when appearance.ShowBorder:
                    MewFill.FillRects(context, plan.BorderPixelRects, appearance.BorderColor);
                    break;

                case LoupeDrawLayer.Label:
                    // 中心座標ラベルは UI 要素として配置するため、本層では何もしない
                    break;
            }
        }
    }

    /// <summary>ソース画像の切り出し領域を拡大描画する（ソースまたは切り出し領域が無い場合は何もしない）。</summary>
    /// <param name="context">描画先のコンテキスト。</param>
    /// <param name="images">画像の変換結果を保持する結び付け。</param>
    /// <param name="source">拡大元の 100% 画像。</param>
    /// <param name="plan">描画計画（切り出し領域と描画の矩形を持つ）。</param>
    /// <param name="display">表示用の射影（拡大元と寸法が一致する場合だけ使う）。</param>
    /// <param name="logger">描画中に画像が破棄されたことを記録するロガー（省略時は記録しない）。</param>
    /// <remarks>
    /// <b>切り出しの領域は「描画の元矩形」で渡します</b>（複製した画像を作りません）: 切り出しが画像の外へ出る場合も、
    /// <b>画像と交差する部分だけ</b>を対応する描画先の部分矩形へ写し、外側は描きません（ペーストボードが出る）。<br/>
    /// 描画中にソースが破棄された場合（<see cref="ObjectDisposedException"/>）は何も描かずに戻る。
    /// </remarks>
    /// <param name="logPrefix">ログの接頭辞。未指定または空白の場合は既定値を使う。</param>
    private static void DrawMagnifiedImage(
        IGraphicsContext context,
        ImageBinding images,
        EsReadOnlyBitmap? source,
        in LoupeDrawPlan plan,
        IImage? display,
        ILogger? logger,
        string? logPrefix)
    {
        if (source is null || plan.MagnifiedImage is not { } image)
        {
            return;
        }

        var rect = image.CropSourceRect;

        try
        {
            // 画像と交差する部分だけを描く（外側は描かない ＝ ペーストボードが出る）
            var (cropRect, drawRect) = EsImageDrawMath.ClipToImage(source.Size, rect, image.DrawClientPixelRect);
            if (cropRect.Width <= 0 || cropRect.Height <= 0)
            {
                return;
            }

            images.Draw(context, source, cropRect, drawRect, display);
        }
        catch (ObjectDisposedException ex)
        {
            // 描画中にソースが破棄された: 画像の層を描かずに戻る（ペーストボードのみが残る）
            // ホストの状態と競合する経路であり、調査できるよう記録する（静的入口からの描画では記録しない）
            logger?.LogSourceDisposed(ex, prefix: logPrefix);
        }
    }

}
