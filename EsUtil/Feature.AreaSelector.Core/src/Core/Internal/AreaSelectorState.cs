namespace EsUtil.Feature.AreaSelector.Core.Internal;

/// <summary>動作モードと設定（<see cref="AreaSelectorMode"/> / <see cref="AreaSelectorOptions"/>）から導出される内包コントロールの状態。</summary>
/// <param name="UsesSelection">選択矩形・選択矩形の破線を使用するモードかどうか（<see cref="AreaSelectorMode.Select"/>）。</param>
/// <param name="IsLoupeEnabled">ルーペを表示してよい設定かどうか（選択矩形を使い、かつ <see cref="AreaSelectorOptions.ShowLoupe"/> が true）。</param>
/// <remarks>
/// <b>モードと設定から状態への対応を単一所有する</b>。 UI 層は本値の各メンバーを内包コントロールへ代入するだけで、<br/>
/// モードごとの可否を自前で判定しない（4 つの UI の挙動が構造的に一致する）。 生成は <see cref="Resolve"/> から行う<br/>
/// （既定値 <c>default</c> は「選択矩形を使わない」になるため、既定値のまま使わない）。<br/>
/// 描画モードや文言は本値に含めない（描画の内容は装飾コアが、文言はホストが与える）。
/// </remarks>
internal readonly record struct AreaSelectorState(bool UsesSelection, bool IsLoupeEnabled)
{
    /// <summary>モードと設定に対応する内包コントロールの状態を求める。</summary>
    /// <param name="mode">動作モード。</param>
    /// <param name="options">設定。 null 不可。</param>
    /// <returns>選択矩形・ルーペ・破線・カーソル座標ラベルの可否。</returns>
    /// <remarks>
    /// <see cref="AreaSelectorMode.Select"/> は選択矩形・選択矩形の破線と全面暗転を有効にする。<br/>
    /// ルーペは選択矩形を使うときに限り、<see cref="AreaSelectorOptions.ShowLoupe"/> が true なら表示してよい。<br/>
    /// <see cref="AreaSelectorMode.Highlight"/> はハイライト表示のみのため、選択矩形・ルーペのいずれも無効にする。
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> が null の場合。</exception>
    public static AreaSelectorState Resolve(AreaSelectorMode mode, AreaSelectorOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var usesSelection = mode == AreaSelectorMode.Select;
        return new AreaSelectorState(usesSelection, usesSelection && options.ShowLoupe);
    }

    /// <summary>ルーペ画像上へ選択矩形の破線オーバーレイを描画するかどうかを取得する。</summary>
    /// <value>選択矩形を使うモードでは true。</value>
    public bool ShowSelectionOverlay => UsesSelection;

    /// <summary>ルーペ画像上の選択矩形の破線を描くかどうかを判定する。</summary>
    /// <param name="hasSelection">選択矩形があるかどうか。</param>
    /// <returns>描く場合は true。</returns>
    /// <remarks>
    /// 「モードが破線を許し、かつ選択矩形がある」という合成判断を単一所有する<br/>
    /// （UI ごとに論理式を書くと、片方だけ否定形で書かれて条件の順序や抜けがずれる）。
    /// </remarks>
    public bool ShouldDrawSelectionOverlay(bool hasSelection) => ShowSelectionOverlay && hasSelection;

    /// <summary>ルーペを表示するかどうかを判定する。</summary>
    /// <param name="hasSource">拡大元画像が設定されているかどうか。</param>
    /// <param name="hasCenter">ルーペ中心（拡大中心）が設定されているかどうか。</param>
    /// <returns>表示する場合は true。</returns>
    /// <remarks>
    /// 拡大元画像が未設定の間は表示しない（未設定の下地を見せない）。<br/>
    /// 拡大中心が未設定の間も表示しない（配置先が決まる前に要素を出さない。 表示位置は中心から計算する）。<br/>
    /// 選択矩形を使わないモードまたは <see cref="AreaSelectorOptions.ShowLoupe"/> が false の場合も表示しない。
    /// </remarks>
    public bool IsLoupeVisible(bool hasSource, bool hasCenter) => IsLoupeEnabled && hasSource && hasCenter;

    /// <summary>カーソル位置の座標ラベルを表示するかどうかを判定する。</summary>
    /// <param name="showLabel">設定でカーソル位置の座標ラベルが有効かどうか。</param>
    /// <param name="isLoupeVisible">ルーペを表示しているかどうか。</param>
    /// <returns>表示する場合は true。</returns>
    /// <remarks>
    /// <b>ルーペ表示中はカーソル位置の座標ラベルを出さない</b>: ルーペは中心座標ラベルを自分の左上へ出すため、
    /// 同じ座標が 2 か所に重なって読めなくなる（実測 2026-11-21）。 ルーペはカーソルの右下へ置かれるため、
    /// カーソル横のラベルは必ずルーペの左上へ重なる。
    /// </remarks>
    public static bool ShouldShowCursorCoordLabel(bool showLabel, bool isLoupeVisible)
        => showLabel && !isLoupeVisible;
}