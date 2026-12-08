namespace EsUtil.Feature.TextRecognition;

/// <summary>重ねて描く文字列の実寸と、文字の境界の位置を測る（各 UI が自分の文字の仕組みで実装する）。</summary>
/// <remarks>
/// <b>描画と測定は同じ仕組みで行う</b>: 測った位置と実際に描いた位置がずれると、重ねた文字と選択の範囲が
/// 一致しない（実測 2026-12-03。 認識した矩形のまま選択を描くと、UI のフォントの字幅と元画像の字幅の差だけ
/// 右へずれる）。<br/>
/// <b>測る仕組みは UI が持つ</b>: フォントの字幅は UI フレームワークごとに違うため、コアは「どこに何を描くか」だけを
/// 決め、文字の実寸は UI から受け取る。
/// </remarks>
public interface ITextRecognitionTextMeasurer
{
    /// <summary>1 行分の文字列の実寸と文字の境界の位置を測る。</summary>
    /// <param name="text">測る文字列（1 行で描く）。</param>
    /// <param name="fontSize">文字の大きさ（DIP）。</param>
    /// <returns>実寸と文字の境界の位置（文字数 + 1 個。 表示座標・DIP）。</returns>
    TextRecognitionTextMetrics Measure(string text, double fontSize);
}
