using EsUtil.Platform.Core;
using EsUtil.Platform.Core.Palette;

namespace EsUtil.Feature.ColorSelector;

/// <summary>色選択コントロールの提示（一覧のタブ・表示テキスト・適用の計画）を解決するファサード。</summary>
/// <remarks>
/// <b>責務</b>: 表示の設定（タブの有無・表示モード・並び順・カスタム タブ）と、UI が解決したテーマの色から、
/// UI フレームワークに依存しない提示のデータ（<see cref="ColorSelectorTabSpec"/> /
/// <see cref="ColorSelectorItem"/> / <see cref="ColorSelectorApplyPlan"/>）を組み立てる。<br/>
/// <b>公平に共有する</b>: 代表色・色名・Picker の項目とタブ定義はプロセス内で共有する
/// （同じ内容を UI ごと・インスタンスごとに作り直さない）。<br/>
/// <b>描画は扱わない</b>: UI フレームワークの要素の組み立て・描画は各 UI 層が行う。
/// </remarks>
public static class ColorSelectorPresenter
{
    /// <summary>標準タブの題名（並びは「代表 → 色名 → テーマ → Picker」）。</summary>
    private const string RepresentativeTitle = "代表";
    private const string NamedTitle = "色名";
    private const string ThemeTitle = "テーマ";
    private const string PickerTitle = "Picker";

    /// <summary>一覧に並べるタブの識別子の接頭辞（カスタム タブ）。</summary>
    private const string CustomKeyPrefix = ColorSelectorTabKeys.CustomPrefix;

    private static readonly IReadOnlyList<IReadOnlyList<ColorSelectorItem>> s_representativeRows = CreateRepresentativeRowsCore();
    private static readonly ColorSelectorItem[] s_representativeItems = [.. s_representativeRows.SelectMany(static row => row)];
    private static readonly IReadOnlyList<ColorSelectorItem> s_namedItemsByHue = CreateNamedItems(ColorSortMode.ByHue);
    private static readonly IReadOnlyList<ColorSelectorItem> s_namedItemsByName = CreateNamedItems(ColorSortMode.ByName);
    private static readonly ColorSelectorTabSpec s_pickerTab = new(PickerTitle, ColorSelectorTabKeys.Picker, 0, [], IsPicker: true);

    /// <summary>代表色の行ごとの共有項目を作る。</summary>
    /// <returns>代表色の行ごとの共有項目。</returns>
    private static List<IReadOnlyList<ColorSelectorItem>> CreateRepresentativeRowsCore()
    {
        var rows = EsColor.GetRepresentativeRows();
        var result = new List<IReadOnlyList<ColorSelectorItem>>(rows.Count);
        foreach (var row in rows)
        {
            var items = new ColorSelectorItem[row.Count];
            for (var i = 0; i < row.Count; i++)
            {
                var entry = row[i];
                items[i] = new ColorSelectorItem(
                    entry.Name,
                    ColorString.ToArgbHex(entry.Color),
                    ColorSelectorCategory.Representative);
            }

            result.Add(items);
        }

        return result;
    }

    /// <summary>色名の並び（<see cref="ColorSortMode"/> ごとの共有項目）を作る。</summary>
    /// <param name="sortMode">並び順。</param>
    /// <returns>色名の項目（色名をそのまま表示名と保存値に使う）。</returns>
    private static ColorSelectorItem[] CreateNamedItems(ColorSortMode sortMode)
    {
        var entries = EsColor.GetPalette(sortMode);
        var items = new ColorSelectorItem[entries.Count];
        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            items[i] = new ColorSelectorItem(entry.Name, entry.Name, ColorSelectorCategory.Named);
        }

        return items;
    }

    /// <summary>並び順に応じた色名の共有項目を取得する。</summary>
    /// <param name="sortMode">並び順。</param>
    /// <returns>色名の共有項目。</returns>
    private static IReadOnlyList<ColorSelectorItem> GetNamedItems(ColorSortMode sortMode)
        => sortMode == ColorSortMode.ByName ? s_namedItemsByName : s_namedItemsByHue;

    /// <summary>代表色の行ごとの共有項目を作る（1 行が 1 つの色相の系統）。</summary>
    /// <returns>代表色の行ごとの共有項目。</returns>
    internal static IReadOnlyList<IReadOnlyList<ColorSelectorItem>> CreateRepresentativeRows() => s_representativeRows;

    /// <summary>代表色の共有項目を作る（行を先頭から順に連結したもの）。</summary>
    /// <returns>代表色の共有項目。</returns>
    internal static IReadOnlyList<ColorSelectorItem> CreateRepresentativeItems() => s_representativeItems;

    /// <summary>一覧に並べる項目（テーマの色と色名）を作る。</summary>
    /// <param name="themeItems">UI が解決したテーマの色の項目（先頭に並べる）。</param>
    /// <param name="sortMode">色名の並び順。</param>
    /// <returns>一覧に並べる項目（テーマの色 → 色名）。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="themeItems"/> が null の場合。</exception>
    public static IReadOnlyList<ColorSelectorItem> CreateItems(IReadOnlyList<ColorSelectorItem> themeItems, ColorSortMode sortMode)
    {
        ArgumentNullException.ThrowIfNull(themeItems);

        var items = new List<ColorSelectorItem>(themeItems.Count + s_namedItemsByHue.Count);
        items.AddRange(themeItems);
        items.AddRange(GetNamedItems(sortMode));
        return items;
    }

    /// <summary>表示の設定と項目から、一覧に出すタブを作る（代表色のタブは出さない）。</summary>
    /// <param name="showCustomTabs">カスタム タブを表示するかどうか。</param>
    /// <param name="showThemeColorTab">「テーマ」タブを表示するかどうか。</param>
    /// <param name="showNamedColorTab">「色名」タブを表示するかどうか。</param>
    /// <param name="showPickerTab">「Picker」タブを表示するかどうか。</param>
    /// <param name="items">一覧に並べる項目（テーマの色）。</param>
    /// <param name="customTabs">利用者が追加するタブ。</param>
    /// <returns>表示するタブ。 中身の無いタブは含めない。</returns>
    public static IReadOnlyList<ColorSelectorTabSpec> CreateTabs(
        bool showCustomTabs,
        bool showThemeColorTab,
        bool showNamedColorTab,
        bool showPickerTab,
        IReadOnlyList<ColorSelectorItem> items,
        IReadOnlyList<ColorSelectorCustomTab> customTabs)
        => CreateTabs(
            showCustomTabs,
            showThemeColorTab,
            showNamedColorTab,
            showPickerTab,
            items,
            customTabs,
            showRepresentativeTab: false,
            representativeViewMode: ColorSelectorViewMode.SwatchGrid,
            namedViewMode: ColorSelectorViewMode.List);

    /// <summary>表示の設定、表示モード、項目から一覧に出すタブを作る。</summary>
    /// <param name="showCustomTabs">カスタム タブを表示するかどうか。</param>
    /// <param name="showThemeColorTab">「テーマ」タブを表示するかどうか。</param>
    /// <param name="showNamedColorTab">「色名」タブを表示するかどうか。</param>
    /// <param name="showPickerTab">「Picker」タブを表示するかどうか。</param>
    /// <param name="items">一覧に並べる項目（テーマの色）。</param>
    /// <param name="customTabs">利用者が追加するタブ。</param>
    /// <param name="showRepresentativeTab">「代表」タブを表示するかどうか。</param>
    /// <param name="representativeViewMode">「代表」タブの表示モード。</param>
    /// <param name="namedViewMode">「色名」タブの表示モード。</param>
    /// <param name="namedSortMode">色名の並び順。</param>
    /// <returns>表示するタブ。 中身の無いタブは含めない。</returns>
    /// <remarks>
    /// <b>並びは「カスタム → 代表 → 色名 → テーマ → Picker」</b>である（カスタム タブは設定で追加した順に先頭へ置く）。<br/>
    /// <b>中身の無いタブは作らない</b>: 表示の設定が有効でも、項目が空のタブは一覧へ出さない。<br/>
    /// <b>コントロールを作らずに検証できる形にする</b>: タブの決め方はこの純粋関数が単一所有する。
    /// </remarks>
    public static IReadOnlyList<ColorSelectorTabSpec> CreateTabs(
        bool showCustomTabs,
        bool showThemeColorTab,
        bool showNamedColorTab,
        bool showPickerTab,
        IReadOnlyList<ColorSelectorItem> items,
        IReadOnlyList<ColorSelectorCustomTab> customTabs,
        bool showRepresentativeTab,
        ColorSelectorViewMode representativeViewMode,
        ColorSelectorViewMode namedViewMode,
        ColorSortMode namedSortMode = ColorSortMode.ByHue)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(customTabs);

        var tabs = new List<ColorSelectorTabSpec>();

        if (showCustomTabs)
        {
            AddCustomTabs(tabs, customTabs);
        }

        if (showRepresentativeTab && s_representativeRows.Count > 0)
        {
            var gridColumns = s_representativeRows.Max(static row => row.Count);
            var columns = representativeViewMode == ColorSelectorViewMode.SwatchGrid ? gridColumns : 0;
            tabs.Add(new ColorSelectorTabSpec(RepresentativeTitle, ColorSelectorTabKeys.Representative, columns, s_representativeItems, Rows: s_representativeRows));
        }

        if (showNamedColorTab)
        {
            var named = GetNamedItems(namedSortMode);
            if (named.Count > 0)
            {
                var columns = namedViewMode == ColorSelectorViewMode.SwatchGrid ? ColorSelectorMetrics.TileSwatchColumns : 0;
                tabs.Add(new ColorSelectorTabSpec(NamedTitle, ColorSelectorTabKeys.Named, columns, named));
            }
        }

        if (showThemeColorTab)
        {
            var theme = items.Where(static item => item.Category == ColorSelectorCategory.Theme).ToList();
            if (theme.Count > 0)
            {
                tabs.Add(new ColorSelectorTabSpec(ThemeTitle, ColorSelectorTabKeys.Theme, 0, theme));
            }
        }

        if (showPickerTab)
        {
            tabs.Add(s_pickerTab);
        }

        return tabs;
    }

    /// <summary>表示モードをタブへ反映し、表示を作り直せるタブ定義を返す。</summary>
    /// <param name="tab">元のタブ定義。</param>
    /// <param name="mode">リスト表示またはタイル表示。</param>
    /// <returns>列数を反映したタブ定義。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tab"/> が null の場合。</exception>
    public static ColorSelectorTabSpec ResolveTabForViewMode(
        ColorSelectorTabSpec tab,
        ColorSelectorViewMode mode)
    {
        ArgumentNullException.ThrowIfNull(tab);

        var columns = mode == ColorSelectorViewMode.List
            ? 0
            : tab.Columns > 0
                ? tab.Columns
                : tab.HasRows
                    ? tab.GridColumns
                    : ColorSelectorMetrics.TileSwatchColumns;
        return tab.WithColumns(columns);
    }

    /// <summary>入力欄へ出す文字列を決める（カスタム タブの色名を優先する）。</summary>
    /// <param name="normalized">保存値（<c>#AARRGGBB</c>）。</param>
    /// <param name="format">入力欄の表記（<see cref="ColorTextFormat"/>）。</param>
    /// <param name="customTabs">利用者が追加したタブ（色名の出所）。</param>
    /// <returns>表示する文字列。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="customTabs"/> が null の場合。</exception>
    /// <remarks>
    /// <b>色コードだけを見比べなくても意図した色かどうかが分かる</b>: 利用者が付けた名前（例: 枠線の赤）で表示する。<br/>
    /// 不透明度があるときは色名へ <c>+{n}%</c> を足す（色名だけでは不透明度が伝わらない）。
    /// </remarks>
    public static string FormatDisplayText(
        string normalized, ColorTextFormat format, IReadOnlyList<ColorSelectorCustomTab> customTabs)
    {
        ArgumentNullException.ThrowIfNull(customTabs);

        if (format == ColorTextFormat.NameWithAlpha && ResolveCustomName(normalized, customTabs) is { } name)
        {
            // 不透明度は書かれた値とアルファの両方を見る（規則は ColorString が単一所有する）
            return ColorString.FormatWithName(normalized, name);
        }

        return ColorString.ToText(normalized, format);
    }

    /// <summary>2 つの色文字列が同じカラーコード（不透明度を含む）を表すかを調べる。</summary>
    /// <param name="left">比較する色文字列（例: <c>Red</c> / <c>#80FF0000</c> / <c>Red+50%</c>）。 null 可。</param>
    /// <param name="right">比較する色文字列。 null 可。</param>
    /// <returns>どちらも解析でき、ARGB が一致する場合は <see langword="true"/>。</returns>
    public static bool IsSameColor(string? left, string? right)
    {
        if (!ColorString.TryParse(left, out var a, out _) || !ColorString.TryParse(right, out var b, out _))
        {
            return false;
        }

        return a.A == b.A && a.R == b.R && a.G == b.G && a.B == b.B;
    }

    /// <summary>入力欄のツールチップに表示する文字列（<c>#AARRGGBB （表示色名+n%）</c>）を組み立てる。</summary>
    /// <param name="color">現在の色（保存値）。 null 可。</param>
    /// <param name="tabs">一覧のタブ定義（表示色名の出所）。</param>
    /// <returns>
    /// 不透明度も含むカラーコードと表示色名。 同じカラーコードを複数のタブが定義している場合は
    /// 表示色名を「, 」区切りで列挙する。
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="tabs"/> が null の場合。</exception>
    /// <remarks>
    /// <b>表示色名はタブの定義を優先する</b>: 利用者が付けた名前やテーマの名前をそのまま使う。<br/>
    /// 同じ表示色名は重複して列挙しない。 どのタブにも無い色は
    /// <see cref="ColorString.FormatWithName"/> の画面表示（色名またはカラーコード）を使う。
    /// </remarks>
    public static string FormatColorToolTip(string? color, IReadOnlyList<ColorSelectorTabSpec> tabs)
    {
        ArgumentNullException.ThrowIfNull(tabs);

        var hex = ColorString.ToArgbHex(color);
        var names = new List<string>();
        foreach (var tab in tabs)
        {
            if (tab is null)
            {
                continue;
            }

            foreach (var item in tab.Items)
            {
                if (item is null || !IsSameColor(item.Value, hex))
                {
                    continue;
                }

                var name = ColorString.FormatWithName(hex, item.Label);
                if (!names.Contains(name, StringComparer.Ordinal))
                {
                    names.Add(name);
                }
            }
        }

        if (names.Count > 0)
        {
            return $"{hex} （{string.Join(", ", names)}）";
        }

        var fallback = ColorString.FormatWithName(hex, null);
        return string.Equals(fallback, hex, StringComparison.OrdinalIgnoreCase) ? hex : $"{hex} （{fallback}）";
    }

    /// <summary>色に一致するカスタム タブの色名を探す。</summary>
    /// <param name="normalized">保存値（<c>#AARRGGBB</c>）。</param>
    /// <param name="customTabs">利用者が追加したタブ。</param>
    /// <returns>見つかった色名。 無い場合は <see langword="null"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="customTabs"/> が null の場合。</exception>
    /// <remarks>
    /// <b>値は色として比べる</b>: 登録が色コードでも色名でも同じ色なら一致させる（文字列の一致では
    /// <c>Red</c> と <c>#FFFF0000</c> が別物になる）。
    /// </remarks>
    public static string? ResolveCustomName(string normalized, IReadOnlyList<ColorSelectorCustomTab> customTabs)
    {
        ArgumentNullException.ThrowIfNull(customTabs);
        if (!ColorString.TryParse(normalized, out var target, out _))
        {
            return null;
        }

        foreach (var tab in customTabs)
        {
            if (tab is null)
            {
                continue;
            }

            foreach (var entry in tab.Colors)
            {
                if (entry is null || string.IsNullOrWhiteSpace(entry.Value))
                {
                    continue;
                }

                if (ColorString.TryParse(entry.Value, out var candidate, out _)
                    && candidate.R == target.R && candidate.G == target.G && candidate.B == target.B)
                {
                    return entry.Name;
                }
            }
        }

        return null;
    }

    /// <summary>利用者が付けた色名（カスタム タブの名前）を保存値へ解決する。</summary>
    /// <param name="text">入力された色名。</param>
    /// <param name="customTabs">利用者が追加したタブ。</param>
    /// <returns>解決した保存値。 見つからない場合は <see langword="null"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="customTabs"/> が null の場合。</exception>
    /// <remarks>
    /// <b>名前の照合は大文字小文字を無視する</b>: 手で打ち直しても同じ色として扱う。<br/>
    /// 値は登録された保存値をそのまま返し、解釈はコアへ任せる。
    /// </remarks>
    public static string? ResolveCustomNameValue(string? text, IReadOnlyList<ColorSelectorCustomTab> customTabs)
    {
        ArgumentNullException.ThrowIfNull(customTabs);
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var trimmed = text.Trim();
        foreach (var tab in customTabs)
        {
            if (tab is null)
            {
                continue;
            }

            foreach (var entry in tab.Colors)
            {
                if (entry is null || string.IsNullOrWhiteSpace(entry.Value))
                {
                    continue;
                }

                if (string.Equals(entry.Name, trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    return entry.Value;
                }
            }
        }

        return null;
    }

    /// <summary>一覧で項目を選んだときの適用の計画を作る。</summary>
    /// <param name="item">選んだ項目。</param>
    /// <returns>適用の計画（テーマの色は識別子を覚え、確定を通知する）。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="item"/> が null の場合。</exception>
    public static ColorSelectorApplyPlan PlanItemSelection(ColorSelectorItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return new(item.Value, item.ThemeKey, RaiseApplied: true);
    }

    /// <summary>カラーピッカーで確定したときの適用の計画を作る。</summary>
    /// <param name="value">確定した色（<c>#AARRGGBB</c>）。</param>
    /// <returns>適用の計画（テーマの色ではないため識別子は無く、確定を通知する）。</returns>
    public static ColorSelectorApplyPlan PlanPickerSelection(string? value)
        => new(value, ThemeKey: null, RaiseApplied: true);

    /// <summary>カラーピッカーのリアルタイム変更に対する適用計画を作る。</summary>
    /// <param name="value">変更された色（<c>#AARRGGBB</c>）。</param>
    /// <returns>確定通知を出さず、選択値だけを反映する計画。</returns>
    public static ColorSelectorApplyPlan PlanPickerRealtimeSelection(string? value)
        => new(value, ThemeKey: null, RaiseApplied: false);

    /// <summary>カスタム タブを一覧のタブ定義へ追加する。</summary>
    /// <param name="tabs">追加先。</param>
    /// <param name="customTabs">利用者が追加するタブ。</param>
    private static void AddCustomTabs(List<ColorSelectorTabSpec> tabs, IReadOnlyList<ColorSelectorCustomTab> customTabs)
    {
        foreach (var custom in customTabs)
        {
            if (custom is null)
            {
                continue;
            }

            if (custom.Rows.Count > 0)
            {
                var customRows = new List<IReadOnlyList<ColorSelectorItem>>();
                foreach (var row in custom.Rows)
                {
                    if (row is null)
                    {
                        continue;
                    }

                    var rowItems = row
                        .Where(static color => color is not null && !string.IsNullOrWhiteSpace(color.Value))
                        .Select(static color => new ColorSelectorItem(color.Name, color.Value, ColorSelectorCategory.Custom))
                        .ToList();
                    if (rowItems.Count > 0)
                    {
                        customRows.Add(rowItems);
                    }
                }

                if (customRows.Count > 0)
                {
                    var flatItems = customRows.SelectMany(static row => row).ToList();
                    tabs.Add(new ColorSelectorTabSpec(
                        custom.Title,
                        CustomKeyPrefix + custom.Title,
                        customRows.Max(static row => row.Count),
                        flatItems,
                        Rows: customRows));
                }

                continue;
            }

            if (custom.Colors.Count == 0)
            {
                continue;
            }

            var entries = custom.Colors
                .Where(static color => color is not null && !string.IsNullOrWhiteSpace(color.Value))
                .Select(static color => new ColorSelectorItem(color.Name, color.Value, ColorSelectorCategory.Custom))
                .ToList();
            if (entries.Count > 0)
            {
                tabs.Add(new ColorSelectorTabSpec(custom.Title, CustomKeyPrefix + custom.Title, custom.Columns, entries));
            }
        }
    }
}
