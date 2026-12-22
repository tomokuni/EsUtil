using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.AreaSelector.Core.Internal;

/// <summary>ルーペへ描く選択矩形破線を入力ごとに再利用するキャッシュ。</summary>
internal sealed class AreaSelectorOutlineCache
{
    private readonly List<AreaSelectorOutlineRasterizer.Dash> _dashes = new(8);
    private EsRect _selection;
    private EsPoint _captureTopLeft;
    private double _scale;
    private int _pixelSize;
    private bool _hasValue;

    /// <summary>現在の入力から破線の一覧を解決する。</summary>
    public IReadOnlyList<AreaSelectorOutlineRasterizer.Dash> Resolve(
        EsRect selectionSourceRect,
        EsPoint captureTopLeft,
        double scale,
        int pixelSize)
    {
        if (_hasValue
            && _selection == selectionSourceRect
            && _captureTopLeft == captureTopLeft
            && _scale == scale
            && _pixelSize == pixelSize)
        {
            return _dashes;
        }

        AreaSelectorOutlineRasterizer.EnumerateVisibleDashes(
            selectionSourceRect, captureTopLeft, scale, pixelSize, _dashes);

        _selection = selectionSourceRect;
        _captureTopLeft = captureTopLeft;
        _scale = scale;
        _pixelSize = pixelSize;
        _hasValue = true;
        return _dashes;
    }
}
