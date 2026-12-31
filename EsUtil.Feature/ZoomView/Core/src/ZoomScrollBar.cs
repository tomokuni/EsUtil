using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.ZoomView;

/// <summary>スクロールバー 1 本（トラックとサム）の矩形。</summary>
/// <param name="Track">トラックの矩形（ビューポート座標・DIP）。</param>
/// <param name="Thumb">サム（つまみ）の矩形（ビューポート座標・DIP）。</param>
/// <remarks>トラックはスクロール可能な軸にのみ生成される（画像がビューポートに収まる軸には生成しない）。</remarks>
public readonly record struct ZoomScrollBar(EsRect Track, EsRect Thumb)
{
    /// <summary>スクロールバーのトラックの枠を内側の4辺へ解決する。</summary>
    /// <param name="borderThickness">枠の太さ（DIP）。</param>
    /// <returns>上・下・左・右の順の枠矩形。 太さが0以下またはトラックが収まらない場合は空。</returns>
    public EsRect[] ResolveBorderRects(double borderThickness)
    {
        if (borderThickness <= 0)
        {
            return [];
        }

        var x = Track.X + borderThickness;
        var y = Track.Y + borderThickness;
        var width = Math.Max(0, Track.Width - (borderThickness * 2));
        var height = Math.Max(0, Track.Height - (borderThickness * 2));
        if (width <= 0 || height <= 0)
        {
            return [];
        }

        return
        [
            new EsRect(x, y, width, borderThickness),
            new EsRect(x, y + height - borderThickness, width, borderThickness),
            new EsRect(x, y, borderThickness, height),
            new EsRect(x + width - borderThickness, y, borderThickness, height),
        ];
    }
}