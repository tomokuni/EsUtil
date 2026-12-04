namespace EsUtil.Feature.TextRecognition;

/// <summary>文字認識に使うエンジンの指定を表す。</summary>
/// <remarks>
/// <b>既定は自動</b>である（<see cref="TextRecognitionEngines.FallbackOrder"/> の順に、利用できるものを試す）。<br/>
/// <b>指定したエンジンが使えない場合は次のエンジンへ進む</b>（利用者の操作を失敗させない）。
/// 実際に使うエンジンは <see cref="ITextRecognizerFactory.ActiveEngine"/> で確かめる。
/// </remarks>
public enum TextRecognitionEngine
{
    /// <summary>利用できるエンジンを優先順に試す。</summary>
    Auto,

    /// <summary>OneOCR（Snipping Tool の <c>oneocr.dll</c>）。</summary>
    OneOcr,

    /// <summary>RapidOCR（ONNX Runtime）。</summary>
    RapidOcr,

    /// <summary>Windows の OCR（<c>Windows.Media.Ocr</c>）。</summary>
    WindowsOcr,
}
