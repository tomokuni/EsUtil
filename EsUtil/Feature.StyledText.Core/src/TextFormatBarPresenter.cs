using DrawingColor = System.Drawing.Color;

namespace EsUtil.Feature.StyledText;

/// <summary>書式バーの表示状態と書式の適用を集約する提示層。</summary>
/// <remarks>
/// フォント名の選択位置・装飾の押下状態・選択中の書式は、ホストの本文コントロールへ直接問い合わせる。
/// UI は表示要素と入力イベントだけを所有し、書式の解決と適用は本クラスへ委譲する。
/// </remarks>
public sealed class TextFormatBarPresenter
{
    /// <summary>書式を読み書きする相手。</summary>
    private readonly ITextFormatBarContext _context;

    /// <summary>書式バーの提示を初期化する。</summary>
    /// <param name="context">書式を読み書きする相手。</param>
    public TextFormatBarPresenter(ITextFormatBarContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    /// <summary>現在の選択範囲の先頭の書式を取得する。</summary>
    public TextStyle SelectedStyle => _context.SelectedTextStyle;

    /// <summary>現在の本文に選択範囲があるかどうかを取得する。</summary>
    public bool HasSelection => _context.HasSelection;

    /// <summary>現在の選択範囲から表示状態を解決する。</summary>
    /// <param name="fonts">選べるフォント名の一覧。</param>
    /// <returns>表示へ反映する書式バーの状態。</returns>
    public TextFormatBarState Refresh(IReadOnlyList<string> fonts)
    {
        ArgumentNullException.ThrowIfNull(fonts);

        var style = _context.SelectedTextStyle;
        style = style with { FontSize = TextLimits.CoerceFontSize(style.FontSize) };
        return new TextFormatBarState(
            style,
            FindFontIndex(fonts, style.FontFamily),
            _context.MatchesSelectedText(static candidate => candidate.IsBold),
            _context.MatchesSelectedText(static candidate => candidate.IsItalic),
            _context.MatchesSelectedText(static candidate => candidate.IsUnderline),
            _context.MatchesSelectedText(static candidate => candidate.IsStrike));
    }

    /// <summary>フォント名を適用する。</summary>
    /// <param name="family">適用するフォント名。</param>
    /// <returns>適用した場合は true。</returns>
    public bool TrySetFont(string? family)
    {
        if (string.IsNullOrWhiteSpace(family))
        {
            return false;
        }

        return _context.TryApplyStyle(_context.SelectedTextStyle with { FontFamily = family });
    }

    /// <summary>文字の大きさを適用する。</summary>
    /// <param name="fontSize">適用する文字の大きさ。</param>
    /// <returns>適用した場合は true。</returns>
    public bool TrySetFontSize(double fontSize)
        => _context.TryApplyStyle(
            _context.SelectedTextStyle with { FontSize = TextLimits.CoerceFontSize(fontSize) });

    /// <summary>文字色を適用する。</summary>
    /// <param name="color">適用する文字色。</param>
    /// <returns>適用した場合は true。</returns>
    public bool TrySetColor(DrawingColor color)
        => _context.TryApplyStyle(_context.SelectedTextStyle with { Color = color });

    /// <summary>太字を切り替える。</summary>
    /// <returns>適用した場合は true。</returns>
    public bool TryToggleBold()
        => _context.TryTransformStyle(static style => style with { IsBold = !style.IsBold });

    /// <summary>斜体を切り替える。</summary>
    /// <returns>適用した場合は true。</returns>
    public bool TryToggleItalic()
        => _context.TryTransformStyle(static style => style with { IsItalic = !style.IsItalic });

    /// <summary>下線を切り替える。</summary>
    /// <returns>適用した場合は true。</returns>
    public bool TryToggleUnderline()
        => _context.TryTransformStyle(static style => style with { IsUnderline = !style.IsUnderline });

    /// <summary>取り消し線を切り替える。</summary>
    /// <returns>適用した場合は true。</returns>
    public bool TryToggleStrike()
        => _context.TryTransformStyle(static style => style with { IsStrike = !style.IsStrike });

    /// <summary>選択範囲へ任意の書式変換を適用する。</summary>
    /// <param name="transform">現在の書式を変換する処理。</param>
    /// <returns>適用した場合は true。</returns>
    public bool TryTransformStyle(Func<TextStyle, TextStyle> transform)
    {
        ArgumentNullException.ThrowIfNull(transform);
        return _context.TryTransformStyle(transform);
    }

    /// <summary>選択範囲へ書式全体を適用する。</summary>
    /// <param name="style">適用する書式。</param>
    /// <returns>適用した場合は true。</returns>
    public bool TryApplyStyle(TextStyle style)
    {
        ArgumentNullException.ThrowIfNull(style);
        return _context.TryApplyStyle(style);
    }

    /// <summary>フォント名の一覧から現在のフォント名に一致する位置を求める。</summary>
    /// <param name="fonts">フォント名の一覧。</param>
    /// <param name="family">現在のフォント名。</param>
    /// <returns>一致する位置。見つからない場合は -1。</returns>
    public static int FindFontIndex(IReadOnlyList<string> fonts, string family)
    {
        ArgumentNullException.ThrowIfNull(fonts);

        for (var i = 0; i < fonts.Count; i++)
        {
            if (string.Equals(fonts[i], family, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }
}
