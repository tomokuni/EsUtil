namespace EsUtil.Ui.WinUI3.TextRecognition;

using EsUtil.Platform.Core.Geometry;

/// <summary>重ね表示の要素 1 つ分（種類・位置・文字）。</summary>
/// <param name="Kind">要素の種類。</param>
/// <param name="Bounds">要素の位置（表示座標）。</param>
/// <param name="Text">描く文字（文字以外は空）。</param>
/// <param name="FontSize">文字の大きさ（DIP。 文字以外は 0）。</param>
/// <param name="TextX">文字を描き始める X 座標（表示座標。 文字以外は 0）。</param>
/// <param name="TextY">文字を描き始める Y 座標（表示座標。 文字以外は 0）。</param>
internal readonly record struct TextRecognitionShape(
    TextRecognitionShapeKind Kind,
    EsRect Bounds,
    string Text,
    double FontSize,
    double TextX,
    double TextY);
