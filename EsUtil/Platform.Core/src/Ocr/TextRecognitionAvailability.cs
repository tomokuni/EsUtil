namespace EsUtil.Platform.Core.Ocr;

/// <summary>文字認識を実行できるかどうかと、使える言語を表す。</summary>
/// <param name="IsAvailable">文字認識を実行できる場合は <see langword="true"/>。</param>
/// <param name="Languages">使える言語（空の場合は実行できない）。</param>
/// <param name="MaxImageDimension">認識できる画像の長辺の上限（ピクセル）。 0 は上限なしを表す。</param>
/// <remarks>
/// <b>失敗を例外にしない</b>: OCR の言語が 1 つも入っていない環境は正常な状態であり、
/// 呼び出し側は代替の案内を出す（利用者の操作を失敗させない）。
/// </remarks>
public sealed record TextRecognitionAvailability(
    bool IsAvailable,
    IReadOnlyList<TextRecognitionLanguage> Languages,
    int MaxImageDimension)
{
    /// <summary>文字認識を実行できない状態を取得する。</summary>
    /// <param name="maxImageDimension">認識できる画像の長辺の上限（ピクセル）。</param>
    /// <returns>利用できない状態（言語は空）。</returns>
    public static TextRecognitionAvailability Unavailable(int maxImageDimension = 0)
        => new(false, [], maxImageDimension);
}
