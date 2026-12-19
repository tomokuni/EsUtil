namespace EsUtil.Feature.Annotation.Core.Interaction;

/// <summary>注釈の操作へ割り当てるキー コマンド。</summary>
public enum AnnotationKeyCommand
{
    /// <summary>処理しない。</summary>
    None,

    /// <summary>元に戻す（<c>Ctrl+Z</c>）。</summary>
    Undo,

    /// <summary>やり直す（<c>Ctrl+Y</c>）。</summary>
    Redo,

    /// <summary>選択中の注釈を削除する（<c>Delete</c>）。</summary>
    Delete,

    /// <summary>本文の編集を始める（吹き出しを選んでいるときの <c>Enter</c>）。</summary>
    BeginEdit,

    /// <summary>選択枠を矢印キーで動かす（nudge）。</summary>
    Nudge,
}
