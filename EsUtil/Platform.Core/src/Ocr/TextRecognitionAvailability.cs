namespace EsUtil.Platform.Core.Ocr;

/// <summary>文字認識を実行できるかどうかと、使える言語を表す。</summary>
/// <param name="IsAvailable">文字認識を実行できる場合は <see langword="true"/>。</param>
/// <param name="Languages">使える言語（空の場合は実行できない）。</param>
/// <param name="MaxImageDimension">認識できる画像の長辺の上限（ピクセル）。 0 は上限なしを表す。</param>
/// <param name="UnavailableReason">実行できない理由（利用できる場合は null）。</param>
/// <remarks>
/// <b>失敗を例外にしない</b>: OCR の言語が 1 つも入っていない環境は正常な状態であり、
/// 呼び出し側は代替の案内を出す（利用者の操作を失敗させない）。<br/>
/// <b>理由を値で返す</b>: 「DLL が無い」「モデルが無い」「OS の言語が無い」は利用者の対処が異なるため、
/// 呼び出し側がそのまま案内・記録できる文言で返す（例: <c>oneocr.dll が見つかりません（…）</c>）。
/// </remarks>
public sealed record TextRecognitionAvailability(
    bool IsAvailable,
    IReadOnlyList<TextRecognitionLanguage> Languages,
    int MaxImageDimension,
    string? UnavailableReason = null)
{
    /// <summary>文字認識を実行できない状態を取得する。</summary>
    /// <param name="maxImageDimension">認識できる画像の長辺の上限（ピクセル）。</param>
    /// <param name="reason">実行できない理由（利用者へ案内できる文言）。</param>
    /// <returns>利用できない状態（言語は空）。</returns>
    public static TextRecognitionAvailability CreateUnavailable(int maxImageDimension = 0, string? reason = null)
        => new(false, [], maxImageDimension, reason);
}
