namespace EsUtil.Feature.Annotation;

/// <summary>吹き出しのしっぽ（吹き出し口）が本体から出る辺。</summary>
/// <remarks>
/// <b>値の数値は保存済みファイルの互換のため変えない</b>（JSON では数値で保存する）。 追加は末尾へ行う。
/// </remarks>
public enum BubbleEdge
{
    /// <summary>上辺から出す。</summary>
    Top = 0,

    /// <summary>右辺から出す。</summary>
    Right = 1,

    /// <summary>下辺から出す。</summary>
    Bottom = 2,

    /// <summary>左辺から出す。</summary>
    Left = 3,

    /// <summary>先端のある方向の辺を選ぶ（既定）。</summary>
    /// <remarks>
    /// <b>付け根の位置も先端から決める</b>: 先端を辺へ射影した位置へ置き、辺の内側へ収める
    /// （<see cref="BubbleTail.BaseOffset"/> は使わない）。 辺を固定したまま本体だけ動かしても、しっぽが不自然に
    /// 伸びないようにするためである。
    /// </remarks>
    Auto = 4,
}
