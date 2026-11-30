namespace EsUtil.Platform.Core.Ocr;

/// <summary>文字認識で使える言語を表す。</summary>
/// <param name="LanguageTag">BCP-47 の言語タグ（例: <c>ja</c> / <c>en-US</c>）。</param>
/// <param name="DisplayName">利用者へ見せる言語名（例: <c>日本語</c>）。</param>
/// <remarks>
/// <b>値だけを持つ</b>（どの言語を使うかを決めるのは呼び出し側）。 並び順は取得元の順を保つ。
/// </remarks>
public sealed record TextRecognitionLanguage(string LanguageTag, string DisplayName);
