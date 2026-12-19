using EsUtil.Platform.Core.Palette;
using EsUtil.Feature.ColorSelector.Core.Tabs;

namespace EsUtil.Feature.ColorSelector;

/// <summary>一覧の 1 タブ（題名・識別子・■ の列数・並べる項目・行ごとの並び）。</summary>
/// <param name="Title">タブの題名（1 つだけ表示するときの見出しにも使う）。</param>
/// <param name="Key">タブの識別子（次に開いたときに同じタブから始めるための目印）。</param>
/// <param name="Columns">■ だけを並べる列数（0 は色名付きの一覧）。 行ごとの並びがあるときは最も長い行の列数。</param>
/// <param name="Items">タブに並べる項目（一覧表示で使う。 行ごとの並びを先頭から順に連結したもの）。</param>
/// <param name="IsPicker">カラーピッカーのタブかどうか（項目は持たない）。</param>
/// <param name="Rows">行ごとの項目（■ の格子を行ごとに改行して並べる）。 無い場合は <paramref name="Columns"/> 列で折り返す。</param>
/// <remarks>表示の設定と中身から作る（空のタブは作らない）。</remarks>
public sealed record ColorSelectorTabSpec(
    string Title,
    string Key,
    int Columns,
    IReadOnlyList<ColorSelectorItem> Items,
    bool IsPicker = false,
    IReadOnlyList<IReadOnlyList<ColorSelectorItem>>? Rows = null)
{
    /// <summary>色名付きの一覧（スクロールする）で並べるかどうかを取得する。</summary>
    /// <value>列数が 0 以下の場合は <see langword="true"/>。</value>
    public bool IsList => Columns <= 0;

    /// <summary>行ごとの項目を持つかどうかを取得する。</summary>
    /// <value>行ごとの並びが 1 行以上ある場合は <see langword="true"/>。</value>
    public bool HasRows => Rows is { Count: > 0 };

    /// <summary>リスト表示とタイル表示を切り替えられるタブかを取得する。</summary>
    /// <value>代表・色名・カスタム タブの場合は <see langword="true"/>。 テーマ・Picker は <see langword="false"/>。</value>
    public bool SupportsViewMode => !IsPicker && (string.Equals(Key, ColorSelectorTabKeys.Representative, StringComparison.Ordinal)
        || string.Equals(Key, ColorSelectorTabKeys.Named, StringComparison.Ordinal)
        || Key.StartsWith(ColorSelectorTabKeys.CustomPrefix, StringComparison.Ordinal));

    /// <summary>このタブの現在の表示モードを解決する。</summary>
    /// <param name="representativeViewMode">「代表」タブの表示モード。</param>
    /// <param name="namedViewMode">「色名」タブの表示モード。</param>
    /// <returns>現在の表示モード。 カスタム タブは列数が 1 以上ならタイル表示、0 以下ならリスト表示。</returns>
    public ColorSelectorViewMode ResolveViewMode(ColorSelectorViewMode representativeViewMode, ColorSelectorViewMode namedViewMode)
    {
        if (string.Equals(Key, ColorSelectorTabKeys.Representative, StringComparison.Ordinal))
        {
            return representativeViewMode;
        }

        if (string.Equals(Key, ColorSelectorTabKeys.Named, StringComparison.Ordinal))
        {
            return namedViewMode;
        }

        return Columns > 0 ? ColorSelectorViewMode.SwatchGrid : ColorSelectorViewMode.List;
    }

    /// <summary>格子の列数（行ごとの並びがあるときは最も長い行の数、無いときは <see cref="Columns"/>）を取得する。</summary>
    public int GridColumns => HasRows ? Rows!.Max(static row => row.Count) : Math.Max(1, Columns);

    /// <summary>格子の行ごとの項目を取得する。</summary>
    /// <value>行ごとの項目（<see cref="Rows"/> が無い場合は <see cref="Items"/> を <see cref="GridColumns"/> 列で区切ったもの）。</value>
    public IReadOnlyList<IReadOnlyList<ColorSelectorItem>> GridRows
    {
        get
        {
            if (HasRows)
            {
                return Rows!;
            }

            var columns = GridColumns;
            if (Items.Count == 0)
            {
                return [];
            }

            var rows = new List<IReadOnlyList<ColorSelectorItem>>((Items.Count + columns - 1) / columns);
            for (var i = 0; i < Items.Count; i += columns)
            {
                var count = Math.Min(columns, Items.Count - i);
                var row = new ColorSelectorItem[count];
                for (var j = 0; j < count; j++)
                {
                    row[j] = Items[i + j];
                }

                rows.Add(row);
            }

            return rows;
        }
    }

    /// <summary>格子の列数を指定して、表示モードを反映したタブ定義を返す。</summary>
    /// <param name="columns">反映後の列数。</param>
    /// <returns>列数だけを差し替えたタブ定義。</returns>
    public ColorSelectorTabSpec WithColumns(int columns)
        => Columns == columns ? this : new ColorSelectorTabSpec(Title, Key, columns, Items, IsPicker, Rows);
}
