using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.TextRecognition;

/// <summary>画像へ重ねて描く 1 行（位置・文字列・文字の大きさ）を表す。</summary>
/// <remarks>
/// <b>文字は行の領域の内側へ描く</b>: 認識した文字列の幅は元画像の文字と一致しないため、
/// はみ出す分は UI が自分の描画 API で切る（位置は認識した行のまま保つ）。<br/>
/// <b>文字の大きさは表示座標（DIP）</b>である（拡大しても行との比が保たれる）。
/// </remarks>
/// <param name="Bounds">行の領域（表示座標）。 背景と文字はこの内側へ収める。</param>
/// <param name="Text">描く文字列。</param>
/// <param name="FontSize">文字の大きさ（DIP）。</param>
public sealed record TextRecognitionDrawLine(EsRect Bounds, string Text, double FontSize);
