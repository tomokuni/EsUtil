using EsUtil.Platform.Core.Window;

namespace EsUtil.Platform.Core.Native.Win;

/// <summary>撮影中にWindowsのタスクバーを隠し、スコープの終了時に戻す。</summary>
/// <remarks>
/// タスクバーを隠した反映を待つ時間と、プロセス終了時の復帰を単一所有する。
/// </remarks>
public sealed class WinTaskbarScope : IDisposable
{
    private readonly List<EsPlatformHandle> _hidden = [];
    private bool _disposed;

    private WinTaskbarScope()
    {
        _hidden.AddRange(WinTaskbar.HideAll());
        AppDomain.CurrentDomain.ProcessExit += OnProcessExit;
    }

    /// <summary>タスクバーを隠した反映を待つ時間。</summary>
    public static readonly TimeSpan HideSettleDelay = TimeSpan.FromMilliseconds(50);

    /// <summary>すべてのタスクバーを隠す。</summary>
    /// <returns>スコープを破棄してタスクバーを戻すオブジェクト。</returns>
    public static WinTaskbarScope Hide() => new();

    /// <summary>すべてのタスクバーを表示へ戻す。</summary>
    public static void EnsureVisible()
        => WinTaskbar.ShowAll(WinTaskbar.FindAll());

    /// <summary>隠したタスクバーを表示へ戻す。</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        AppDomain.CurrentDomain.ProcessExit -= OnProcessExit;
        WinTaskbar.ShowAll(_hidden);
        _hidden.Clear();
    }

    private void OnProcessExit(object? sender, EventArgs e)
    {
        AppDomain.CurrentDomain.ProcessExit -= OnProcessExit;
        Dispose();
    }
}
