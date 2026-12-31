namespace EsUtil.Platform.Core.Geometry;

/// <summary>ルーペへ描画する矩形の可視画素矩形と前景色の指定。</summary>
public readonly record struct EsLoupeOverlaySegment(
    EsRect Bounds,
    bool IsForeground);
