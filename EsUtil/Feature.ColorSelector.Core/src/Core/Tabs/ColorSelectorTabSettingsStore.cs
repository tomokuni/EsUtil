namespace EsUtil.Feature.ColorSelector.Core.Tabs;

/// <summary>タブの表示・非表示と並び順の設定をグループ（<c>group</c>）ごとにプロセス内で共有するストア。</summary>
/// <remarks>
/// <b>同じグループのコントロールで共有する</b>: グループは文字列で、<see cref="StringComparer.Ordinal"/> で比較する（大文字小文字を区別する）。<br/>
/// <b><see langword="null"/> のグループは共有しない</b>: <see cref="Get"/> は <see cref="ColorSelectorTabSettings.Empty"/> を返し、
/// <see cref="Set"/> は何もしない（コントロールはインスタンス固有の設定を使う）。<br/>
/// <b>生の設定を保持する</b>: コントロールごとに利用可能なタブが異なるため、ここでは正規化しない。
/// 各コントロールが <see cref="ColorSelectorTabSettings.Normalize(IReadOnlyList{ColorSelectorTabSpec}, IReadOnlyList{string}?)"/> で
/// 自分の利用可能なタブへ当てはめて使う。<br/>
/// <b>スレッド安全</b>: 設定の読み書きと購読の管理はロックで保護する。 購読者への通知は直列化し、設定を更新した順に届ける（並行する変更で古い設定が後から届かないようにする）。<br/>
/// <b>永続化しない</b>: プロセスが終了すると消える。
/// </remarks>
public static class ColorSelectorTabSettingsStore
{
    private static readonly Lock s_gate = new();

    /// <summary>購読者への通知を直列化するロック（同じグループへの並行な変更で通知順が逆転しないようにする）。</summary>
    /// <remarks><see cref="s_gate"/> の外側で取得する（取得順は <see cref="s_notifyGate"/> → <see cref="s_gate"/> の一方向に保つ）。</remarks>
    private static readonly Lock s_notifyGate = new();
    private static readonly Dictionary<string, ColorSelectorTabSettings> s_settings = new(StringComparer.Ordinal);
    private static readonly List<Subscription> s_subscriptions = [];

    /// <summary>指定したグループの共有設定を取得する。</summary>
    /// <param name="group">共有のグループ（文字列。 大文字小文字を区別する）。 <see langword="null"/> の場合は <see cref="ColorSelectorTabSettings.Empty"/>。</param>
    /// <returns>共有設定。 未設定の場合は <see cref="ColorSelectorTabSettings.Empty"/>。</returns>
    public static ColorSelectorTabSettings Get(string? group)
    {
        if (group is null)
        {
            return ColorSelectorTabSettings.Empty;
        }

        lock (s_gate)
        {
            return s_settings.TryGetValue(group, out var settings) ? settings : ColorSelectorTabSettings.Empty;
        }
    }

    /// <summary>指定したグループの共有設定を設定し、そのグループを購読しているコントロールへ通知する。</summary>
    /// <param name="group">共有のグループ（文字列。 大文字小文字を区別する）。 <see langword="null"/> の場合は何もしない。</param>
    /// <param name="settings">設定する生の設定。</param>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> が null の場合。</exception>
    public static void Set(string? group, ColorSelectorTabSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (group is null)
        {
            return;
        }

        lock (s_notifyGate)
        {
            List<(object Target, Action<object, ColorSelectorTabSettings> Callback)>? notify;
            lock (s_gate)
            {
                if (s_settings.TryGetValue(group, out var current) && ReferenceEquals(current, settings))
                {
                    return;
                }

                s_settings[group] = settings;
                notify = CollectSubscribers(group);
            }

            Notify(notify, settings);
        }
    }

    /// <summary>指定したグループの共有設定の変更を購読する。</summary>
    /// <param name="group">共有のグループ（文字列。 大文字小文字を区別する）。 <see langword="null"/> の場合は通知しない。</param>
    /// <param name="subscriber">購読者（弱参照で保持する。 購読者の破棄を妨げない）。</param>
    /// <param name="onChanged">設定が変わったときに購読者と新しい設定を受け取る処理。 購読者を直接捕まえず、引数で受け取ること。</param>
    /// <returns>購読を解除するために破棄するオブジェクト。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="subscriber"/> または <paramref name="onChanged"/> が null の場合。</exception>
    public static IDisposable Subscribe(string? group, object subscriber, Action<object, ColorSelectorTabSettings> onChanged)
    {
        ArgumentNullException.ThrowIfNull(subscriber);
        ArgumentNullException.ThrowIfNull(onChanged);
        if (group is null)
        {
            return EmptySubscription.Instance;
        }

        var subscription = new Subscription(group, subscriber, onChanged);
        lock (s_gate)
        {
            s_subscriptions.RemoveAll(static item => !item.IsAlive);
            s_subscriptions.Add(subscription);
        }

        return subscription;
    }

    /// <summary>すべてのグループの共有設定を消去し、購読者へ空の設定を通知する。</summary>
    /// <remarks>主にテストと、プロセス内の共有状態をホストが初期化するために使う。</remarks>
    public static void Clear()
    {
        lock (s_notifyGate)
        {
            List<(string Group, List<(object Target, Action<object, ColorSelectorTabSettings> Callback)> Subscribers)>? notifications = null;
            lock (s_gate)
            {
                s_subscriptions.RemoveAll(static item => !item.IsAlive);
                var groups = new List<string>(s_settings.Keys);
                s_settings.Clear();
                foreach (var group in groups)
                {
                    if (CollectSubscribers(group) is { Count: > 0 } subscribers)
                    {
                        notifications ??= [];
                        notifications.Add((group, subscribers));
                    }
                }
            }

            if (notifications is null)
            {
                return;
            }

            foreach (var (_, subscribers) in notifications)
            {
                Notify(subscribers, ColorSelectorTabSettings.Empty);
            }
        }
    }

    /// <summary>指定したグループを購読している購読者を集める（ロック内で呼ぶ）。</summary>
    /// <param name="group">共有のグループ。</param>
    /// <returns>生存している購読者と通知先。 無い場合は null。</returns>
    private static List<(object Target, Action<object, ColorSelectorTabSettings> Callback)>? CollectSubscribers(string group)
    {
        List<(object Target, Action<object, ColorSelectorTabSettings> Callback)>? result = null;
        foreach (var subscription in s_subscriptions)
        {
            if (!subscription.IsAlive || !subscription.IsFor(group))
            {
                continue;
            }

            if (subscription.TryGetTarget(out var target))
            {
                result ??= [];
                result.Add((target, subscription.Callback));
            }
        }

        return result;
    }

    /// <summary>購読者へ通知する（ロックの外で呼ぶ）。</summary>
    /// <param name="notifications">購読者と通知先。</param>
    /// <param name="settings">通知する設定。</param>
    private static void Notify(List<(object Target, Action<object, ColorSelectorTabSettings> Callback)>? notifications, ColorSelectorTabSettings settings)
    {
        if (notifications is null)
        {
            return;
        }

        foreach (var (target, callback) in notifications)
        {
            callback(target, settings);
        }
    }

    /// <summary>何もしない購読の解除オブジェクト。</summary>
    private sealed class EmptySubscription : IDisposable
    {
        /// <summary>唯一のインスタンス。</summary>
        public static EmptySubscription Instance { get; } = new();

        /// <inheritdoc/>
        public void Dispose()
        {
        }
    }

    /// <summary>グループごとの購読。</summary>
    /// <param name="group">共有のグループ。</param>
    /// <param name="subscriber">購読者（弱参照で保持する）。</param>
    /// <param name="callback">通知先。</param>
    private sealed class Subscription(string group, object subscriber, Action<object, ColorSelectorTabSettings> callback) : IDisposable
    {
        private readonly WeakReference<object> _target = new(subscriber);
        private bool _disposed;

        /// <summary>通知先を取得する。</summary>
        public Action<object, ColorSelectorTabSettings> Callback { get; } = callback;

        /// <summary>購読者が生存しているかどうかを取得する。</summary>
        public bool IsAlive => !_disposed && _target.TryGetTarget(out _);

        /// <summary>指定したグループの購読かどうかを判定する。</summary>
        /// <param name="other">判定するグループ。</param>
        /// <returns>同じグループの場合は <see langword="true"/>。</returns>
        public bool IsFor(string other) => string.Equals(group, other, StringComparison.Ordinal);

        /// <summary>購読者を取得する。</summary>
        /// <param name="target">見つかった購読者。</param>
        /// <returns>取得できた場合は <see langword="true"/>。</returns>
        public bool TryGetTarget(out object target) => _target.TryGetTarget(out target!);

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            lock (s_gate)
            {
                s_subscriptions.Remove(this);
            }
        }
    }
}
