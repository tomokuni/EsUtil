namespace EsUtil.Feature.Annotation.Core.Interaction;

/// <summary>右クリックで起こす操作と、その対象の注釈。</summary>
/// <param name="Action">起こす操作。</param>
/// <param name="ItemId">選択する注釈の識別子。 対象の注釈が無い場合は <see langword="null"/>。</param>
public readonly record struct AnnotationContextMenuTarget(AnnotationContextAction Action, string? ItemId)
{
    /// <summary>何もしない（選択の解除だけを行う）ことを表す対象を取得する。</summary>
    public static AnnotationContextMenuTarget None { get; } = new(AnnotationContextAction.None, null);
}
