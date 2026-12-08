using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Platform.Core.Native;

/// <summary>ポインターを指定した画面の範囲へ閉じ込める（選択中に別のモニターへ出ないようにする）。</summary>
/// <remarks>
/// <b>選択中の誤操作を防ぐ</b>: マルチモニターでは、選択のドラッグ中にポインターが別のモニターへ出ると、
/// 枠がそこで止まったように見えたり、離した位置のクリックが背後のアプリへ届いたりする（PowerToys の
/// <c>CursorClipper</c> と同じ対策）。<br/>
/// <b>戻り値の破棄で解除する</b>: <see cref="Clip"/> が返す <see cref="IDisposable"/> を破棄すると、
/// 閉じ込める前の状態へ戻す（例外経路でも <c>using</c> で確実に戻せる）。<br/>
/// <b>失敗は例外にしない</b>: 閉じ込められない環境（リモート セッション等）でも選択は続けられる。
/// </remarks>
public interface ICursorClipper
{
    /// <summary>ポインターを指定した画面の範囲へ閉じ込める。</summary>
    /// <param name="screenRect">閉じ込める範囲（画面物理座標）。 大きさが無い場合は何もしない。</param>
    /// <returns>破棄すると閉じ込めを解除するスコープ。</returns>
    IDisposable Clip(EsRectInt screenRect);
}