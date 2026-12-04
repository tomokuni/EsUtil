using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.TextRecognition;

/// <summary>画像へ重ねて描く 1 行（位置・文字列・文字の大きさ・描き始めの位置）を表す。</summary>
/// <remarks>
/// <b>文字はハイライト矩形の内側へ描く</b>: 認識した文字列の幅は元画像の文字と一致しないため、
/// はみ出す分は縮小するか UI が描画 API で切る（基本は縮小して収める）。<br/>
/// <b>描き始めの位置はコアが決める</b>: UI が自分の実測で中央へ寄せると、選択の矩形（コアが測った位置）と
/// ずれる。 UI は <see cref="TextX"/> / <see cref="TextY"/> をそのまま描き始めの位置に使う。<br/>
/// <b>文字の大きさは表示座標（DIP）</b>である（拡大しても行との比が保たれる）。
/// </remarks>
/// <param name="Bounds">行の領域（表示座標）。 背景と文字はこの内側へ収める。</param>
/// <param name="Text">描く文字列。</param>
/// <param name="FontSize">文字の大きさ（DIP）。</param>
/// <param name="TextX">文字を描き始める X 座標（表示座標・DIP）。</param>
/// <param name="TextY">文字を描き始める Y 座標（表示座標・DIP。 文字の実寸の上端）。</param>
public sealed record TextRecognitionDrawLine(
    EsRect Bounds,
    string Text,
    double FontSize,
    double TextX,
    double TextY);
