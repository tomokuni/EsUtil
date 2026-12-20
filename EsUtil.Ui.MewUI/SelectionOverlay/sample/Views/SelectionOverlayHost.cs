using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Ui.MewUI.SelectionOverlay.Sample.Views;

/// <summary>テスト画像と選択オーバーレイを重ねるホスト パネル。</summary>
/// <remarks>画像は元のピクセル サイズの DIP で 1:1 に置く（パネル内の DIP 座標は元画像ピクセル座標と一致する）。</remarks>
internal sealed class SelectionOverlayHost : Panel
{
    /// <summary>テスト画像のピクセル サイズ（DIP で 1:1 に置く）。</summary>
    private readonly EsSize _sourceSize;

    /// <summary>テスト画像と選択オーバーレイを重ねるホスト パネルを初期化する。</summary>
    /// <param name="image">背景のテスト画像。</param>
    /// <param name="overlay">画像の上へ重ねる選択オーバーレイ。</param>
    /// <param name="sourceSize">テスト画像のピクセル サイズ。</param>
    public SelectionOverlayHost(Image image, SelectionOverlayControl overlay, EsSize sourceSize)
    {
        _sourceSize = sourceSize;
        Add(image);
        Add(overlay);
    }

    /// <summary>テスト画像のサイズを要求サイズとして返す。</summary>
    /// <param name="availableSize">親から提示された利用可能サイズ。</param>
    /// <returns>テスト画像のピクセル サイズ。</returns>
    protected override Size MeasureContent(Size availableSize)
    {
        foreach (var child in Children)
        {
            child.Measure(availableSize);
        }

        return new Size(_sourceSize.Width, _sourceSize.Height);
    }

    /// <summary>画像と選択オーバーレイを同じ矩形へ配置する。</summary>
    /// <param name="bounds">本パネルへ割り当てられた矩形（DIP）。</param>
    protected override void ArrangeContent(Rect bounds)
    {
        foreach (var child in Children)
        {
            child.Arrange(new Rect(bounds.X, bounds.Y, _sourceSize.Width, _sourceSize.Height));
        }
    }
}