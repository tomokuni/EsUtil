using EsUtil.Feature.SelectionOverlay;
using EsUtil.Feature.ZoomView;

namespace EsUtil.Feature.CropView;

/// <summary>CropView 複合コントロール（ズームビュー + 選択矩形 + ルーペ）の設定を 1 つにまとめた不変の値。</summary>
/// <remarks>
/// 内包するコントロールの設定（選択矩形・ルーペ・ラベル・破線の色・ルーペのオフセット・ズームの遷移設定）と、<br/>
/// 本コントロール固有の表示スイッチ（選択矩形を使うかどうか・ルーペを表示するかどうか）をまとめて所有する。<br/>
/// UI 層は本値を 1 プロパティとして公開するだけであり、既定値・項目の対応・子コントロールへの分配規則を持たない<br/>
/// （値の設定経路（オブジェクト初期化子・<c>with</c> 式・逆シリアル化）によらず同じ結果になる）。<br/>
/// <b>実行時状態</b>（選択矩形・ルーペ中心・表示中の画像）と<b>環境値</b>（DPI スケーリング）は本値に含めない。
/// </remarks>
public sealed record CropViewOptions
{
    /// <summary>既定の設定を取得する。</summary>
    /// <value>選択矩形とルーペを使い、各内包コントロールの既定値を使う設定。</value>
    /// <remarks>既定値は各コア層の型が単一所有する（UI 層・ホストに既定値の写しを置かない）。</remarks>
    public static CropViewOptions Default { get; } = new();

    /// <summary>選択矩形・ルーペ・ラベル・破線の設定を取得する。</summary>
    /// <value>領域選択の複合コントロールの設定。 既定は <see cref="SelectionOverlayOptions.Default"/>。</value>
    /// <remarks>
    /// 選択矩形とルーペの設定は <see cref="SelectionOverlayOptions"/> がまとめて所有するため、本値はそれを再利用する。<br/>
    /// 選択矩形の設定は <c>Overlay.Marquee</c>、ルーペの設定は <c>Overlay.Loupe</c> で部分変更できる。
    /// </remarks>
    public SelectionOverlayOptions Overlay { get; init; } = SelectionOverlayOptions.Default;

    /// <summary>ズームビューの遷移設定を取得する。</summary>
    /// <value>ズーム範囲・ホイール倍率・段階ズームのレベル集合。 既定は <see cref="ZoomOptions.Default"/>。</value>
    /// <remarks>変更すると内包するズームビューへ適用される。</remarks>
    public ZoomOptions Zoom { get; init; } = ZoomOptions.Default;

    /// <summary>選択矩形（とルーペ）を使うかどうかを取得する。</summary>
    /// <value>true（既定）の場合は選択矩形を使う。 false の場合は画像表示のみ（ズームビュー）として動作する。</value>
    /// <remarks>
    /// false の間は内包する選択矩形を隠して入力を受け取らない（ズームビューがポインター・ホイールを直接受け取る）。<br/>
    /// 選択矩形の状態は保持され、true へ戻すと再表示される。
    /// </remarks>
    public bool IsSelectionEnabled { get; init; } = true;

    /// <summary>ルーペを表示するかどうかを取得する。</summary>
    /// <value>true（既定）の場合は選択矩形を使うモードでルーペを表示する。 false の場合は表示しない。</value>
    /// <remarks>選択矩形を使わない間（<see cref="IsSelectionEnabled"/> が false・<see cref="CropViewMode.None"/>）は、本値によらず表示しない。</remarks>
    public bool ShowLoupe { get; init; } = true;
}
