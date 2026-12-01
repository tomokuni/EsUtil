namespace EsUtil.Feature.TextRecognition;

/// <summary>文字認識の取り出し方を表す。</summary>
/// <remarks>
/// <b>モードで変わるのは「拡大してから認識するか」と「文字列をどう組み立てるか」だけ</b>である
/// （認識する画像・位置は同じ）。 PowerToys の Text Extractor と同じ 4 種を持つ。<br/>
/// <list type="bullet">
/// <item><description><see cref="Region"/>: 領域の文字をそのまま行ごとに取り出す（既定）。</description></item>
/// <item><description><see cref="SingleLine"/>: 改行を空白へ畳んで 1 行にする。</description></item>
/// <item><description><see cref="Table"/>: 単語の位置から行・列を推定し、タブ区切り（TSV）にする。</description></item>
/// <item><description><see cref="Word"/>: 指定した位置の単語だけを取り出す。</description></item>
/// </list>
/// </remarks>
public enum TextRecognitionMode
{
    /// <summary>領域の文字をそのまま行ごとに取り出す（既定）。</summary>
    Region,

    /// <summary>改行を空白へ畳んで 1 行にする。</summary>
    SingleLine,

    /// <summary>表としてタブ区切りにする。</summary>
    Table,

    /// <summary>指定した位置の単語だけを取り出す。</summary>
    Word,
}