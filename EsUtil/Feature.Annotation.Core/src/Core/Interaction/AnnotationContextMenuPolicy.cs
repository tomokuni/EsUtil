using EsUtil.Feature.Annotation.Core.Geometry;
using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.Annotation.Core.Interaction;

/// <summary>右クリックで起こす操作を決める（単一所有）。</summary>
/// <remarks>
/// <b>注釈の上なら外観の編集、注釈の外なら追加メニュー</b>である。 追加できるのは画像の内側だけである。<br/>
/// <b>判断を UI ごとに書き写さない</b>: UI は位置を渡し、返された操作と選択する識別子だけを使う。
/// </remarks>
public static class AnnotationContextMenuPolicy
{
    /// <summary>右クリックした位置で起こす操作と、その対象の注釈を取得する。</summary>
    /// <param name="document">対象の文書。 null 不可。</param>
    /// <param name="sourcePoint">右クリックした位置（元画像ピクセル）。</param>
    /// <returns>起こす操作と対象の注釈。 注釈の外かつ画像の外の場合は <see cref="AnnotationContextMenuTarget.None"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="document"/> が null の場合。</exception>
    public static AnnotationContextMenuTarget Resolve(AnnotationDocument document, EsPoint sourcePoint)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (AnnotationHitTest.HitTest(document, sourcePoint) is { } hit)
        {
            return new AnnotationContextMenuTarget(AnnotationContextAction.ShowStyleEditor, hit.Id);
        }

        // 追加できるのは画像の内側だけである
        return AnnotationGeometry.Contains(sourcePoint, document.ImageSize)
            ? new AnnotationContextMenuTarget(AnnotationContextAction.ShowAddMenu, null)
            : AnnotationContextMenuTarget.None;
    }
}
