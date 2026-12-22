using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.ZoomView;

/// <summary>ホイール入力をどの操作（ズーム / パン）へ割り当てるかを表す値。</summary>
/// <param name="Action">ズームまたはパンの操作。</param>
/// <param name="Direction">ズーム方向。パンの場合は参照しない。</param>
/// <param name="PanAxis">パン軸。ズームの場合は参照しない。</param>
/// <remarks>
/// 「Ctrl 併用 = ズーム / それ以外 = パン」という解釈を単一所有する<br/>
/// （UI ごとに論理式を書くと、片方だけ Shift の扱いや回転量の向きがずれる）。<br/>
/// 回転量 → 移動量の換算と適用は <see cref="ZoomViewSession.ZoomByWheel"/> / <see cref="ZoomViewSession.PanByWheel"/> が担う。
/// </remarks>
public readonly record struct ZoomWheelIntent(
    ZoomWheelAction Action,
    ZoomDirection Direction,
    EsAxis PanAxis)
{
    /// <summary>修飾キーと回転量からホイールの操作を決める。</summary>
    /// <param name="modifiers">ホイール操作に併用された修飾キー。</param>
    /// <param name="deltaY">縦方向の回転量（正 = 前方向 = 拡大）。</param>
    /// <returns>割り当てる操作。</returns>
    /// <remarks>
    /// Ctrl 併用はズーム（回転量の符号で向きを決める）、それ以外はパン（Shift 併用は横方向）とする。<br/>
    /// ズームの中心は呼び出し側がポインタ位置を渡して決める（位置の決め方は UI の入力経路に属する）。
    /// </remarks>
    public static ZoomWheelIntent Resolve(ZoomWheelModifiers modifiers, double deltaY)
        => (modifiers & ZoomWheelModifiers.Control) != 0
            ? new ZoomWheelIntent(
                ZoomWheelAction.Zoom,
                deltaY > 0 ? ZoomDirection.In : ZoomDirection.Out,
                EsAxis.Y)
            : new ZoomWheelIntent(
                ZoomWheelAction.Pan,
                ZoomDirection.Out,
                (modifiers & ZoomWheelModifiers.Shift) != 0 ? EsAxis.X : EsAxis.Y);
}
