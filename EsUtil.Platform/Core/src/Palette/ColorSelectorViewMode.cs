namespace EsUtil.Platform.Core.Palette;

/// <summary>色選択一覧の表示モード。</summary>
/// <remarks>リストは色名付きの一覧、スウォッチ格子は色の四角だけを並べる。</remarks>
public enum ColorSelectorViewMode
{
    /// <summary>色名付きの一覧で表示する。</summary>
    List,

    /// <summary>色の四角だけを格子で表示する。</summary>
    SwatchGrid,
}
