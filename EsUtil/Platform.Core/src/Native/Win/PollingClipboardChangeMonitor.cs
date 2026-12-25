namespace EsUtil.Platform.Core.Native.Win;

/// <summary>クリップボードのシーケンス番号を定期的に確認して変更を通知する監視です。</summary>
/// <remarks>監視のタイマーは UI フレームワークに依存しません。通知はシステム スレッドから届くため、利用側が UI スレッドへ委譲します。</remarks>
public sealed class PollingClipboardChangeMonitor : IClipboardChangeMonitor
{
    private readonly Timer _timer;
    private readonly WinClipboardChangeDetector _detector;
    private bool _disposed;

    /// <summary>クリップボード監視を初期化します。</summary>
    /// <param name="clipboard">シーケンス番号を提供するクリップボード。</param>
    /// <param name="interval">ポーリング間隔。null または 0 以下の場合は推奨値を使います。</param>
    public PollingClipboardChangeMonitor(IClipboardService clipboard, TimeSpan? interval = null)
    {
        ArgumentNullException.ThrowIfNull(clipboard);
        _detector = new(() => clipboard.SequenceNumber);
        var resolved = interval is { } value && value > TimeSpan.Zero
            ? value
            : TimeSpan.FromMilliseconds(WinClipboardChangeDetector.RecommendedPollIntervalMilliseconds);
        _timer = new Timer(
            static state => ((PollingClipboardChangeMonitor)state!).Poll(),
            this,
            resolved,
            resolved);
    }

    /// <inheritdoc/>
    public event EventHandler? Changed;

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _timer.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>クリップボードの変更を確認します。</summary>
    internal void Poll()
    {
        if (_disposed)
        {
            return;
        }

        if (_detector.HasChanged())
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
