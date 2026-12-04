using System.Collections.Immutable;

namespace EsUtil.Feature.TextRecognition;

/// <summary>文字認識のエンジンの一覧・優先順・識別子（単一所有）。</summary>
/// <remarks>
/// <b>優先順は 1 か所だけが持つ</b>: OneOCR → RapidOCR → Windows の OCR。 追加の配布物が要らないものから順に試す
/// （OneOCR は Snipping Tool、Windows の OCR は OS 標準。 RapidOCR だけはモデルと DLL の取得が要る）。<br/>
/// <b>識別子は保存しても変わらない</b>（表示名は変えてよい）。 設定の保存と結果の JSON は識別子を使う。
/// </remarks>
public static class TextRecognitionEngines
{
    /// <summary>自動のときに試す順（先頭ほど優先）を取得する。</summary>
    public static IReadOnlyList<TextRecognitionEngine> FallbackOrder { get; } =
    [
        TextRecognitionEngine.OneOcr,
        TextRecognitionEngine.RapidOcr,
        TextRecognitionEngine.WindowsOcr,
    ];

    /// <summary>すべてのエンジン（自動を含む）を取得する。</summary>
    public static IReadOnlyList<TextRecognitionEngine> All { get; } =
    [
        TextRecognitionEngine.Auto,
        .. FallbackOrder,
    ];

    /// <summary>エンジンの識別子を取得する（保存・ログ・結果の JSON に使う）。</summary>
    /// <param name="engine">対象のエンジン。</param>
    /// <returns>識別子。 例: <c>auto</c> / <c>oneocr</c> / <c>rapidocr</c> / <c>windows-ocr</c>。</returns>
    public static string GetId(TextRecognitionEngine engine) => engine switch
    {
        TextRecognitionEngine.OneOcr => "oneocr",
        TextRecognitionEngine.RapidOcr => "rapidocr",
        TextRecognitionEngine.WindowsOcr => "windows-ocr",
        _ => "auto",
    };

    /// <summary>エンジンの表示名を取得する（利用者へ見せる名前）。</summary>
    /// <param name="engine">対象のエンジン。</param>
    /// <returns>表示名。 例: <c>OneOCR（Snipping Tool）</c>。</returns>
    public static string GetDisplayName(TextRecognitionEngine engine) => engine switch
    {
        TextRecognitionEngine.OneOcr => "OneOCR（Snipping Tool）",
        TextRecognitionEngine.RapidOcr => "RapidOCR（ONNX Runtime）",
        TextRecognitionEngine.WindowsOcr => "Windows の OCR",
        _ => "自動（利用できるエンジンを順に試す）",
    };

    /// <summary>識別子からエンジンを解決する。</summary>
    /// <param name="id">識別子（<see cref="GetId"/> の値）。</param>
    /// <param name="engine">解決したエンジン。一致しない場合は <see cref="TextRecognitionEngine.Auto"/>。</param>
    /// <returns>識別子が定義済みのエンジンへ一致した場合は <see langword="true"/>。</returns>
    public static bool TryParse(string? id, out TextRecognitionEngine engine)
    {
        foreach (var candidate in All)
        {
            if (string.Equals(GetId(candidate), id, StringComparison.OrdinalIgnoreCase))
            {
                engine = candidate;
                return true;
            }
        }

        engine = TextRecognitionEngine.Auto;
        return false;
    }

    /// <summary>エンジンの識別子の一覧を取得する（設定の保存形式の検証に使う）。</summary>
    public static ImmutableArray<string> Ids { get; } = [.. All.Select(GetId)];
}
