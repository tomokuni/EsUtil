using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.Loupe;

/// <summary>描画計画を 1 フレーム 1 回だけ解決するための保持。</summary>
public sealed partial class LoupePresenter
{
    /// <summary>直近に解決した描画計画（未解決は <see langword="null"/>）。</summary>
    private LoupeDrawPlan? _cachedDrawPlan;

    /// <summary>直近に解決した描画計画の基準（表示サイズ（DIP））。</summary>
    private double _cachedDrawPlanSize;

    /// <summary>直近に解決した描画計画の基準（スケーリング係数）。</summary>
    private double _cachedDrawPlanScaling;

    /// <summary>描画計画を解決し、同じ入力では前回の結果を返す（1 フレーム 1 回の解決）。</summary>
    /// <param name="clientSize">ルーペの一辺の表示サイズ（DIP）。</param>
    /// <param name="measureText">テキストの実寸を測る関数。 null 不可。</param>
    /// <param name="transform">解決した計画を差し替える関数。 <see langword="null"/> の場合は差し替えない。</param>
    /// <returns>描画計画（差し替え後）。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="measureText"/> が null の場合。</exception>
    /// <remarks>
    /// <b>配置と描画の両経路が同じ計画を使う</b>: 表示サイズとスケーリング係数が同じ間は前回の結果を返し、
    /// 十字線・枠線の矩形とラベルの実寸測定をやり直さない（解決のたびにやり直さない）。<br/>
    /// それ以外の入力（拡大中心・設定・外観・差し替え関数）を変えたときは <see cref="InvalidateDrawPlan"/> で破棄する。
    /// </remarks>
    public LoupeDrawPlan ResolveDrawPlanCached(
        double clientSize,
        Func<string, double, EsSize> measureText,
        Func<LoupeDrawPlan, LoupeDrawPlan>? transform = null)
    {
        ArgumentNullException.ThrowIfNull(measureText);

        var scaling = ClientToPixelScaling;
        if (_cachedDrawPlan is not { } cached
            || _cachedDrawPlanSize != clientSize
            || _cachedDrawPlanScaling != scaling)
        {
            cached = ResolveDrawPlan(clientSize, measureText);
            cached = transform?.Invoke(cached) ?? cached;
            _cachedDrawPlan = cached;
            _cachedDrawPlanSize = clientSize;
            _cachedDrawPlanScaling = scaling;
        }

        return cached;
    }

    /// <summary>保持している描画計画を破棄する（次の解決で最新の状態を反映する）。</summary>
    public void InvalidateDrawPlan() => _cachedDrawPlan = null;
}
