namespace EsUtil.Feature.ZoomView;

/// <summary>ズームセッションから UI 層へ送る通知の種別。</summary>
/// <remarks>UI 層は自 UI の公開イベントへ転送するだけにする（判断を持たない）。</remarks>
public enum ZoomNoticeKind
{
    /// <summary>ズーム状態（実効ズーム率・Fit 状態・可否）が変化した。</summary>
    ZoomChanged,

    /// <summary>ビューポート（パン・ズーム・表示条件）が変化した。</summary>
    ViewportChanged,
}