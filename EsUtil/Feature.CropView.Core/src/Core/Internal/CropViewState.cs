namespace EsUtil.Feature.CropView.Core.Internal;

/// <summary>動作モードと設定（<see cref="CropViewMode"/> / <see cref="CropViewOptions"/>）から導出される状態。</summary>
/// <param name="UsesSelection">選択矩形（とルーペを表示してよい状態）を使うかどうか。</param>
/// <param name="IsLoupeEnabled">ルーペを表示してよい設定かどうか（選択矩形を使い、かつ <see cref="CropViewOptions.ShowLoupe"/> が true）。</param>
/// <remarks>
/// <b>モードと設定から状態への対応を単一所有する</b>。 UI 層は本値の各メンバーを内包コントロールへ代入するだけで、<br/>
/// モードごとの可否を自前で判定しない（4 つの UI の挙動が構造的に一致する）。 生成は <see cref="Resolve"/> から行う<br/>
/// （既定値 <c>default</c> は「選択矩形を使わない」になるため、既定値のまま使わない）。
/// </remarks>
internal readonly record struct CropViewState(bool UsesSelection, bool IsLoupeEnabled)
{
    /// <summary>モードと設定に対応する状態を求める。</summary>
    /// <param name="mode">動作モード。</param>
    /// <param name="options">設定。 null 不可。</param>
    /// <returns>選択矩形・ルーペ・破線・カーソル座標ラベルの可否。</returns>
    /// <remarks>
    /// 選択矩形を使うのは、設定で選択が有効であり、かつモードが Crop / AreaSelect のときである。<br/>
    /// モードが None または選択が無効な場合は、画像表示のみ（ズームビュー）として動作する。<br/>
    /// ルーペは選択矩形を使うときに限り、<see cref="CropViewOptions.ShowLoupe"/> が true なら表示してよい。
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> が null の場合。</exception>
    public static CropViewState Resolve(CropViewMode mode, CropViewOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var usesSelection = options.IsSelectionEnabled && mode is CropViewMode.Crop or CropViewMode.AreaSelect;
        return new CropViewState(usesSelection, usesSelection && options.ShowLoupe);
    }

    /// <summary>ルーペ画像上へ選択矩形の破線オーバーレイを描画するかどうかを取得する。</summary>
    /// <value>選択矩形を使うときは true。</value>
    public bool ShowSelectionOverlay => UsesSelection;

    /// <summary>ルーペ画像上の選択矩形の破線を描くかどうかを判定する。</summary>
    /// <param name="hasSelection">選択矩形があるかどうか。</param>
    /// <returns>描く場合は true。</returns>
    /// <remarks>「選択矩形を使い、かつ選択矩形がある」という合成判断を単一所有する。</remarks>
    public bool ShouldDrawSelectionOverlay(bool hasSelection) => ShowSelectionOverlay && hasSelection;

    /// <summary>ルーペを表示するかどうかを判定する。</summary>
    /// <param name="hasSource">拡大元画像が設定されているかどうか。</param>
    /// <param name="hasCenter">ルーペ中心（拡大中心）が設定されているかどうか。</param>
    /// <returns>表示する場合は true。</returns>
    /// <remarks>
    /// 選択矩形を使わない間（画像表示のみ）は、画像と中心が設定されていても表示しない。<br/>
    /// <see cref="CropViewOptions.ShowLoupe"/> が false の場合も表示しない。<br/>
    /// 拡大元画像が未設定の間は表示しない（未設定の下地を見せない）。<br/>
    /// 拡大中心が未設定の間も表示しない（配置先が決まる前に要素を出さない）。
    /// </remarks>
    public bool IsLoupeVisible(bool hasSource, bool hasCenter) => IsLoupeEnabled && hasSource && hasCenter;

    /// <summary>カーソル位置の座標ラベルを表示するかどうかを判定する。</summary>
    /// <param name="showLabel">設定でカーソル位置の座標ラベルが有効かどうか。</param>
    /// <param name="isLoupeVisible">ルーペを表示しているかどうか。</param>
    /// <returns>表示する場合は true。</returns>
    /// <remarks>
    /// <b>ルーペ表示中はカーソル位置の座標ラベルを出さない</b>: ルーペは中心座標ラベルを自分の左上へ出すため、<br/>
    /// 同じ座標が 2 か所に重なって読めなくなる（SelectionOverlay と同じ規則）。
    /// </remarks>
    public static bool ShouldShowCursorCoordLabel(bool showLabel, bool isLoupeVisible)
        => showLabel && !isLoupeVisible;
}
