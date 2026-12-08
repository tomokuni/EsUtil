using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.TextRecognition;

/// <summary>選択のうち 1 行分（行の添字・文字の範囲・その矩形）を表す。</summary>
/// <param name="Line">行の添字（0 始まり）。</param>
/// <param name="Start">行の先頭からの開始文字数。</param>
/// <param name="End">行の先頭からの終了文字数（この文字は含まない）。</param>
/// <param name="Bounds">選択を示す矩形（元画像ピクセル）。 行の高さを持ち、選択した文字の範囲を覆う。</param>
public sealed record TextRecognitionTextSegment(int Line, int Start, int End, EsRectInt Bounds);