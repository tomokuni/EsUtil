using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Native;
using EsUtil.Platform.Core.Native.Win;

namespace EsUtil.Feature.SelectionOverlay.Core.Internal;

/// <summary>ポインタを動かさず隠さないカーソル サービス（OS のカーソル状態を変えない）。</summary>
/// <remarks>
/// <b>ポインタを隠してはいけない</b>: 隠すと入力位置を見失い、ウィンドウを切り替えるまで戻らないことがある。<br/>
/// Win32 の <c>ShowCursor</c> は表示カウンタを増減するだけで、対応が崩れると復元できない。<br/>
/// <b>ポインタを動かしてもいけない</b>: nudge のたびに実カーソルを動かすと、ポインタが少しずつ動く。<br/>
/// 位置の取得だけを元の実装へ委ね、<b>移動と表示の切替は行わない</b>。 これにより、内包するマーキーを変更せずに
/// 「カーソル状態を変えない」規則を複合コントロールへ適用できる。
/// </remarks>
internal sealed class SelectionOverlayCursorService(ICursorService? inner = null) : ICursorService
{
    /// <summary>位置の取得を委ねる実装。</summary>
    private readonly ICursorService _inner = inner ?? new WinCursorService();

    /// <inheritdoc/>
    public bool TryGetCursorScreenPoint(out EsPointInt point)
        => _inner.TryGetCursorScreenPoint(out point);

    /// <summary>位置の取得は委ね、移動と表示の切替は行わない。</summary>
    /// <param name="point">移動先（無視する）。</param>
    /// <returns>常に <see langword="false"/>（移動していない）。</returns>
    public bool TrySetCursorScreenPoint(EsPointInt point)
    {
        _ = point;
        return false;
    }

    /// <summary>表示の切替を行わない（ポインタは常に表示したままにする）。</summary>
    /// <param name="show">要求された表示状態（無視する）。</param>
    public void ShowCursor(bool show) => _ = show;
}
