namespace EsUtil.Platform.Core.Geometry;

/// <summary>矩形の 1 辺を破線へ分割した 1 区間。</summary>
/// <param name="Horizontal">水平辺の場合は true。垂直辺の場合は false。</param>
/// <param name="From">区間の先頭（水平辺は X、垂直辺は Y）。</param>
/// <param name="To">区間の末尾（水平辺は X、垂直辺は Y）。</param>
/// <param name="FixedCoord">固定座標（水平辺は Y、垂直辺は X）。</param>
/// <param name="Index">辺ごとの通し番号。</param>
public readonly record struct EsPixelDashSpan(
    bool Horizontal,
    int From,
    int To,
    double FixedCoord,
    int Index);
