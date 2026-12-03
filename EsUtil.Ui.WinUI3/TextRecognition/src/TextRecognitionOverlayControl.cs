using EsUtil.Ui.WinUI3.Interop;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;

namespace EsUtil.Ui.WinUI3.TextRecognition;

/// <summary>文字認識（OCR）の結果を画像へ重ねる表示（行の下地・選択・枠線・文字）。</summary>
/// <remarks>
/// <b>XAML の図形と文字だけを使う</b>: 位置・文字の大きさ・描く順序は <see cref="TextRecognitionPresenter"/> が
/// 単一所有する。 本クラスは要素を並べるだけで、入力を受け取らない（<c>IsHitTestVisible</c> は false）。<br/>
/// <b>並べる順序は <see cref="TextRecognitionShapePlan"/> が単一所有する</b>（4 つの UI 版で重なり方を揃える）。<br/>
/// <b>文字はコアが決めた位置（TextX / TextY）から描く</b>（実測した位置をそのまま使う。 UI 側で中央へ寄せない）。
/// </remarks>
public sealed partial class TextRecognitionOverlayControl : Canvas, ITextRecognitionTextMeasurer
{
    private TextRecognitionDrawPlan _plan = TextRecognitionDrawPlan.Empty;
    private TextRecognitionAppearance _appearance = TextRecognitionAppearance.Default;

    private SolidColorBrush _lineBrush = new(Colors.Transparent);
    private SolidColorBrush _selectionBrush = new(Colors.Transparent);
    private SolidColorBrush _textBrush = new(Colors.Transparent);
    private SolidColorBrush _borderBrush = new(Colors.Transparent);

    /// <summary>文字認識の重ね表示を初期化する。</summary>
    public TextRecognitionOverlayControl()
    {
        IsHitTestVisible = false;
        RebuildBrushes();
    }

    /// <summary>描画する計画を取得または設定する。</summary>
    /// <value>既定は <see cref="TextRecognitionDrawPlan.Empty"/>（何も描かない）。</value>
    public TextRecognitionDrawPlan Plan
    {
        get => _plan;
        set
        {
            _plan = value ?? TextRecognitionDrawPlan.Empty;
            Rebuild();
        }
    }

    /// <summary>重ね表示の外観を取得または設定する。</summary>
    /// <value>既定は <see cref="TextRecognitionAppearance.Default"/>。</value>
    public TextRecognitionAppearance Appearance
    {
        get => _appearance;
        set
        {
            _appearance = value ?? TextRecognitionAppearance.Default;
            RebuildBrushes();
            Rebuild();
        }
    }

    /// <inheritdoc />
    public TextRecognitionTextMetrics Measure(string text, double fontSize)
        => TextRecognitionTextMeasurer.Instance.Measure(text, fontSize);

    /// <summary>外観からブラシを作り直す。</summary>
    private void RebuildBrushes()
    {
        _lineBrush = new SolidColorBrush(_appearance.LineBackgroundColor.ToWinUIColor());
        _selectionBrush = new SolidColorBrush(_appearance.SelectionColor.ToWinUIColor());
        _textBrush = new SolidColorBrush(_appearance.TextColor.ToWinUIColor());
        _borderBrush = new SolidColorBrush(_appearance.BorderColor.ToWinUIColor());
    }

    /// <summary>計画の要素を並べ直す。</summary>
    private void Rebuild()
    {
        Children.Clear();

        var shapes = TextRecognitionShapePlan.Resolve(_plan);
        foreach (var shape in shapes)
        {
            Children.Add(shape.Kind switch
            {
                TextRecognitionShapeKind.LineBackground => CreateRect(shape.Bounds, _lineBrush, stroke: null, 0),
                TextRecognitionShapeKind.Selection => CreateRect(shape.Bounds, _selectionBrush, stroke: null, 0),
                TextRecognitionShapeKind.Border => CreateRect(shape.Bounds, fill: null, _borderBrush, _plan.BorderThickness),
                _ => CreateText(shape, _textBrush),
            });
        }
    }

    /// <summary>文字の要素を作る（コアが決めた位置から描く）。</summary>
    /// <param name="shape">文字の要素。</param>
    /// <param name="foreground">文字の色。</param>
    /// <returns>配置済みの文字。</returns>
    private static TextBlock CreateText(TextRecognitionShape shape, Brush foreground)
    {
        var text = new TextBlock
        {
            Text = shape.Text,
            FontSize = shape.FontSize,
            Foreground = foreground,
            TextWrapping = TextWrapping.NoWrap,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Width = Math.Max(0, shape.Bounds.Width),
        };

        SetLeft(text, shape.TextX);
        SetTop(text, shape.TextY);
        return text;
    }

    /// <summary>1 つの矩形の図形を作る。</summary>
    /// <param name="rect">配置する矩形（表示座標）。</param>
    /// <param name="fill">塗るブラシ（塗らない場合は null）。</param>
    /// <param name="stroke">枠線のブラシ（描かない場合は null）。</param>
    /// <param name="thickness">枠線の太さ（DIP）。</param>
    /// <returns>配置済みの矩形。</returns>
    private static Rectangle CreateRect(EsUtil.Platform.Core.Geometry.EsRect rect, Brush? fill, Brush? stroke, double thickness)
    {
        var shape = new Rectangle
        {
            Width = Math.Max(0, rect.Width),
            Height = Math.Max(0, rect.Height),
            Fill = fill,
            Stroke = stroke,
            StrokeThickness = thickness,
        };

        SetLeft(shape, rect.X);
        SetTop(shape, rect.Y);
        return shape;
    }
}
