using EsUtil.Platform.WinUI3.Drawing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;

namespace EsUtil.Feature.Loupe.WinUI3.Internal;

/// <summary><see cref="DrawList"/> を XAML の矩形へ反映する層。</summary>
/// <remarks>
/// <b>位置付け</b>: 描く内容（どの矩形をどの色で、どの順に）は呼び出し側が単一所有する。<br/>
/// 本クラスは受け取った矩形を <see cref="Rectangle"/> として反映するだけで、計算・判断を持たない。<br/>
/// <br/>
/// <b>単位</b>: 矩形は<b>物理ピクセル</b>で受け取り、<c>pixelToDip</c> の係数で DIP へ換算して配置する<br/>
/// （描画計画が物理ピクセルで解決されているため、換算は 1 か所に閉じる）。
/// </remarks>
internal sealed partial class LoupeShapeLayer : Canvas
{
    /// <summary>矩形を表す要素（追加順に使い回す）。</summary>
    private readonly List<Rectangle> _rectangles = [];

    /// <summary>反映した矩形の件数を取得する。</summary>
    /// <value>表示中の矩形の件数。</value>
    public int AppliedCount { get; private set; }

    /// <summary><see cref="DrawList"/> の内容を反映する。</summary>
    /// <param name="list">反映する描画リスト。 null 不可。</param>
    /// <param name="pixelToDip">物理ピクセル → DIP の係数（1 / スケーリング係数）。</param>
    /// <exception cref="ArgumentNullException"><paramref name="list"/> が null の場合。</exception>
    public void Apply(DrawList list, double pixelToDip)
    {
        ArgumentNullException.ThrowIfNull(list);

        var rects = list.Rects;
        while (_rectangles.Count < rects.Count)
        {
            var rectangle = new Rectangle { IsHitTestVisible = false };
            _rectangles.Add(rectangle);
            Children.Add(rectangle);
        }

        for (var i = 0; i < _rectangles.Count; i++)
        {
            var rectangle = _rectangles[i];
            if (i >= rects.Count)
            {
                rectangle.Visibility = Visibility.Collapsed;
                continue;
            }

            var item = rects[i];
            SetLeft(rectangle, item.Bounds.X * pixelToDip);
            SetTop(rectangle, item.Bounds.Y * pixelToDip);
            rectangle.Width = item.Bounds.Width * pixelToDip;
            rectangle.Height = item.Bounds.Height * pixelToDip;
            var brush = SolidColorBrushCache.GetOrCreate(item.Color);
            if (!ReferenceEquals(rectangle.Fill, brush))
            {
                rectangle.Fill = brush;
            }

            rectangle.Visibility = Visibility.Visible;
        }

        AppliedCount = rects.Count;
    }

    /// <summary>表示中の矩形をすべて隠す。</summary>
    public void Clear()
    {
        foreach (var rectangle in _rectangles)
        {
            rectangle.Visibility = Visibility.Collapsed;
        }

        AppliedCount = 0;
    }

}
