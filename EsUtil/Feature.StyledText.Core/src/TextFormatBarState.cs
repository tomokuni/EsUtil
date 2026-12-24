namespace EsUtil.Feature.StyledText;

/// <summary>書式バーへ表示する現在の書式状態。</summary>
/// <param name="Style">選択範囲の先頭の書式。</param>
/// <param name="FontIndex">フォント名の選択位置。見つからない場合は -1。</param>
/// <param name="IsBold">太字が選択範囲のすべてへ適用されているか。</param>
/// <param name="IsItalic">斜体が選択範囲のすべてへ適用されているか。</param>
/// <param name="IsUnderline">下線が選択範囲のすべてへ適用されているか。</param>
/// <param name="IsStrike">取り消し線が選択範囲のすべてへ適用されているか。</param>
public sealed record TextFormatBarState(
    TextStyle Style,
    int FontIndex,
    bool IsBold,
    bool IsItalic,
    bool IsUnderline,
    bool IsStrike);
