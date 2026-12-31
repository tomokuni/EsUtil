namespace EsUtil.Feature.TextRecognition;

/// <summary>文字認識の結果を選択する方式。</summary>
/// <remarks>
/// <b>既定は行選択方式</b>（<see cref="Line"/>）。 マウスのドラッグで選択するときの範囲の決め方だけを切り替える
/// （ダブルクリックの語選択・全選択・コピーはどちらの方式でも同じ）。
/// </remarks>
public enum TextRecognitionSelectionMode
{
    /// <summary>行選択方式。 始点の行は始点から行末まで、中間の行は行全体、終点の行は行頭から終点までを選ぶ。</summary>
    Line,

    /// <summary>矩形選択方式。 押下（始点）と現在位置（終点）を対角とする矩形（元画像ピクセル）と重なる文字を選ぶ。</summary>
    Rectangle,
}
