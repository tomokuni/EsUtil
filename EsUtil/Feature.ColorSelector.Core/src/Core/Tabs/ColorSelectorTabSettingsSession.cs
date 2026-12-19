namespace EsUtil.Feature.ColorSelector.Core.Tabs;

/// <summary>コントロール 1 つ分のタブ設定（インスタンス固有の設定・<c>Tag</c> ごとの共有設定の購読・変更の適用）を扱うセッション。</summary>
/// <remarks>
/// <b><c>Tag</c> が <see langword="null"/> の場合は共有しない</b>: インスタンス固有の設定を使う。<br/>
/// <b>変更は共有ストアへ書き込む前に生の設定として適用する</b>: 正規化は各コントロールの利用可能なタブへ当てはめる
/// <see cref="ColorSelectorPresenter"/> の処理が行う。 自分自身の変更で購読の通知が届いても
/// <see cref="ColorSelectorTabSettingsSession"/> が無視する。<br/>
/// <b>購読は弱参照で保持される</b>: 共有ストアへは本セッションを購読者として渡す（コントロールの破棄を妨げない）。
/// </remarks>
public sealed class ColorSelectorTabSettingsSession : IDisposable
{
    private readonly Action _onSharedSettingsChanged;
    private ColorSelectorTabSettings _local = ColorSelectorTabSettings.Empty;
    private IDisposable? _subscription;
    private object? _subscribedTag;
    private bool _changingOwn;
    private bool _disposed;

    /// <summary>セッションを作る。</summary>
    /// <param name="onSharedSettingsChanged">同じ <c>Tag</c> の別のコントロールが共有設定を変えたときに呼ぶ処理。</param>
    /// <exception cref="ArgumentNullException"><paramref name="onSharedSettingsChanged"/> が null の場合。</exception>
    public ColorSelectorTabSettingsSession(Action onSharedSettingsChanged)
    {
        ArgumentNullException.ThrowIfNull(onSharedSettingsChanged);
        _onSharedSettingsChanged = onSharedSettingsChanged;
    }

    /// <summary><c>Tag</c> に合わせて共有設定の購読を張り直す。</summary>
    /// <param name="tag">共有のキー（コントロールの <c>Tag</c>）。 <see langword="null"/> の場合は共有しない。</param>
    public void UpdateTag(object? tag)
    {
        if (Equals(_subscribedTag, tag))
        {
            return;
        }

        _subscription?.Dispose();
        _subscription = null;
        _subscribedTag = tag;
        if (tag is not null)
        {
            _subscription = ColorSelectorTabSettingsStore.Subscribe(
                tag,
                this,
                static (owner, _) => ((ColorSelectorTabSettingsSession)owner).OnStoreChanged());
        }
    }

    /// <summary>利用可能なタブへ当てはめた実効設定を取得する。</summary>
    /// <param name="tag">共有のキー（コントロールの <c>Tag</c>）。</param>
    /// <param name="availableTabs">利用可能なタブ。</param>
    /// <param name="baselineOrder">API が指定する基準の並び順。</param>
    /// <returns>正規化した実効設定。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="availableTabs"/> が null の場合。</exception>
    public ColorSelectorTabSettings Normalize(
        object? tag,
        IReadOnlyList<ColorSelectorTabSpec> availableTabs,
        IReadOnlyList<string>? baselineOrder)
    {
        ArgumentNullException.ThrowIfNull(availableTabs);
        UpdateTag(tag);
        return GetRaw(tag).Normalize(availableTabs, baselineOrder);
    }

    /// <summary>タブの表示・非表示を変えて生の設定へ適用する。</summary>
    /// <param name="tag">共有のキー（コントロールの <c>Tag</c>）。</param>
    /// <param name="key">タブの識別子。</param>
    /// <param name="isVisible">表示する場合は <see langword="true"/>。</param>
    /// <param name="availableTabs">このコントロールの利用可能なタブ。</param>
    /// <param name="baselineOrder">API が指定する基準の並び順。</param>
    /// <returns>変更結果。 設定が変わらない場合は <see langword="null"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="key"/> または <paramref name="availableTabs"/> が null の場合。</exception>
    public ColorSelectorTabSettingsChange? SetVisibility(
        object? tag,
        string key,
        bool isVisible,
        IReadOnlyList<ColorSelectorTabSpec> availableTabs,
        IReadOnlyList<string>? baselineOrder)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(availableTabs);
        UpdateTag(tag);

        var raw = GetRaw(tag);
        var next = raw.WithVisibility(key, isVisible, availableTabs);
        if (ReferenceEquals(next, raw))
        {
            return null;
        }

        var beforeText = raw.Normalize(availableTabs, baselineOrder).ToString();
        var afterText = next.Normalize(availableTabs, baselineOrder).ToString();
        var shouldLog = !string.Equals(beforeText, afterText, StringComparison.Ordinal);
        ApplyRaw(tag, next);
        return new ColorSelectorTabSettingsChange(next, shouldLog ? beforeText : null, shouldLog ? afterText : null);
    }

    /// <summary>タブの並び順を変えて生の設定へ適用する。</summary>
    /// <param name="tag">共有のキー（コントロールの <c>Tag</c>）。</param>
    /// <param name="orderedKeys">並べ替え後のタブの識別子の並び。</param>
    /// <param name="availableTabs">このコントロールの利用可能なタブ。</param>
    /// <param name="baselineOrder">API が指定する基準の並び順。</param>
    /// <returns>変更結果。 設定が変わらない場合・実効値が変わらない場合は <see langword="null"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="orderedKeys"/> または <paramref name="availableTabs"/> が null の場合。</exception>
    public ColorSelectorTabSettingsChange? SetOrder(
        object? tag,
        IReadOnlyList<string> orderedKeys,
        IReadOnlyList<ColorSelectorTabSpec> availableTabs,
        IReadOnlyList<string>? baselineOrder)
    {
        ArgumentNullException.ThrowIfNull(orderedKeys);
        ArgumentNullException.ThrowIfNull(availableTabs);
        UpdateTag(tag);

        var raw = GetRaw(tag);
        var next = raw.WithOrder(orderedKeys, availableTabs);
        if (ReferenceEquals(next, raw))
        {
            return null;
        }

        var beforeText = raw.Normalize(availableTabs, baselineOrder).ToString();
        var afterText = next.Normalize(availableTabs, baselineOrder).ToString();
        if (string.Equals(beforeText, afterText, StringComparison.Ordinal))
        {
            return null;
        }

        ApplyRaw(tag, next);
        return new ColorSelectorTabSettingsChange(next, beforeText, afterText);
    }

    /// <summary>タブの表示・非表示と並び順を丸ごと差し替えて生の設定へ適用する。</summary>
    /// <param name="tag">共有のキー（コントロールの <c>Tag</c>）。</param>
    /// <param name="settings">差し替える設定。</param>
    /// <param name="availableTabs">このコントロールの利用可能なタブ。</param>
    /// <param name="baselineOrder">API が指定する基準の並び順。</param>
    /// <returns>変更結果。 生の設定が変わらない場合は <see langword="null"/>。 実効値が変わらない場合は <see cref="ColorSelectorTabSettingsChange.ShouldLog"/> が <see langword="false"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> または <paramref name="availableTabs"/> が null の場合。</exception>
    public ColorSelectorTabSettingsChange? SetSettings(
        object? tag,
        ColorSelectorTabSettings settings,
        IReadOnlyList<ColorSelectorTabSpec> availableTabs,
        IReadOnlyList<string>? baselineOrder)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(availableTabs);
        UpdateTag(tag);

        var raw = GetRaw(tag);
        var next = raw.WithSettings(settings, availableTabs);
        if (ReferenceEquals(next, raw))
        {
            return null;
        }

        var beforeText = raw.Normalize(availableTabs, baselineOrder).ToString();
        var afterText = next.Normalize(availableTabs, baselineOrder).ToString();
        var shouldLog = !string.Equals(beforeText, afterText, StringComparison.Ordinal);
        ApplyRaw(tag, next);
        return new ColorSelectorTabSettingsChange(next, shouldLog ? beforeText : null, shouldLog ? afterText : null);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _subscription?.Dispose();
        _subscription = null;
    }

    /// <summary>共有する生の設定（<c>Tag</c> があれば共有ストア、無ければインスタンス固有）を取得する。</summary>
    /// <param name="tag">共有のキー。</param>
    /// <returns>生の設定。</returns>
    private ColorSelectorTabSettings GetRaw(object? tag)
        => tag is null ? _local : ColorSelectorTabSettingsStore.Get(tag);

    /// <summary>共有する生の設定を書き込む（自分自身の変更による通知は無視する）。</summary>
    /// <param name="tag">共有のキー。</param>
    /// <param name="settings">書き込む設定。</param>
    private void ApplyRaw(object? tag, ColorSelectorTabSettings settings)
    {
        _changingOwn = true;
        try
        {
            if (tag is null)
            {
                _local = settings;
            }
            else
            {
                ColorSelectorTabSettingsStore.Set(tag, settings);
            }
        }
        finally
        {
            _changingOwn = false;
        }
    }

    /// <summary>共有ストアの通知を受け取る。</summary>
    private void OnStoreChanged()
    {
        if (_changingOwn)
        {
            return;
        }

        _onSharedSettingsChanged();
    }
}
