namespace EsUtil.Feature.Annotation.Core.Interaction;

/// <summary>右クリックで起こす操作の種類。</summary>
public enum AnnotationContextAction
{
    /// <summary>何もしない（選択の解除だけを行う）。</summary>
    None,

    /// <summary>注釈の外観を編集するパネルを出す。</summary>
    ShowStyleEditor,

    /// <summary>注釈を追加するメニューを出す。</summary>
    ShowAddMenu,
}
