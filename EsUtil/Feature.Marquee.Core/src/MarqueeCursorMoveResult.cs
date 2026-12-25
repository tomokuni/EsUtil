namespace EsUtil.Feature.Marquee;

/// <summary>カーソル移動の結果。</summary>
public enum MarqueeCursorMoveResult
{
    /// <summary>カーソル移動をサポートしない。</summary>
    Unsupported,

    /// <summary>カーソルを移動できた。</summary>
    Success,

    /// <summary>カーソルの移動に失敗した。</summary>
    Failure
}
