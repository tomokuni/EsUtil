using System.Collections.Immutable;

namespace EsUtil.Platform.Core.Ocr;

/// <summary>文字認識の結果（行の並びと、実際に使われた言語）を表す。</summary>
/// <remarks>
/// <b>文字列への連結はここで行わない</b>: 連結の規則（日本語に空白を入れない等）は機能アセンブリが単一所有する。
/// </remarks>
public sealed record TextRecognitionResult
{
    /// <summary>実際に使われた言語のタグを取得する。</summary>
    /// <value>要求した言語と異なることがある（近い言語へ解決される）。</value>
    public string LanguageTag { get; }

    /// <summary>認識した行の並びを取得する（上から下・左から右の順）。</summary>
    public ImmutableArray<TextRecognitionLine> Lines { get; }

    /// <summary>言語と行の並びを指定して初期化する。</summary>
    /// <param name="languageTag">実際に使われた言語のタグ。</param>
    /// <param name="lines">認識した行の並び。</param>
    public TextRecognitionResult(string languageTag, ImmutableArray<TextRecognitionLine> lines)
    {
        LanguageTag = languageTag;
        Lines = lines;
    }
}
