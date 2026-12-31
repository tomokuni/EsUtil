using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.TextRecognition;

/// <summary>文字認識の重ね表示で 1 回描く項目。</summary>
/// <param name="Kind">描画項目の種類。</param>
/// <param name="Bounds">項目の位置（表示座標・DIP）。</param>
/// <param name="Text">描く文字（文字以外は空）。</param>
/// <param name="FontSize">文字の大きさ（文字以外は 0）。</param>
/// <param name="TextX">文字を描き始める X 座標（文字以外は 0）。</param>
/// <param name="TextY">文字を描き始める Y 座標（文字以外は 0）。</param>
public readonly record struct TextRecognitionDrawItem(
    TextRecognitionDrawItemKind Kind,
    EsRect Bounds,
    string Text = "",
    double FontSize = 0,
    double TextX = 0,
    double TextY = 0);
