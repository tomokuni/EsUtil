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
    /// <summary>右クリックした位置で起こす操作を取得する。</summary>
    /// <param name="document">対象の文書。 null 不可。</param>
    /// <param name="sourcePoint">右クリックした位置（元画像ピクセル）。</param>
    /// <param name="hitId">選択する注釈の識別子。 注釈の上でない場合は <see langword="null"/>。</param>
    /// <returns>起こす操作。 注釈の外かつ画像の外の場合は <see cref="AnnotationContextAction.None"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="document"/> が null の場合。</exception>
    public static AnnotationContextAction Resolve(AnnotationDocument document, EsPoint sourcePoint, out string? hitId)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (AnnotationHitTest.HitTest(document, sourcePoint) is { } hit)
        {
            hitId = hit.Id;
            return AnnotationContextAction.ShowStyleEditor;
        }

        hitId = null;

        // 追加できるのは画像の内側だけである
        return AnnotationGeometry.Contains(sourcePoint, document.ImageSize)
            ? AnnotationContextAction.ShowAddMenu
            : AnnotationContextAction.None;
    }
}
