using EsUtil.Platform.Core.Palette;

namespace EsUtil.Feature.ColorSelector.Presenter.Theme;

/// <summary>テーマの色の共通カタログ（識別子と並び）と、一覧の項目への変換を単一所有する。</summary>
/// <remarks>
/// <b>並び順は 3 UI で共通</b>: 意味の対応する色は本クラスの <see cref="CommonKeys"/> の順に並べ、
/// その UI にしか無い色は UI が後ろへ足す（UI を替えても同じ名前の色を選べる）。<br/>
/// <b>解決は UI が行う</b>: テーマの色は UI フレームワークのテーマ API から解決し、
/// <see cref="ColorSelectorThemeColor"/> として渡す（本クラスは色の値を知らない）。<br/>
/// <b>解決できない色は項目にしない</b>: 解析できない値・透過（アルファ 0）の色は一覧へ出さない。
/// </remarks>
public static class ColorSelectorThemeColors
{
    /// <summary>3 UI で共通の意味を持つテーマの色の識別子（並び順がそのまま一覧の順序になる）。</summary>
    public static IReadOnlyList<string> CommonKeys { get; } =
    [
        "背景",
        "レイヤー",
        "カード",
        "コントロールの背景",
        "コントロールの枠線",
        "区切り線",
        "文字",
        "副次テキスト",
        "無効の文字",
        "無効の背景",
        "アクセント",
        "アクセント（淡）",
        "アクセント（濃）",
        "アクセント文字",
        "アクセント上の文字",
        "選択の背景",
        "ホバーの背景",
        "押下の背景",
        "フォーカス",
        "エラー",
    ];

    /// <summary>共通の識別子と UI 固有の識別子を解決し、テーマの色の並びを作る。</summary>
    /// <param name="resolveColor">識別子から保存値（<c>#AARRGGBB</c>）を解決する関数。 解決できない場合は <see langword="null"/> を返す。 null 不可。</param>
    /// <param name="extraKeys">UI 固有のテーマの色の識別子（共通の色の後ろへ並べる）。 null 不可。</param>
    /// <returns>解決できた色の並び（共通の色の順 → UI 固有の色の順）。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resolveColor"/> または <paramref name="extraKeys"/> が null の場合。</exception>
    /// <remarks>
    /// <b>解決できない識別子は並べない</b>（テーマに無い資源や透過の色を空欄で出さない）。
    /// </remarks>
    public static IReadOnlyList<ColorSelectorThemeColor> ResolveColors(
        Func<string, string?> resolveColor,
        IReadOnlyList<string> extraKeys)
    {
        ArgumentNullException.ThrowIfNull(resolveColor);
        ArgumentNullException.ThrowIfNull(extraKeys);

        var colors = new List<ColorSelectorThemeColor>(CommonKeys.Count + extraKeys.Count);
        AddResolved(colors, CommonKeys, resolveColor);
        AddResolved(colors, extraKeys, resolveColor);
        return colors;

        static void AddResolved(List<ColorSelectorThemeColor> target, IReadOnlyList<string> keys, Func<string, string?> resolver)
        {
            for (var i = 0; i < keys.Count; i++)
            {
                if (resolver(keys[i]) is { Length: > 0 } hex)
                {
                    target.Add(new ColorSelectorThemeColor(keys[i], hex));
                }
            }
        }
    }

    /// <summary>テーマの色を一覧の項目へ変換する。</summary>
    /// <param name="color">テーマから解決した色。</param>
    /// <param name="item">一覧の項目。 識別子が空、または値が解析できない・透過の場合は <see langword="null"/>。</param>
    /// <returns>項目を作れた場合は <see langword="true"/>。</returns>
    public static bool TryCreateItem(ColorSelectorThemeColor color, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out ColorSelectorItem? item)
    {
        if (string.IsNullOrWhiteSpace(color.Key)
            || !ColorString.TryParse(color.Value, out var parsed, out _)
            || parsed.A == 0)
        {
            item = null;
            return false;
        }

        item = new ColorSelectorItem(
            color.Key,
            ColorString.ToArgbHex(color.Value),
            ColorSelectorCategory.Theme,
            color.Key);
        return true;
    }

    /// <summary>テーマから解決した色を一覧の項目へ変換する（項目にできない色は飛ばす）。</summary>
    /// <param name="colors">テーマから解決した色（並び順がそのまま一覧の順序になる）。</param>
    /// <returns>一覧の項目（テーマの色だけ）。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="colors"/> が null の場合。</exception>
    public static IReadOnlyList<ColorSelectorItem> CreateItems(IReadOnlyList<ColorSelectorThemeColor> colors)
    {
        ArgumentNullException.ThrowIfNull(colors);

        var items = new List<ColorSelectorItem>(colors.Count);
        foreach (var color in colors)
        {
            if (TryCreateItem(color, out var item))
            {
                items.Add(item);
            }
        }

        return items;
    }
}
