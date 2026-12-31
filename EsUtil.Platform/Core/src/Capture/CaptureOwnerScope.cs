using EsUtil.Platform.Core.Native;
using EsUtil.Platform.Core.Window;

namespace EsUtil.Platform.Core.Capture;

/// <summary>撮影中のオーナーウィンドウの退避と復帰を管理するスコープ。</summary>
/// <remarks>
/// キャプチャ除外を先に設定し、オーナーウィンドウを画面外へ退避し、スコープの破棄時に
/// 配置とキャプチャ除外を元へ戻す。除外が成功した場合は退避をオーバーレイ表示後まで遅らせる。
/// </remarks>
public sealed class CaptureOwnerScope : IDisposable
{
    private readonly IWindowService _windowService;
    private readonly EsPlatformHandle _handle;
    private readonly ICaptureOwnerWindow? _owner;
    private readonly bool _excluded;
    private bool _hidePending;
    private bool _disposed;
    private readonly System.Threading.Lock _sync = new();

    /// <summary>キャプチャ除外を設定できたかどうかを取得する。</summary>
    /// <value>キャプチャ除外を設定した場合は<see langword="true"/>。</value>
    public bool IsExcluded { get; }

    private CaptureOwnerScope(
        IWindowService windowService,
        EsPlatformHandle handle,
        ICaptureOwnerWindow owner,
        bool hideOwner)
    {
        ArgumentNullException.ThrowIfNull(windowService);
        ArgumentNullException.ThrowIfNull(owner);

        _windowService = windowService;
        _handle = handle;

        if (!hideOwner || !owner.IsVisible)
        {
            return;
        }

        _excluded = windowService.TrySetCaptureExclusion(handle, exclude: true);
        IsExcluded = _excluded;
        _owner = owner;

        if (_excluded)
        {
            _hidePending = true;
        }
        else
        {
            owner.HideOffScreen();
        }
    }

    /// <summary>オーナーウィンドウの退避とキャプチャ除外の設定を開始する。</summary>
    /// <param name="windowService">ネイティブウィンドウ操作サービス。</param>
    /// <param name="handle">オーナーウィンドウのハンドル。</param>
    /// <param name="owner">オーナーウィンドウの操作ポート。</param>
    /// <param name="hideOwner">撮影中にオーナーウィンドウを画面外へ退避するか。</param>
    /// <returns>スコープを破棄して元へ戻せるオーナー退避スコープ。</returns>
    public static CaptureOwnerScope Enter(
        IWindowService windowService,
        EsPlatformHandle handle,
        ICaptureOwnerWindow owner,
        bool hideOwner)
        => new(windowService, handle, owner, hideOwner);

    /// <summary>オーバーレイの表示後に予約したオーナー退避を実行する。</summary>
    public void ApplyPendingHide()
    {
        lock (_sync)
        {
            if (_disposed || !_hidePending)
            {
                return;
            }

            _hidePending = false;
            _owner?.HideOffScreen();
        }
    }

    /// <summary>オーナーウィンドウの配置とキャプチャ除外を復帰する。</summary>
    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _hidePending = false;
            _owner?.RestorePlacement();

            if (_excluded)
            {
                _windowService.TrySetCaptureExclusion(_handle, exclude: false);
            }
        }
    }
}
