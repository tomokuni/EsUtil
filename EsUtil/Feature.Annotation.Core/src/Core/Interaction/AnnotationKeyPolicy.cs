using EsUtil.Platform.Core.Input;

namespace EsUtil.Feature.Annotation.Core.Interaction;

/// <summary>注釈の操作へ割り当てるキーを決める（単一所有）。</summary>
/// <remarks>
/// <b>割り当てを UI ごとに書き写さない</b>: 4 つの UI 版は押されたキーを <see cref="EsKey"/> へ写して本クラスへ渡し、
/// 返されたコマンドだけを実行する（同じキーで違う操作が起きるのを防ぐ）。<br/>
/// <b>本文の編集中は処理しない</b>: 編集中のキーは本文コントロールが受ける（<c>Delete</c> で注釈を消さない）。
/// </remarks>
public static class AnnotationKeyPolicy
{
    /// <summary>押されたキーに割り当てたコマンドを取得する。</summary>
    /// <param name="key">押されたキー（<see cref="EsKey"/> へ写したもの）。</param>
    /// <param name="isControlDown">Ctrl キーが押されているかどうか。</param>
    /// <param name="isEditing">本文を編集中かどうか。</param>
    /// <param name="hasSelectedBubble">吹き出しを選んでいるかどうか。</param>
    /// <returns>割り当てたコマンド。 割り当てが無い場合は <see cref="AnnotationKeyCommand.None"/>。</returns>
    public static AnnotationKeyCommand Resolve(EsKey key, bool isControlDown, bool isEditing, bool hasSelectedBubble)
    {
        // 本文の編集中は、キー入力を本文コントロールが受ける（Delete で注釈を消さない）
        if (isEditing)
        {
            return AnnotationKeyCommand.None;
        }

        if (isControlDown)
        {
            if (key == EsKey.Z)
            {
                return AnnotationKeyCommand.Undo;
            }

            if (key == EsKey.Y)
            {
                return AnnotationKeyCommand.Redo;
            }
        }

        if (key == EsKey.Delete)
        {
            return AnnotationKeyCommand.Delete;
        }

        if (key == EsKey.Enter && hasSelectedBubble)
        {
            return AnnotationKeyCommand.BeginEdit;
        }

        return key is EsKey.Left or EsKey.Right or EsKey.Up or EsKey.Down
            ? AnnotationKeyCommand.Nudge
            : AnnotationKeyCommand.None;
    }
}
