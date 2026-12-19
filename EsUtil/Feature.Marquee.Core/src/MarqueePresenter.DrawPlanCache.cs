using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.Marquee;

/// <summary>描画計画を 1 フレーム 1 回だけ解決するための保持。</summary>
public sealed partial class MarqueePresenter
{
    /// <summary>直近に解決した描画計画（未解決は <see langword="null"/>）。</summary>
    private MarqueeDrawPlan? _cachedDrawPlan;

    /// <summary>直近に解決した描画計画の基準サイズ（DIP）。</summary>
    private EsSize _cachedDrawPlanSize;

    /// <summary>直近に解決したときポインターが描画領域の上にあったかどうか。</summary>
    private bool _cachedDrawPlanPointerOver;

    /// <summary>描画計画を解決し、同じ入力では前回の結果を返す（1 フレーム 1 回の解決）。</summary>
    /// <param name="clientSize">描画領域のサイズ（DIP）。</param>
    /// <param name="measureText">テキストの実寸を測る関数。 null 不可。</param>
    /// <param name="isPointerOver">ポインターが描画領域の上にあるかどうか（省略時は true）。</param>
    /// <param name="transform">解決した計画を差し替える関数。 <see langword="null"/> の場合は差し替えない。</param>
    /// <returns>描画計画（差し替え後）。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="measureText"/> が null の場合。</exception>
    /// <remarks>
    /// <b>図形の描画とラベルの配置が同じ計画を使う</b>: サイズとポインターの内外が同じ間は前回の結果を返し、
    /// 選択矩形・装飾・ラベル文言の解決と確保を 1 フレームで重複させない。<br/>
    /// ポインターの内外も判定に含める（座標ラベルは領域の外にある間は描かないため、出入りで計画が変わる）。
    /// それ以外の入力（選択・設定・外観・差し替え関数）を変えたときは <see cref="InvalidateDrawPlan"/> で破棄する。
    /// </remarks>
    public MarqueeDrawPlan ResolveDrawPlanCached(
        EsSize clientSize,
        Func<string, double, EsSize> measureText,
        bool isPointerOver = true,
        Func<MarqueeDrawPlan, MarqueeDrawPlan>? transform = null)
    {
        ArgumentNullException.ThrowIfNull(measureText);

        if (_cachedDrawPlan is not { } cached
            || !_cachedDrawPlanSize.Equals(clientSize)
            || _cachedDrawPlanPointerOver != isPointerOver)
        {
            cached = ResolveDrawPlan(clientSize, measureText, isPointerOver);
            cached = transform?.Invoke(cached) ?? cached;
            _cachedDrawPlan = cached;
            _cachedDrawPlanSize = clientSize;
            _cachedDrawPlanPointerOver = isPointerOver;
        }

        return cached;
    }

    /// <summary>保持している描画計画を破棄する（次の解決で最新の状態を反映する）。</summary>
    public void InvalidateDrawPlan() => _cachedDrawPlan = null;
}
