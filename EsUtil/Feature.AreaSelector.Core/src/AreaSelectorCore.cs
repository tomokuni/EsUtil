using EsUtil.Feature.Marquee;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Feature.AreaSelector.Core.Internal;
using EsUtil.Feature.AreaSelector.Presenter.Drawing;

namespace EsUtil.Feature.AreaSelector;

/// <summary>領域選択の複合コントロールへ適用する値と付加ラベルの計画を解決するファサード。</summary>
/// <remarks>
/// <b>補助型を隠さない</b>: 設定・モード・外観は利用側が保持し、本ファサードはそれらを内包コントロールへ適用する値と
/// ラベル配置へ解決するだけである。
/// </remarks>
public static class AreaSelectorCore
{
    /// <summary>設定とモードから内包コントロールへ適用する値を解決する。</summary>
    /// <param name="options">設定の単一値。</param>
    /// <param name="mode">動作モード。</param>
    /// <param name="marqueeAppearance">選択矩形の外観。</param>
    /// <returns>内包コントロールへ適用する値。</returns>
    public static AreaSelectorChildValues ResolveChildValues(
        AreaSelectorOptions options,
        AreaSelectorMode mode,
        MarqueeAppearance marqueeAppearance)
        => AreaSelectorChildValues.Resolve(options, mode, marqueeAppearance);

    /// <summary>選択矩形を使うモードかどうかを判定する。</summary>
    /// <param name="options">設定の単一値。</param>
    /// <param name="mode">動作モード。</param>
    /// <returns>選択矩形を使うモードの場合は true。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> が null の場合。</exception>
    public static bool ShouldUseSelection(AreaSelectorOptions options, AreaSelectorMode mode)
        => AreaSelectorState.Resolve(mode, options).UsesSelection;

    /// <summary>プログラムから選択矩形を設定できるか判定する。</summary>
    /// <param name="options">設定の単一値。</param>
    /// <param name="mode">動作モード。</param>
    /// <param name="rect">設定する選択矩形（対象座標）。</param>
    /// <returns>モードと矩形の寸法が成立する場合は true。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> が null の場合。</exception>
    public static bool CanSetSelection(AreaSelectorOptions options, AreaSelectorMode mode, EsRect rect)
        => ShouldUseSelection(options, mode) && AreaSelectorUsability.IsUsable(rect.Width, rect.Height);

    /// <summary>ルーペ画像上に選択矩形の破線を描くか判定する。</summary>
    /// <param name="options">設定の単一値。</param>
    /// <param name="mode">動作モード。</param>
    /// <param name="hasSelection">選択矩形があるかどうか。</param>
    /// <returns>モードと選択の有無が成立する場合は true。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> が null の場合。</exception>
    public static bool ShouldDrawSelectionOverlay(
        AreaSelectorOptions options,
        AreaSelectorMode mode,
        bool hasSelection)
        => AreaSelectorState.Resolve(mode, options).ShouldDrawSelectionOverlay(hasSelection);

    /// <summary>ルーペを表示するか判定する。</summary>
    /// <param name="options">設定の単一値。</param>
    /// <param name="mode">動作モード。</param>
    /// <param name="hasSource">拡大元画像が設定されているかどうか。</param>
    /// <param name="hasCenter">ルーペの中心が設定されているかどうか。</param>
    /// <returns>表示する場合は true。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> が null の場合。</exception>
    public static bool IsLoupeVisible(
        AreaSelectorOptions options,
        AreaSelectorMode mode,
        bool hasSource,
        bool hasCenter)
        => AreaSelectorState.Resolve(mode, options).IsLoupeVisible(hasSource, hasCenter);

    /// <summary>カーソル位置の座標ラベルを表示するか判定する。</summary>
    /// <param name="showLabel">ホストが表示を要求しているかどうか。</param>
    /// <param name="isLoupeVisible">ルーペを表示しているかどうか。</param>
    /// <returns>表示する場合は true。</returns>
    public static bool ShouldShowCursorCoordLabel(bool showLabel, bool isLoupeVisible)
        => AreaSelectorState.ShouldShowCursorCoordLabel(showLabel, isLoupeVisible);

    /// <summary>付加情報ラベルの配置指示を解決する。</summary>
    /// <param name="plan">選択矩形コントロールの描画計画。</param>
    /// <param name="labels">付加情報ラベルの外観。</param>
    /// <param name="appearance">選択矩形コントロールの外観。</param>
    /// <param name="operationText">操作ラベルの文言。</param>
    /// <param name="infoText">情報ラベルの文言。</param>
    /// <param name="measureText">テキストの実寸を測る関数。</param>
    /// <returns>操作ラベルと情報ラベルの配置指示。</returns>
    public static IReadOnlyList<MarqueeLabelPlacement> ResolveLabelPlacements(
        in MarqueeDrawPlan plan,
        AreaSelectorLabelOptions labels,
        MarqueeAppearance appearance,
        string? operationText,
        string? infoText,
        Func<string, double, EsSize> measureText)
        => AreaSelectorLabelRenderer.Resolve(
            in plan,
            labels,
            appearance,
            operationText,
            infoText,
            measureText);

    /// <summary>付加情報ラベル 1 行の配置指示を解決する。</summary>
    /// <param name="anchor">ラベルの基準点。</param>
    /// <param name="text">ラベルの文言。</param>
    /// <param name="fontSize">フォントサイズ。</param>
    /// <param name="textColor">文字色。</param>
    /// <param name="backgroundColor">背景色。</param>
    /// <param name="padding">内側余白。</param>
    /// <param name="measureText">テキストの実寸を測る関数。</param>
    /// <returns>ラベルの配置指示。</returns>
    public static MarqueeLabelPlacement ResolveHostLabel(
        EsPoint anchor,
        string text,
        double fontSize,
        System.Drawing.Color textColor,
        System.Drawing.Color backgroundColor,
        double padding,
        Func<string, double, EsSize> measureText)
        => MarqueeHostLabelRenderer.Resolve(
            anchor,
            text,
            fontSize,
            textColor,
            backgroundColor,
            padding,
            measureText);
}
