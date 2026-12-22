namespace EsUtil.Feature.StyledText;

/// <summary>押されたキーから解決した編集の要求（操作と、選択を広げるかどうか）。</summary>
/// <param name="Command">実行する操作。</param>
/// <param name="SelectionMode">キャレット移動後の選択範囲の扱い。</param>
public readonly record struct TextEditRequest(TextEditCommand Command, TextSelectionMode SelectionMode)
{
    /// <summary>実行する操作があるかどうかを取得する。</summary>
    /// <value>操作がある場合は <see langword="true"/>。</value>
    public bool IsHandled => Command != TextEditCommand.None;
}