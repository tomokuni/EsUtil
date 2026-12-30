namespace EsUtil.Feature.StyledText;

/// <summary>キャレット移動時の選択範囲の扱い。</summary>
public enum TextSelectionMode
{
    /// <summary>移動後の位置へキャレットを置き、選択範囲を閉じる。</summary>
    Move,

    /// <summary>移動しながら現在の選択範囲を広げる。</summary>
    Extend,
}
