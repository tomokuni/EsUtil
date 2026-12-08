namespace EsUtil.Feature.TextRecognition;

/// <summary>文字認識の結果のなかの範囲（選択）を表す。</summary>
/// <remarks>
/// <b>常に正規化して持つ</b>（<see cref="Start"/> は <see cref="End"/> 以前）。 逆方向のドラッグで作られた範囲も
/// 同じ値になるため、描画と文字列の取り出しで向きを気にしなくてよい。<br/>
/// <b>空の範囲</b>（<see cref="IsEmpty"/>）は選択なしを表す。
/// </remarks>
public readonly record struct TextRecognitionTextRange
{
    /// <summary>選択なしを表す範囲を取得する。</summary>
    /// <value>行 0・文字 0 の空の範囲。</value>
    public static TextRecognitionTextRange Empty { get; } = new(default, default);

    /// <summary>範囲の開始（正規化済み）を取得する。</summary>
    public TextRecognitionTextPosition Start { get; }

    /// <summary>範囲の終了（正規化済み）を取得する。</summary>
    public TextRecognitionTextPosition End { get; }

    /// <summary>2 つの位置から範囲を作る（向きは正規化する）。</summary>
    /// <param name="first">一方の端。</param>
    /// <param name="second">もう一方の端。</param>
    public TextRecognitionTextRange(TextRecognitionTextPosition first, TextRecognitionTextPosition second)
    {
        if (first.IsBefore(second))
        {
            Start = first;
            End = second;
        }
        else
        {
            Start = second;
            End = first;
        }
    }

    /// <summary>選択が空かどうかを取得する。</summary>
    /// <value>開始と終了が同じ場合は <see langword="true"/>。</value>
    public bool IsEmpty => Start == End;

    /// <summary>指定した位置が範囲の内側かを返す。</summary>
    /// <param name="position">判定する位置。</param>
    /// <returns>開始以上かつ終了以下の場合は <see langword="true"/>。</returns>
    public bool Contains(TextRecognitionTextPosition position)
        => Start.CompareTo(position) <= 0 && position.CompareTo(End) <= 0;
}