using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.TextRecognition.RapidOcr.Internal;

/// <summary>検出した文字の領域（回転を考えない矩形と、その確信度）を表す。</summary>
/// <param name="Bounds">領域（検出へ渡した画像のピクセル）。</param>
/// <param name="Score">文字らしさの平均（0〜1）。</param>
internal readonly record struct RapidOcrTextBox(EsRectInt Bounds, double Score);