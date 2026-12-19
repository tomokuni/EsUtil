using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.Annotation.Core.Interaction;

/// <summary>注釈の選択枠（Marquee）の選択状態を操作する窓口。</summary>
/// <remarks>
/// <b>UI が実装する</b>: 選択枠は別機能（Marquee）の提示層が担うため、注釈のコアは Marquee の型を参照せず
/// 本窓口越しに選択枠を操作する（実装は UI 層に置く）。
/// </remarks>
public interface IAnnotationMarqueePort
{
    /// <summary>選択枠の選択を解除する。</summary>
    void ClearSelection();

    /// <summary>選択枠の選択矩形を設定する。</summary>
    /// <param name="rect">選択矩形（元画像ピクセル）。</param>
    void SetSelection(EsRect rect);
}
