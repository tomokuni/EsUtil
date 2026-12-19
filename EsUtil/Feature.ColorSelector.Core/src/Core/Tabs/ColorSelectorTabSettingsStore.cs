namespace EsUtil.Feature.ColorSelector.Core.Tabs;

/// <summary>タブの表示・非表示と並び順の設定を <c>Tag</c> ごとにプロセス内で共有するストア。</summary>
/// <remarks>
/// <b>同じ <c>Tag</c> のコントロールで共有する</b>: <c>Tag</c> は <see cref="object.Equals(object, object)"/> と
/// <see cref="object.GetHashCode"/> で比較する（文字列なら同じ内容の文字列を共有する）。<br/>
/// <b><see langword="null"/> の <c>Tag</c> は共有しない</b>: <see cref="Get"/> は <see cref="ColorSelectorTabSettings.Empty"/> を返し、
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

    /// <summary>購読者への通知を直列化するロック（同じ <c>Tag</c> への並行な変更で通知順が逆転しないようにする）。</summary>
    /// <remarks><see cref="s_gate"/> の外側で取得する（取得順は <see cref="s_notifyGate"/> → <see cref="s_gate"/> の一方向に保つ）。</remarks>
    private static readonly Lock s_notifyGate = new();
    private static readonly Dictionary<object, ColorSelectorTabSettings> s_settings = [];
    private static readonly List<Subscription> s_subscriptions = [];

    /// <summary>指定した <c>Tag</c> の共有設定を取得する。</summary>
    /// <param name="tag">共有のキー（<c>Tag</c>）。 <see langword="null"/> の場合は <see cref="ColorSelectorTabSettings.Empty"/>。</param>
    /// <returns>共有設定。 未設定の場合は <see cref="ColorSelectorTabSettings.Empty"/>。</returns>
    public static ColorSelectorTabSettings Get(object? tag)
    {
        if (tag is null)
        {
            return ColorSelectorTabSettings.Empty;
        }

        lock (s_gate)
        {
            return s_settings.TryGetValue(tag, out var settings) ? settings : ColorSelectorTabSettings.Empty;
        }
    }

    /// <summary>指定した <c>Tag</c> の共有設定を設定し、その <c>Tag</c> を購読しているコントロールへ通知する。</summary>
    /// <param name="tag">共有のキー（<c>Tag</c>）。 <see langword="null"/> の場合は何もしない。</param>
    /// <param name="settings">設定する生の設定。</param>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> が null の場合。</exception>
    public static void Set(object? tag, ColorSelectorTabSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (tag is null)
        {
            return;
        }

        lock (s_notifyGate)
        {
            List<(object Target, Action<object, ColorSelectorTabSettings> Callback)>? notify;
            lock (s_gate)
            {
                if (s_settings.TryGetValue(tag, out var current) && ReferenceEquals(current, settings))
                {
                    return;
                }

                s_settings[tag] = settings;
                notify = CollectSubscribers(tag);
            }

            Notify(notify, settings);
        }
    }

    /// <summary>指定した <c>Tag</c> の共有設定の変更を購読する。</summary>
    /// <param name="tag">共有のキー（<c>Tag</c>）。 <see langword="null"/> の場合は通知しない。</param>
    /// <param name="subscriber">購読者（弱参照で保持する。 購読者の破棄を妨げない）。</param>
    /// <param name="onChanged">設定が変わったときに購読者と新しい設定を受け取る処理。 購読者を直接捕まえず、引数で受け取ること。</param>
    /// <returns>購読を解除するために破棄するオブジェクト。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="subscriber"/> または <paramref name="onChanged"/> が null の場合。</exception>
    public static IDisposable Subscribe(object? tag, object subscriber, Action<object, ColorSelectorTabSettings> onChanged)
    {
        ArgumentNullException.ThrowIfNull(subscriber);
        ArgumentNullException.ThrowIfNull(onChanged);
        if (tag is null)
        {
            return EmptySubscription.Instance;
        }

        var subscription = new Subscription(tag, subscriber, onChanged);
        lock (s_gate)
        {
            s_subscriptions.RemoveAll(static item => !item.IsAlive);
            s_subscriptions.Add(subscription);
        }

        return subscription;
    }

    /// <summary>すべての <c>Tag</c> の共有設定を消去し、購読者へ空の設定を通知する。</summary>
    /// <remarks>主にテストと、プロセス内の共有状態をホストが初期化するために使う。</remarks>
    public static void Clear()
    {
        lock (s_notifyGate)
        {
            List<(object Tag, List<(object Target, Action<object, ColorSelectorTabSettings> Callback)> Subscribers)>? notifications = null;
            lock (s_gate)
            {
                s_subscriptions.RemoveAll(static item => !item.IsAlive);
                var tags = new List<object>(s_settings.Keys);
                s_settings.Clear();
                foreach (var tag in tags)
                {
                    if (CollectSubscribers(tag) is { Count: > 0 } subscribers)
                    {
                        notifications ??= [];
                        notifications.Add((tag, subscribers));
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

    /// <summary>指定した <c>Tag</c> を購読している購読者を集める（ロック内で呼ぶ）。</summary>
    /// <param name="tag">共有のキー。</param>
    /// <returns>生存している購読者と通知先。 無い場合は null。</returns>
    private static List<(object Target, Action<object, ColorSelectorTabSettings> Callback)>? CollectSubscribers(object tag)
    {
        List<(object Target, Action<object, ColorSelectorTabSettings> Callback)>? result = null;
        foreach (var subscription in s_subscriptions)
        {
            if (!subscription.IsAlive || !subscription.IsFor(tag))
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

    /// <summary><c>Tag</c> ごとの購読。</summary>
    /// <param name="tag">共有のキー。</param>
    /// <param name="subscriber">購読者（弱参照で保持する）。</param>
    /// <param name="callback">通知先。</param>
    private sealed class Subscription(object tag, object subscriber, Action<object, ColorSelectorTabSettings> callback) : IDisposable
    {
        private readonly WeakReference<object> _target = new(subscriber);
        private bool _disposed;

        /// <summary>通知先を取得する。</summary>
        public Action<object, ColorSelectorTabSettings> Callback { get; } = callback;

        /// <summary>購読者が生存しているかどうかを取得する。</summary>
        public bool IsAlive => !_disposed && _target.TryGetTarget(out _);

        /// <summary>指定した <c>Tag</c> の購読かどうかを判定する。</summary>
        /// <param name="other">判定する <c>Tag</c>。</param>
        /// <returns>同じ <c>Tag</c> の場合は <see langword="true"/>。</returns>
        public bool IsFor(object other) => Equals(tag, other);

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
