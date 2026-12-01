namespace EsUtil.Feature.TextRecognition.RapidOcr.Internal;

/// <summary>認識の出力（クラスの添字）を文字へ写す辞書。</summary>
/// <remarks>
/// <b>添字の規則は PaddleOCR と同じ</b>: 0 は空白（CTC の blank）であり、1 から辞書の行が続き、
/// 最後（辞書の行数 + 1）は半角スペースである。 この規則を 1 か所へ集約しないと、
/// 英語の単語の区切りだけが欠ける（実測）。
/// </remarks>
internal sealed class RapidOcrDictionary
{
    /// <summary>辞書の行（1 行 1 文字）。</summary>
    private readonly string[] _characters;

    /// <summary>辞書のファイルを読む。</summary>
    /// <param name="path">辞書のファイル（UTF-8。 1 行 1 文字）。</param>
    /// <exception cref="ArgumentException"><paramref name="path"/> が空白の場合。</exception>
    /// <exception cref="IOException">ファイルを読めない場合。</exception>
    internal RapidOcrDictionary(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _characters = File.ReadAllLines(path);
    }

    /// <summary>辞書の行数を取得する。</summary>
    internal int Count => _characters.Length;

    /// <summary>クラスの添字を文字へ写す。</summary>
    /// <param name="classIndex">クラスの添字（0 は空白）。</param>
    /// <returns>対応する文字。 空白・範囲外の場合は <see langword="null"/> を返さず空白を返す。</returns>
    /// <remarks>空白（CTC の blank）は文字ではないため <see cref="char.MinValue"/> を返す（呼び出し側が読み飛ばす）。</remarks>
    internal char Resolve(int classIndex)
    {
        if (classIndex <= 0)
        {
            return char.MinValue;
        }

        if (classIndex - 1 < _characters.Length)
        {
            var line = _characters[classIndex - 1];
            return line.Length > 0 ? line[0] : char.MinValue;
        }

        // 末尾の 1 つは半角スペース（英語の単語の区切り）
        return ' ';
    }
}