using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Native.Win;

namespace EsUtil.Platform.Core.Native;

/// <summary>カーソル位置の取得だけを委ね、移動と表示/非表示の切替を行わないカーソル サービスです。</summary>
/// <remarks>
/// ポインタを隠したり移動したりすると、利用者の操作位置やキャレット編集の位置がずれるため、
/// 位置の取得だけを OS 実装へ委ね、移動と表示切替は意図的に抑止します。
/// </remarks>
/// <param name="inner">位置の取得を委ねる実装。省略すると Windows の既定実装を使います。</param>
public sealed class NeverHideCursorService(ICursorService? inner = null) : ICursorService
{
    private readonly ICursorService _inner = inner ?? new WinCursorService();

    /// <inheritdoc/>
    public bool TryGetCursorScreenPoint(out EsPointInt point)
        => _inner.TryGetCursorScreenPoint(out point);

    /// <inheritdoc/>
    public bool TrySetCursorScreenPoint(EsPointInt point)
    {
        _ = point;
        return false;
    }

    /// <inheritdoc/>
    public void ShowCursor(bool show) => _ = show;
}
