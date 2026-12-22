using EsUtil.Feature.Marquee.Core.Selection;
using EsUtil.Platform.Core.Coord;
using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.Marquee;

/// <summary>選択矩形コントロールの 1 フレーム分の幾何（選択矩形・注目矩形・ハンドル・マーカー）の解決を担う部分。</summary>
/// <remarks>
/// <b>本コアの公開する描画の入口は <see cref="ResolveGeometry"/> である</b>: 装飾（暗転マスク・枠線・内側の塗り）・<br/>
/// 文言・表示可否・描画順は描画の都合として提示層が解決するため、コアは幾何だけを返す。<br/>
/// <b>注目矩形と座標変換ポートは 1 回だけ解決する</b>: 外側の装飾・内側の装飾・サイズラベルが同じ注目矩形を使い、<br/>
/// すべての項目が同じ座標変換ポートを使う（各所が個別に解決すると矩形がずれ、変換の生成と評価が重複する）。<br/>
/// <b>可視性</b>: 公開の入口は <see cref="ResolveGeometry"/> だけであり、内部手順（ハンドル・マーカーの解決）は本アセンブリに限定する。
/// </remarks>
public sealed partial class MarqueeCore
{
    /// <summary>描画 1 フレーム分の幾何（選択矩形・注目矩形・ハンドル・マーカー）を解決する。</summary>
    /// <param name="request">描画の入力（設定・状態と描画時に決まる値）。</param>
    /// <returns>描画の幾何（注目矩形は DIP で終点の加算も解決済み、ハンドルとマーカーは DIP）。</returns>
    public static MarqueeGeometry ResolveGeometry(in MarqueeRenderRequest request)
    {
        var port = request.ResolvedPort;
        var focus = request.Focus;
        var focusDip = request.ResolveFocusDipRect(port);

        return new MarqueeGeometry(
            request.ClientSize,
            focusDip,
            focus,
            ResolveHandles(request, port),
            ResolveMarker(request, port),
            request.MouseSourcePosition,
            port.ToDip(request.MouseSourcePosition),
            request.IsPointerOver);
    }

    /// <summary>ドラッグハンドルの幾何を解決する。</summary>
    /// <param name="request">描画の入力。</param>
    /// <param name="port">解決済みの座標変換ポート（論理座標 → DIP）。</param>
    /// <returns>ハンドルの幾何。 選択が無い場合は null。</returns>
    /// <remarks>
    /// 中心位置（8 方向）と一辺サイズの適用を本メソッドが解決し、提示層へは矩形の一覧として渡す<br/>
    /// （位置の式を描画実装が持つと、ハンドルのヒットテストと同じ規則が 2 箇所になる）。<br/>
    /// 枠線の太さも設定（<see cref="MarqueeOptions.HandleBorderThickness"/>）から解決して渡す<br/>
    /// （描画実装が設定を読むと、幾何と線の太さの出所が分かれる）。<br/>
    /// 表示可否は描画実装が外観を見て判断する。
    /// </remarks>
    private static MarqueeHandles? ResolveHandles(in MarqueeRenderRequest request, ICoordTransform port)
    {
        // ハイライト中は選択を編集できない（表示専用）ため、ハンドルを出さない
        if (request.SelectionSourceRect is not { } rect || request.HighlightSourceRect is not null)
        {
            return null;
        }

        var options = request.Options;
        var dip = MarqueeRenderRequest.ToDipRect(rect, port);
        var half = options.HandleSize / 2;
        var selection = new MarqueeSelection(dip);

        return new MarqueeHandles(
            new MarqueeHandleRects(
                HandleRect(selection.Handle(MarqueeHitTarget.TopLeft)),
                HandleRect(selection.Handle(MarqueeHitTarget.TopCenter)),
                HandleRect(selection.Handle(MarqueeHitTarget.TopRight)),
                HandleRect(selection.Handle(MarqueeHitTarget.MiddleLeft)),
                HandleRect(selection.Handle(MarqueeHitTarget.MiddleRight)),
                HandleRect(selection.Handle(MarqueeHitTarget.BottomLeft)),
                HandleRect(selection.Handle(MarqueeHitTarget.BottomCenter)),
                HandleRect(selection.Handle(MarqueeHitTarget.BottomRight))),
            options.HandleBorderThickness);

        EsRect HandleRect(EsPoint center)
            => new(center.X - half, center.Y - half, options.HandleSize, options.HandleSize);
    }

    /// <summary>始点マーカー（十字線）の幾何を解決する。</summary>
    /// <param name="request">描画の入力。</param>
    /// <param name="port">解決済みの座標変換ポート（論理座標 → DIP）。</param>
    /// <returns>マーカーの幾何。 nudge 中でない場合は null。</returns>
    /// <remarks>
    /// 色と線の太さは体裁（提示層の外観）が単一所有するため、本メソッドは中心と半幅だけを返す<br/>
    /// （幾何に太さを持たせると、同じ線の太さがコアと外観の 2 箇所に存在することになる）。
    /// </remarks>
    private static MarqueeMarker? ResolveMarker(in MarqueeRenderRequest request, ICoordTransform port)
    {
        if (!request.IsMarkerActive)
        {
            return null;
        }

        return new MarqueeMarker(
            port.ToDip(request.MarkerPosition),
            request.Options.MarkerLength / 2);
    }
}
