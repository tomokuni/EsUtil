using EsUtil.Feature.AreaSelector;
using EsUtil.Feature.CropView.Core.Internal;
using EsUtil.Feature.Marquee;

namespace EsUtil.Feature.CropView;

/// <summary>CropView 複合コントロールが内包する領域選択コントロールへ適用する値（設定から解決した結果）。</summary>
/// <param name="AreaSelector">領域選択コントロールの設定（<see cref="CropViewOptions.ShowLoupe"/> を解決済み）。</param>
/// <param name="AreaSelectorMode">領域選択コントロールの動作モード（常に <see cref="AreaSelectorMode.Select"/>）。</param>
/// <param name="IsAreaSelectorVisible">領域選択コントロールを表示するかどうか（選択矩形を使うときのみ true）。</param>
/// <param name="IsAreaSelectorHitTestVisible">領域選択コントロールが入力を受け取るかどうか（選択矩形を使うときのみ true）。</param>
/// <param name="IsLoupeEnabled">ルーペを表示してよい設定かどうか（選択矩形を使い、かつ <see cref="CropViewOptions.ShowLoupe"/> が true）。</param>
/// <remarks>
/// <b>なぜ本層が持つか</b>: 「設定から子コントロールの値を決める」手順は UI フレームワークに依存しないが、<br/>
/// 結果を代入するには子コントロール（UI 固有型）が必要なため、UI 層には代入だけを残す。<br/>
/// 本型が値の決定を単一所有することで、片方の UI だけ分配規則が変わる余地をなくす。<br/>
/// <br/>
/// <b>選択矩形の設定・外観・ルーペの設定は <see cref="AreaSelectorOptions"/> が単一所有する</b>ため、<br/>
/// 本型は <see cref="CropViewState"/> と <see cref="AreaSelectorCore.ResolveChildValues"/> の解決結果を再利用し、<br/>
/// CropView 固有の表示スイッチ（<see cref="CropViewOptions.IsSelectionEnabled"/> / <see cref="CropViewOptions.ShowLoupe"/>）だけを合成する。<br/>
/// <br/>
/// <b>値の型は UI 非依存</b>（コアの設定型のみ）であり、UI 層はそのまま子コントロールへ代入する。
/// </remarks>
public readonly record struct CropViewChildValues(
    AreaSelectorOptions AreaSelector,
    AreaSelectorMode AreaSelectorMode,
    bool IsAreaSelectorVisible,
    bool IsAreaSelectorHitTestVisible,
    bool IsLoupeEnabled)
{
    /// <summary>設定から内包する領域選択コントロールへ適用する値を解決する。</summary>
    /// <param name="options">設定の単一値。 null 不可。</param>
    /// <param name="marqueeAppearance">選択矩形の外観（ホストが与えた現在値）。 null 不可。</param>
    /// <returns>内包コントロールへ適用する値。</returns>
    /// <remarks>
    /// 1. 設定から表示可否を解決する（判断はコアの <c>CropViewState</c> が単一所有する）。<br/>
    /// 2. 領域選択コントロールの設定は <see cref="AreaSelectorOptions"/> を写し、<c>ShowLoupe</c> だけを有効可否へ合わせる。<br/>
    /// 3. 領域選択コントロールのモードは常に <see cref="AreaSelectorMode.Select"/> とし、<br/>
    ///    選択矩形を使わない場合は可視性と入力の可否で無効にする（ズームビューが入力を受け取る）。<br/>
    /// 4. 領域選択コントロールの子コントロールへの値（ハンドルの表示可否など）は<br/>
    ///    領域選択コントロール自身が <see cref="AreaSelectorCore.ResolveChildValues"/> で解決する。<br/>
    /// 5. ルーペの設定は <c>ShowLoupe</c> に関わらず適用する（再表示時に設定を維持する）。
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> または <paramref name="marqueeAppearance"/> が null の場合。</exception>
    public static CropViewChildValues Resolve(CropViewOptions options, MarqueeAppearance marqueeAppearance)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(marqueeAppearance);

        var state = CropViewState.Resolve(options);
        var areaSelectorOptions = options.AreaSelector with { ShowLoupe = state.IsLoupeEnabled };

        // 領域選択コントロールの値解決を単一の入口として通し、CropView 固有の可視性だけを合成する
        var selectorValues = AreaSelectorCore.ResolveChildValues(
            areaSelectorOptions, AreaSelectorMode.Select, marqueeAppearance);

        return new CropViewChildValues(
            areaSelectorOptions,
            AreaSelectorMode.Select,
            state.UsesSelection,
            selectorValues.IsHitTestVisible && state.UsesSelection,
            state.IsLoupeEnabled);
    }
}