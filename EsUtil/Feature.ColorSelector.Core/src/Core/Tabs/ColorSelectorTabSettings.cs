namespace EsUtil.Feature.ColorSelector.Core.Tabs;

/// <summary>一覧のタブの表示・非表示と並び順の利用者設定（UI 非依存）。</summary>
/// <remarks>
/// <b>並びは 1 つだけ持つ</b>: 設定タブに並べる行の順序（非表示のタブを含む）が、そのまま一覧のタブの並び順になる。<br/>
/// <b>表示できるタブが 1 つも無い状態にしない</b>: Picker だけになると一覧を開けず、設定タブへ戻れなくなるため、
/// 最後の色を選べるタブ（Picker 以外）は非表示にできない。<br/>
/// <b>状態を持たない入力は受け取らない</b>: 利用可能なタブに無い識別子は <see cref="Normalize(IReadOnlyList{ColorSelectorTabSpec})"/> が取り除き、
/// 新しく加わったタブは並び順が未設定なら基準の並びへ、設定済みなら末尾へ表示として加える。
/// </remarks>
public sealed class ColorSelectorTabSettings
{
    private readonly ColorSelectorTabSetting[] _entries;

    /// <summary>並び順が利用者によって決められたかどうか。</summary>
    /// <remarks>
    /// <c>false</c> の間は利用可能なタブの既定の並び（カスタム → 代表 → 色名 → テーマ → Picker）または
    /// API が指定する基準の並びを使う。 表示・非表示だけを切り替えた状態でカスタム タブが加わっても、
    /// 既定（または基準）の位置へ並ぶようにするため。
    /// </remarks>
    private readonly bool _orderCustomized;

    /// <summary>何も設定されていない状態。</summary>
    /// <value>空の設定（<see cref="Normalize(IReadOnlyList{ColorSelectorTabSpec})"/> で利用可能なタブをすべて表示として並べた設定になる）。</value>
    public static ColorSelectorTabSettings Empty { get; } = new([], orderCustomized: false);

    /// <summary>指定した並びの設定を作る。</summary>
    /// <param name="entries">タブごとの設定（並びがそのまま順序になる）。</param>
    /// <exception cref="ArgumentNullException"><paramref name="entries"/> が null の場合。</exception>
    /// <remarks>
    /// 同じ識別子が複数ある場合は先頭の 1 つだけを使う。<br/>
    /// 空でない並びを渡した場合は、並び順も利用者が決めたものとして扱う。
    /// </remarks>
    public ColorSelectorTabSettings(IEnumerable<ColorSelectorTabSetting> entries)
        : this(entries, orderCustomized: true)
    {
    }

    /// <summary>並び順の扱いを指定して設定を作る。</summary>
    /// <param name="entries">タブごとの設定。</param>
    /// <param name="orderCustomized">並び順が利用者によって決められたかどうか。</param>
    private ColorSelectorTabSettings(IEnumerable<ColorSelectorTabSetting> entries, bool orderCustomized)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var list = new List<ColorSelectorTabSetting>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            if (entry is not null && seen.Add(entry.Key))
            {
                list.Add(entry);
            }
        }

        _entries = [.. list];
        _orderCustomized = orderCustomized && _entries.Length > 0;
    }

    /// <summary>タブごとの設定（並び順）を取得する。</summary>
    /// <value>表示・非表示の両方を含む、並び順のままの設定。</value>
    public IReadOnlyList<ColorSelectorTabSetting> Entries => _entries;

    /// <summary>利用可能なタブへ合わせた設定を返す。</summary>
    /// <param name="availableTabs">利用可能なタブ（並びは既定の順序）。</param>
    /// <returns>正規化した設定。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="availableTabs"/> が null の場合。</exception>
    public ColorSelectorTabSettings Normalize(IReadOnlyList<ColorSelectorTabSpec> availableTabs)
        => Normalize(availableTabs, baselineOrder: null);

    /// <summary>API が指定する基準の並び順を加えて、利用可能なタブへ合わせた設定を返す。</summary>
    /// <param name="availableTabs">利用可能なタブ（並びは既定の順序）。</param>
    /// <param name="baselineOrder">API が指定する基準の並び順（タブの識別子。 <see langword="null"/> または空なら既定の順序）。 指定しなかったタブは利用可能なタブの順序のまま末尾へ置く。</param>
    /// <returns>正規化した設定。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="availableTabs"/> が null の場合。</exception>
    /// <remarks>
    /// <b>利用可能なタブだけを残す</b>: 消えたタブ（<c>CustomTabs</c> から外した等）は設定から除く。<br/>
    /// <b>並び順が未設定なら基準の並びを使う</b>: 表示・非表示だけを切り替えた状態や未設定の状態では、
    /// 利用者が並べ替えていないため、API の基準の並び（未指定のタブは利用可能なタブの順序）へ入る。<br/>
    /// <b>並び順が設定済みなら利用者の並びを使う</b>: 設定済みの並びを保ち、新しいタブは末尾へ表示として加える。<br/>
    /// <b>表示できるタブが 1 つも無い場合は先頭の色を選べるタブを表示する</b>（Picker 以外を優先する）。
    /// </remarks>
    public ColorSelectorTabSettings Normalize(IReadOnlyList<ColorSelectorTabSpec> availableTabs, IReadOnlyList<string>? baselineOrder)
    {
        ArgumentNullException.ThrowIfNull(availableTabs);
        if (availableTabs.Count == 0)
        {
            return Empty;
        }

        var orderedTabs = OrderTabs(availableTabs, baselineOrder);
        var availableKeys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var tab in availableTabs)
        {
            availableKeys.Add(tab.Key);
        }

        var visibility = new Dictionary<string, bool>(StringComparer.Ordinal);
        foreach (var entry in _entries)
        {
            visibility.TryAdd(entry.Key, entry.IsVisible);
        }

        var list = new List<ColorSelectorTabSetting>(availableTabs.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var orderCustomized = false;
        if (_orderCustomized)
        {
            foreach (var entry in _entries)
            {
                if (availableKeys.Contains(entry.Key) && seen.Add(entry.Key))
                {
                    list.Add(entry);
                    orderCustomized = true;
                }
            }
        }

        foreach (var tab in orderedTabs)
        {
            if (seen.Add(tab.Key))
            {
                list.Add(new ColorSelectorTabSetting(tab.Key, visibility.GetValueOrDefault(tab.Key, true)));
            }
        }

        if (!HasEnoughVisible(list))
        {
            var fallback = list.FindIndex(static entry => !IsPickerKey(entry.Key));
            var index = fallback >= 0 ? fallback : 0;
            list[index] = list[index] with { IsVisible = true };
        }

        return new ColorSelectorTabSettings(list, orderCustomized);
    }

    /// <summary>API の基準の並び順で利用可能なタブを並べる。</summary>
    /// <param name="availableTabs">利用可能なタブ。</param>
    /// <param name="baselineOrder">基準の並び順（識別子）。</param>
    /// <returns>並べ替えたタブ（設定に無い識別子・重複は無視し、指定しなかったタブは元の順序で末尾へ置く）。</returns>
    private static List<ColorSelectorTabSpec> OrderTabs(IReadOnlyList<ColorSelectorTabSpec> availableTabs, IReadOnlyList<string>? baselineOrder)
    {
        if (baselineOrder is null || baselineOrder.Count == 0)
        {
            return [.. availableTabs];
        }

        var byKey = new Dictionary<string, ColorSelectorTabSpec>(StringComparer.Ordinal);
        foreach (var tab in availableTabs)
        {
            byKey.TryAdd(tab.Key, tab);
        }

        var ordered = new List<ColorSelectorTabSpec>(availableTabs.Count);
        var added = new HashSet<string>(StringComparer.Ordinal);
        foreach (var key in baselineOrder)
        {
            if (key is not null && added.Add(key) && byKey.TryGetValue(key, out var tab))
            {
                ordered.Add(tab);
            }
        }

        foreach (var tab in availableTabs)
        {
            if (added.Add(tab.Key))
            {
                ordered.Add(tab);
            }
        }

        return ordered;
    }

    /// <summary>指定したタブの表示・非表示を変えた設定を返す。</summary>
    /// <param name="key">タブの識別子。</param>
    /// <param name="isVisible">表示する場合は <see langword="true"/>。</param>
    /// <returns>変更後の設定。 変更できない場合は同じ設定。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="key"/> が null の場合。</exception>
    /// <remarks>
    /// <b>最後の色を選べるタブは隠せない</b>: Picker だけになると一覧を開けず、設定タブへ戻れなくなるため、
    /// その変更は行わない（同じ設定を返す）。
    /// </remarks>
    public ColorSelectorTabSettings WithVisibility(string key, bool isVisible)
    {
        ArgumentNullException.ThrowIfNull(key);

        var index = IndexOf(key);
        if (index < 0 || _entries[index].IsVisible == isVisible)
        {
            return this;
        }

        var list = new List<ColorSelectorTabSetting>(_entries);
        list[index] = list[index] with { IsVisible = isVisible };
        if (!HasEnoughVisible(list))
        {
            return this;
        }

        return new ColorSelectorTabSettings(list, _orderCustomized);
    }

    /// <summary>利用可能なタブと共有する設定（<c>Tag</c> ごとの設定）で、指定したタブの表示・非表示を変えた設定を返す。</summary>
    /// <param name="key">タブの識別子。</param>
    /// <param name="isVisible">表示する場合は <see langword="true"/>。</param>
    /// <param name="availableTabs">このコントロールの利用可能なタブ（最後の色を選べるタブの判定に使う）。</param>
    /// <returns>変更後の設定。 変更できない場合は同じ設定。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="key"/> または <paramref name="availableTabs"/> が null の場合。</exception>
    /// <remarks>
    /// <b>共有する生の設定として更新する</b>: このコントロールに無いタブの設定はそのまま残し、設定に無いタブは末尾へ加える。
    /// 並び順が未設定の場合は、並び順を未設定のまま保つ（利用可能なタブの既定の並びと API の基準の並びを使い続ける）。<br/>
    /// <b>最後の色を選べるタブは隠せない</b>: <paramref name="availableTabs"/> で正規化した結果で判定する（Picker 以外を優先する）。
    /// </remarks>
    public ColorSelectorTabSettings WithVisibility(string key, bool isVisible, IReadOnlyList<ColorSelectorTabSpec> availableTabs)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(availableTabs);

        var local = Normalize(availableTabs);
        var nextLocal = local.WithVisibility(key, isVisible);
        if (ReferenceEquals(nextLocal, local))
        {
            return this;
        }

        var list = new List<ColorSelectorTabSetting>(_entries.Length + 1);
        var found = false;
        foreach (var entry in _entries)
        {
            if (string.Equals(entry.Key, key, StringComparison.Ordinal))
            {
                list.Add(entry with { IsVisible = isVisible });
                found = true;
            }
            else
            {
                list.Add(entry);
            }
        }

        if (!found)
        {
            list.Add(new ColorSelectorTabSetting(key, isVisible));
        }

        return new ColorSelectorTabSettings(list, _orderCustomized);
    }

    /// <summary>利用可能なタブと共有する設定（<c>Tag</c> ごとの設定）で、利用可能なタブを指定した並びへ並べ替えた設定を返す。</summary>
    /// <param name="orderedKeys">並べたいタブの識別子（列挙した順がそのまま並びになる）。</param>
    /// <param name="availableTabs">このコントロールの利用可能なタブ。</param>
    /// <returns>並べ替えた設定（利用者の並びとして扱う）。 並びが変わらない場合は同じ設定。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="orderedKeys"/> または <paramref name="availableTabs"/> が null の場合。</exception>
    /// <remarks>
    /// <b>共有する生の設定として更新する</b>: このコントロールに無いタブの設定は、並びの末尾へ元の表示状態のまま残す。<br/>
    /// 指定しなかった利用可能なタブは、正規化した並びのまま末尾へ置く。
    /// </remarks>
    public ColorSelectorTabSettings WithOrder(IReadOnlyList<string> orderedKeys, IReadOnlyList<ColorSelectorTabSpec> availableTabs)
    {
        ArgumentNullException.ThrowIfNull(orderedKeys);
        ArgumentNullException.ThrowIfNull(availableTabs);

        var local = Normalize(availableTabs);
        var ordered = local.WithOrder(orderedKeys);
        var availableKeys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var tab in availableTabs)
        {
            availableKeys.Add(tab.Key);
        }

        var list = new List<ColorSelectorTabSetting>(ordered._entries.Length + _entries.Length);
        list.AddRange(ordered._entries);
        foreach (var entry in _entries)
        {
            if (!availableKeys.Contains(entry.Key))
            {
                list.Add(entry);
            }
        }

        if (list.Count == 0)
        {
            return this;
        }

        var result = new ColorSelectorTabSettings(list, orderCustomized: true);
        return _orderCustomized && EntriesEqual(result._entries, _entries) ? this : result;
    }

    /// <summary>このコントロールの利用可能なタブについて、表示・非表示と並び順を丸ごと差し替えた生の設定を返す。</summary>
    /// <param name="settings">差し替える設定。</param>
    /// <param name="availableTabs">このコントロールの利用可能なタブ。</param>
    /// <returns>差し替えた生の設定。 生の設定が変わらない場合は同じ設定。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> または <paramref name="availableTabs"/> が null の場合。</exception>
    /// <remarks>
    /// <b>利用可能なタブへ正規化してから差し替える</b>: 指定に無い利用可能なタブは表示として加え、色を選べるタブが
    /// すべて非表示になる指定は最初の 1 つを表示へ戻します。<br/>
    /// <b>このコントロールに無いタブの設定は残す</b>: 同じ <c>Tag</c> を共有する別のコントロールのタブを消しません。<br/>
    /// <b>並び順の扱いは指定の設定に従う</b>: <see cref="Empty"/> を指定すると並び順は未設定へ戻ります。
    /// </remarks>
    internal ColorSelectorTabSettings WithSettings(ColorSelectorTabSettings settings, IReadOnlyList<ColorSelectorTabSpec> availableTabs)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(availableTabs);

        var desired = settings.Normalize(availableTabs);
        var availableKeys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var tab in availableTabs)
        {
            availableKeys.Add(tab.Key);
        }

        var list = new List<ColorSelectorTabSetting>(desired._entries.Length + _entries.Length);
        list.AddRange(desired._entries);
        foreach (var entry in _entries)
        {
            if (!availableKeys.Contains(entry.Key))
            {
                list.Add(entry);
            }
        }

        var result = new ColorSelectorTabSettings(list, desired._orderCustomized);
        return result._orderCustomized == _orderCustomized && EntriesEqual(result._entries, _entries) ? this : result;
    }

    /// <summary>2 つの並びが同じ内容か（順序・表示状態とも）を判定する。</summary>
    /// <param name="left">左の並び。</param>
    /// <param name="right">右の並び。</param>
    /// <returns>同じ場合は <see langword="true"/>。</returns>
    private static bool EntriesEqual(ColorSelectorTabSetting[] left, ColorSelectorTabSetting[] right)
    {
        if (left.Length != right.Length)
        {
            return false;
        }

        for (var i = 0; i < left.Length; i++)
        {
            if (!left[i].Equals(right[i]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>指定したタブを指定した位置へ移動した設定を返す。</summary>
    /// <param name="key">移動するタブの識別子。</param>
    /// <param name="targetIndex">移動先の位置（0 始まり。 範囲外は端へ丸める）。</param>
    /// <returns>移動後の設定。 識別子が無い場合・同じ位置の場合は同じ設定。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="key"/> が null の場合。</exception>
    public ColorSelectorTabSettings Move(string key, int targetIndex)
    {
        ArgumentNullException.ThrowIfNull(key);

        var source = IndexOf(key);
        if (source < 0 || _entries.Length == 0)
        {
            return this;
        }

        var target = Math.Clamp(targetIndex, 0, _entries.Length - 1);
        if (source == target)
        {
            return this;
        }

        var list = new List<ColorSelectorTabSetting>(_entries);
        var item = list[source];
        list.RemoveAt(source);
        list.Insert(target, item);
        return new ColorSelectorTabSettings(list, orderCustomized: true);
    }

    /// <summary>指定した並び順へ並べ替えた設定を返す。</summary>
    /// <param name="orderedKeys">並べたいタブの識別子（列挙した順がそのまま並びになる）。</param>
    /// <returns>並べ替えた設定。 並びが変わらない場合は同じ設定。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="orderedKeys"/> が null の場合。</exception>
    /// <remarks>
    /// <b>指定しなかったタブは元の並びのまま末尾へ置く</b>: ドラッグで行の並びを入れ替えた結果を当てはめる用途で使う。<br/>
    /// 設定に無い識別子は無視する。
    /// </remarks>
    public ColorSelectorTabSettings WithOrder(IReadOnlyList<string> orderedKeys)
    {
        ArgumentNullException.ThrowIfNull(orderedKeys);

        var list = new List<ColorSelectorTabSetting>(_entries.Length);
        var added = new HashSet<string>(StringComparer.Ordinal);
        foreach (var key in orderedKeys)
        {
            if (key is not null && added.Add(key) && IndexOf(key) is var index and >= 0)
            {
                list.Add(_entries[index]);
            }
        }

        foreach (var entry in _entries)
        {
            if (added.Add(entry.Key))
            {
                list.Add(entry);
            }
        }

        if (list.Count == _entries.Length)
        {
            var same = true;
            for (var i = 0; i < list.Count; i++)
            {
                if (!string.Equals(list[i].Key, _entries[i].Key, StringComparison.Ordinal))
                {
                    same = false;
                    break;
                }
            }

            if (same)
            {
                return this;
            }
        }

        return list.Count == 0 ? this : new ColorSelectorTabSettings(list, orderCustomized: true);
    }

    /// <summary>利用可能なタブへ設定を当てはめ、表示するタブを並び順に返す。</summary>
    /// <param name="availableTabs">利用可能なタブ（並びは既定の順序）。</param>
    /// <returns>表示するタブ（設定の並び順）。 非表示のタブは含めない。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="availableTabs"/> が null の場合。</exception>
    public IReadOnlyList<ColorSelectorTabSpec> Apply(IReadOnlyList<ColorSelectorTabSpec> availableTabs)
        => Apply(availableTabs, baselineOrder: null);

    /// <summary>API が指定する基準の並び順を加えて、表示するタブを並び順に返す。</summary>
    /// <param name="availableTabs">利用可能なタブ（並びは既定の順序）。</param>
    /// <param name="baselineOrder">API が指定する基準の並び順（タブの識別子）。</param>
    /// <returns>表示するタブ（設定の並び順）。 非表示のタブは含めない。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="availableTabs"/> が null の場合。</exception>
    public IReadOnlyList<ColorSelectorTabSpec> Apply(IReadOnlyList<ColorSelectorTabSpec> availableTabs, IReadOnlyList<string>? baselineOrder)
    {
        ArgumentNullException.ThrowIfNull(availableTabs);

        var normalized = Normalize(availableTabs, baselineOrder);
        var byKey = new Dictionary<string, ColorSelectorTabSpec>(StringComparer.Ordinal);
        foreach (var tab in availableTabs)
        {
            byKey.TryAdd(tab.Key, tab);
        }

        var result = new List<ColorSelectorTabSpec>(normalized._entries.Length);
        foreach (var entry in normalized._entries)
        {
            if (entry.IsVisible && byKey.TryGetValue(entry.Key, out var tab))
            {
                result.Add(tab);
            }
        }

        return result;
    }

    /// <summary>タブの設定を 1 行の文字列にする（ログ用）。</summary>
    /// <returns><c>代表=表示, 色名=非表示</c> の形の文字列。</returns>
    public override string ToString()
        => string.Join(", ", _entries.Select(static entry => $"{entry.Key}={(entry.IsVisible ? "表示" : "非表示")}"));

    /// <summary>識別子から設定の位置を探す。</summary>
    /// <param name="key">タブの識別子。</param>
    /// <returns>見つかった位置。 無い場合は -1。</returns>
    private int IndexOf(string key)
    {
        for (var i = 0; i < _entries.Length; i++)
        {
            if (string.Equals(_entries[i].Key, key, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>色を選べるタブ（Picker 以外）が 1 つ以上表示されるかを判定する。</summary>
    /// <param name="entries">判定する設定の並び。</param>
    /// <returns>表示できるタブが残る場合は <see langword="true"/>。</returns>
    /// <remarks>色を選べるタブが 1 つも無い構成（Picker だけを表示できる場合）は、表示のタブが残ることで判定する。</remarks>
    private static bool HasEnoughVisible(List<ColorSelectorTabSetting> entries)
    {
        var hasColorTab = false;
        var hasVisibleColorTab = false;
        foreach (var entry in entries)
        {
            if (IsPickerKey(entry.Key))
            {
                continue;
            }

            hasColorTab = true;
            if (entry.IsVisible)
            {
                hasVisibleColorTab = true;
            }
        }

        return hasColorTab
            ? hasVisibleColorTab
            : entries.Exists(static entry => entry.IsVisible);
    }

    /// <summary>識別子がカラーピッカーのタブのものかを判定する。</summary>
    /// <param name="key">タブの識別子。</param>
    /// <returns>カラーピッカーのタブの場合は <see langword="true"/>。</returns>
    private static bool IsPickerKey(string key) => string.Equals(key, ColorSelectorTabKeys.Picker, StringComparison.Ordinal);
}
