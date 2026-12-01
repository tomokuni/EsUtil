namespace EsUtil.Feature.TextRecognition;

/// <summary>文字認識の結果のなかの位置（行と、その行の先頭からの文字数）を表す。</summary>
/// <param name="Line">行の添字（0 始まり）。</param>
/// <param name="Offset">行の先頭からの文字数（0 は行の先頭、行の長さは行の末尾）。</param>
/// <remarks>
/// <b>選択の端点は「文字の間」を指す</b>: 0 は最初の文字の前、行の長さは最後の文字の後を表す。
/// そのため <see cref="Offset"/> は行の長さまでを取りうる（文字の添字ではない）。
/// </remarks>
public readonly record struct TextRecognitionTextPosition(int Line, int Offset)
    : IComparable<TextRecognitionTextPosition>
{
    /// <summary>行と文字数を指定して初期化する。</summary>
    /// <param name="line">行の添字。</param>
    /// <param name="offset">行の先頭からの文字数。</param>
    /// <returns>位置。</returns>
    public static TextRecognitionTextPosition Create(int line, int offset) => new(line, offset);

    /// <summary>位置を比べる（行、次に文字数の順）。</summary>
    /// <param name="other">比較する位置。</param>
    /// <returns>この位置が前なら負、同じなら 0、後ろなら正。</returns>
    public int CompareTo(TextRecognitionTextPosition other)
        => Line != other.Line ? Line.CompareTo(other.Line) : Offset.CompareTo(other.Offset);

    /// <summary>前の位置かを返す。</summary>
    /// <param name="left">左辺。</param>
    /// <param name="right">右辺。</param>
    /// <returns>左辺が前の場合は <see langword="true"/>。</returns>
    public static bool operator <(TextRecognitionTextPosition left, TextRecognitionTextPosition right)
        => left.CompareTo(right) < 0;

    /// <summary>後の位置かを返す。</summary>
    /// <param name="left">左辺。</param>
    /// <param name="right">右辺。</param>
    /// <returns>左辺が後の場合は <see langword="true"/>。</returns>
    public static bool operator >(TextRecognitionTextPosition left, TextRecognitionTextPosition right)
        => left.CompareTo(right) > 0;

    /// <summary>同じか前の位置かを返す。</summary>
    /// <param name="left">左辺。</param>
    /// <param name="right">右辺。</param>
    /// <returns>左辺が同じか前の場合は <see langword="true"/>。</returns>
    public static bool operator <=(TextRecognitionTextPosition left, TextRecognitionTextPosition right)
        => left.CompareTo(right) <= 0;

    /// <summary>同じか後の位置かを返す。</summary>
    /// <param name="left">左辺。</param>
    /// <param name="right">右辺。</param>
    /// <returns>左辺が同じか後の場合は <see langword="true"/>。</returns>
    public static bool operator >=(TextRecognitionTextPosition left, TextRecognitionTextPosition right)
        => left.CompareTo(right) >= 0;
    /// <summary>指定した位置より前かを返す。</summary>
    /// <param name="other">比較する位置。</param>
    /// <returns>前の場合は <see langword="true"/>。</returns>
    public bool IsBefore(TextRecognitionTextPosition other) => CompareTo(other) < 0;
}