namespace EsUtil.Platform.Core.Svg;

/// <summary>SVG の図形の外接矩形を正方形の枠へ内接させるときの変換（拡大率と平行移動）。</summary>
/// <param name="Scale">拡大率（縦横共通）。</param>
/// <param name="OffsetX">拡大後の X 方向の平行移動。</param>
/// <param name="OffsetY">拡大後の Y 方向の平行移動。</param>
/// <remarks>適用順は「拡大してから平行移動」である（<c>x' = x * Scale + OffsetX</c>）。</remarks>
public readonly record struct SvgPathFit(double Scale, double OffsetX, double OffsetY);
