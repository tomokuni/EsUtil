namespace EsUtil.Feature.TextRecognition;

/// <summary>文字認識の重ね表示を描く項目の種類。</summary>
public enum TextRecognitionDrawItemKind
{
    /// <summary>行の下地（文字を読むための塗り）。</summary>
    LineBackground = 0,

    /// <summary>選択した文字を覆う塗り（行の下地の上・文字の下）。</summary>
    Selection = 1,

    /// <summary>行を囲む枠線（描く場合は文字の下）。</summary>
    Border = 2,

    /// <summary>重ねて描く文字。</summary>
    Text = 3,
}
