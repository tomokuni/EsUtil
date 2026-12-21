using EsUtil.Feature.Loupe;
using EsUtil.Feature.Marquee;
using EsUtil.Feature.SelectionOverlay;
using EsUtil.Feature.CropView.Core.Internal;

namespace EsUtil.Feature.CropView;

/// <summary>CropView 複合コントロールが内包コントロールへ適用する値（設定とモードから解決した結果）。</summary>
/// <param name="Marquee">選択矩形コントロールの設定。</param>
/// <param name="MarqueeAppearance">選択矩形の外観（選択矩形を使うかどうかの表示可否を反映済み）。</param>
/// <param name="Loupe">ルーペの設定。</param>
/// <param name="LoupeOffset">ルーペのカーソル中心からの右下オフセット（DIP）。</param>
/// <param name="IsMarqueeVisible">選択矩形コントロールを表示するかどうか（選択矩形を使うときのみ true）。</param>
/// <param name="IsMarqueeHitTestVisible">選択矩形コントロールが入力を受け取るかどうか（選択矩形を使うときのみ true）。</param>
/// <param name="IsLoupeEnabled">ルーペを表示してよい設定かどうか（選択矩形を使い、かつ <see cref="CropViewOptions.ShowLoupe"/> が true）。</param>
/// <remarks>
/// <b>なぜ本層が持つか</b>: 「設定とモードから子コントロールの値を決める」手順は UI フレームワークに依存しないが、<br/>
/// 結果を代入するには子コントロール（UI 固有型）が必要なため、UI 層には代入だけを残す。<br/>
/// 本型が値の決定を単一所有することで、片方の UI だけ分配規則が変わる余地をなくす。<br/>
/// <br/>
/// <b>選択矩形の設定・外観・ルーペの設定は <see cref="SelectionOverlayOptions"/> が単一所有する</b>ため、<br/>
/// 本型は <see cref="SelectionOverlayChildValues"/> の解決結果を再利用し、CropView 固有の表示スイッチだけを合成する。<br/>
/// <br/>
/// <b>値の型は UI 非依存</b>（コアの設定型のみ）であり、UI 層はそのまま子コントロールへ代入する。
/// </remarks>
public readonly record struct CropViewChildValues(
    MarqueeOptions Marquee,
    MarqueeAppearance MarqueeAppearance,
    LoupeOptions Loupe,
    double LoupeOffset,
    bool IsMarqueeVisible,
    bool IsMarqueeHitTestVisible,
    bool IsLoupeEnabled)
{
    /// <summary>設定とモードから内包コントロールへ適用する値を解決する。</summary>
    /// <param name="options">設定の単一値。 null 不可。</param>
    /// <param name="mode">動作モード。</param>
    /// <param name="marqueeAppearance">選択矩形の外観（ホストが与えた現在値。 表示可否だけを上書きする）。 null 不可。</param>
    /// <returns>内包コントロールへ適用する値。</returns>
    /// <remarks>
    /// 1. モードと設定から表示可否を解決する（判断はコアの <c>CropViewState</c> が単一所有する）。<br/>
    /// 2. 選択矩形とルーペの設定・外観は <see cref="SelectionOverlayChildValues.Resolve"/> へ委譲する。<br/>
    /// 3. 選択矩形を使わない場合は選択矩形を非表示・入力不可にする（ズームビューが入力を受け取る）。<br/>
    /// 4. ルーペの設定は <c>ShowLoupe</c> に関わらず適用する（再表示時に設定を維持する）。
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> または <paramref name="marqueeAppearance"/> が null の場合。</exception>
    public static CropViewChildValues Resolve(
        CropViewOptions options, CropViewMode mode, MarqueeAppearance marqueeAppearance)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(marqueeAppearance);

        var state = CropViewState.Resolve(mode, options);

        // 選択矩形を使うときはモードに対応する領域選択モードを選び、使わないときはハイライトのみの扱い（入力なし）にする
        var selectionMode = state.UsesSelection
            ? (mode == CropViewMode.Crop ? SelectionOverlayMode.Crop : SelectionOverlayMode.AreaSelect)
            : SelectionOverlayMode.ScreenSelect;
        var overlayValues = SelectionOverlayChildValues.Resolve(options.Overlay, selectionMode, marqueeAppearance);

        return new CropViewChildValues(
            overlayValues.Marquee,
            overlayValues.MarqueeAppearance with { ShowHandles = state.UsesSelection },
            overlayValues.Loupe,
            overlayValues.LoupeOffset,
            state.UsesSelection,
            state.UsesSelection,
            state.IsLoupeEnabled);
    }
}
