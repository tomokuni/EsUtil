using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.ZoomView;

/// <summary>スクロールバー 1 本（トラックとサム）の矩形。</summary>
/// <param name="Track">トラックの矩形（ビューポート座標・DIP）。</param>
/// <param name="Thumb">サム（つまみ）の矩形（ビューポート座標・DIP）。</param>
/// <remarks>トラックはスクロール可能な軸にのみ生成される（画像がビューポートに収まる軸には生成しない）。</remarks>
public readonly record struct ZoomScrollBar(EsRect Track, EsRect Thumb);