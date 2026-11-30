using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Platform.Core.Ocr;

/// <summary>文字認識で得た単語（または日本語の 1 文字群）と、その位置を表す。</summary>
/// <param name="Text">認識した文字列。</param>
/// <param name="Bounds">認識した画像の中での位置（画像ピクセル）。</param>
/// <remarks>
/// <b>位置は画像ピクセル</b>である（画面の DIP ではない）。 表示へ写す計算は呼び出し側（提示層）が行う。
/// </remarks>
public sealed record TextRecognitionWord(string Text, EsRectInt Bounds);
