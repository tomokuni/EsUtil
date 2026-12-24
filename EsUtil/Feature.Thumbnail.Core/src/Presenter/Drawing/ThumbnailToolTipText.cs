namespace EsUtil.Feature.Thumbnail.Presenter.Drawing;

/// <summary>サムネイルのツールチップに表示する文字列を解決する。</summary>
/// <remarks>
/// <b>文言の規則を UI ごとに書き写さない</b>: 利用者が渡した本文が空なら名前だけを出し、
/// 本文があれば名前の下へ改行して並べる。
/// </remarks>
internal static class ThumbnailToolTipText
{
    /// <summary>名前と利用者が渡した本文からツールチップの文字列を作る。</summary>
    /// <param name="caption">サムネイルの名前。 null 不可。</param>
    /// <param name="toolTip">利用者が渡した本文。 null または空の場合は名前だけを返す。</param>
    /// <returns>ツールチップに表示する文字列。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="caption"/> が null の場合。</exception>
    public static string Resolve(string caption, string? toolTip)
    {
        ArgumentNullException.ThrowIfNull(caption);
        return string.IsNullOrEmpty(toolTip) ? caption : $"{caption}{Environment.NewLine}{toolTip}";
    }
}
