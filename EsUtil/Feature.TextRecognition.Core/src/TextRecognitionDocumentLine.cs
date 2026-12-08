using System.Collections.Immutable;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Ocr;

namespace EsUtil.Feature.TextRecognition;

/// <summary>文字認識で得た 1 行（組み立てた文字列・位置・単語・エンジンの行文字列）を表す。</summary>
/// <param name="Text">単語を文字種の規則で連結した文字列（重ね表示と選択に使う）。</param>
/// <param name="Bounds">行の外接矩形（元画像ピクセル）。</param>
/// <param name="Words">行を構成する単語（元画像ピクセルの位置を持つ）。</param>
/// <param name="EngineText">エンジンが返した行の文字列（英語・コードの取り出しに使う。 空のこともある）。</param>
/// <remarks>
/// <b>位置は元画像ピクセル</b>である。 表示（DIP）への写像は提示層が行う。<br/>
/// <b>2 種類の文字列を持つ</b>: 日本語・中国語は <paramref name="Text"/>（連結した文字列）を、
/// それ以外は <paramref name="EngineText"/>（エンジンの区切り）を使う（PowerToys と同じ判断）。
/// </remarks>
public sealed record TextRecognitionDocumentLine(
    string Text,
    EsRectInt Bounds,
    ImmutableArray<TextRecognitionWord> Words,
    string EngineText = "");