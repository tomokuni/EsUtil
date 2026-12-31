using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Native;

namespace EsUtil.Platform.Core.Capture;

/// <summary>キャプチャ種別の性質を解決する。</summary>
public static class CaptureTypeTraits
{
    /// <summary>ハイライトで要素を強調して確定する種別かを判定する。</summary>
    public static bool IsHighlighted(CaptureType captureType)
        => captureType is CaptureType.ScreenSelect or CaptureType.WindowSelect;

    /// <summary>切り出し矩形の区間の流儀を解決する。</summary>
    public static EsRectInterval ResolveInterval(CaptureType captureType)
        => captureType == CaptureType.AreaSelect
            ? EsRectInterval.Closed
            : EsRectInterval.HalfOpen;

    /// <summary>カーソル下の要素検出対象を解決する。</summary>
    public static CaptureElementTarget GetElementTarget(CaptureType captureType)
        => captureType == CaptureType.ScreenSelect
            ? CaptureElementTarget.Screen
            : CaptureElementTarget.Window;

    /// <summary>カーソル下の要素を検出する。</summary>
    public static ElementFinderResults FindUnderCursor(
        IElementFinder? finder,
        CaptureType captureType,
        EsPointInt screenPoint)
        => finder is not { } target
            ? default
            : GetElementTarget(captureType) == CaptureElementTarget.Screen
                ? target.FindScreenUnderCursor(screenPoint)
                : target.FindWindowUnderCursor(screenPoint);

    /// <summary>確定操作の対象矩形を解決する。</summary>
    public static EsRect? ResolveRect(
        CaptureType captureType,
        EsRect? highlightRect,
        EsRect? selectionRect)
        => IsHighlighted(captureType) ? highlightRect : selectionRect;
}
