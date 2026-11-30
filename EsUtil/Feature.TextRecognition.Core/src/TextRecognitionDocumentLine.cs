using System.Collections.Immutable;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Ocr;

namespace EsUtil.Feature.TextRecognition;

/// <summary>文字認識で得た 1 行（組み立てた文字列・位置・単語）を表す。</summary>
/// <param name="Text">単語を日本語の規則で連結した文字列。</param>
/// <param name="Bounds">行の外接矩形（元画像ピクセル）。</param>
/// <param name="Words">行を構成する単語（元画像ピクセルの位置を持つ）。</param>
/// <remarks>
/// <b>位置は元画像ピクセル</b>である。 表示（DIP）への写像は提示層が行う。
/// </remarks>
public sealed record TextRecognitionDocumentLine(
    string Text,
    EsRectInt Bounds,
    ImmutableArray<TextRecognitionWord> Words);
