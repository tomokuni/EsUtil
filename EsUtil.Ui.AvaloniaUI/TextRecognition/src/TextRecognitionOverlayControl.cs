using System.Globalization;
using Avalonia.Controls;
using Avalonia.Media;
using EsUtil.Ui.AvaloniaUI.Interop;
using AvPen = Avalonia.Media.Pen;

namespace EsUtil.Ui.AvaloniaUI.TextRecognition;

/// <summary>文字認識（OCR）の結果を画像へ重ねる表示（行の下地・選択・枠線・文字）。</summary>
/// <remarks>
/// <b>描画計画をそのまま写すだけ</b>: 位置・文字の大きさ・描く順序は <see cref="TextRecognitionPresenter"/> が
/// 単一所有する。 本クラスは矩形を塗り・文字を描くだけで、入力を受け取らない（<c>IsHitTestVisible</c> は false）。<br/>
/// <b>画像の位置以外は覆わない</b>（全面を半透明で覆うと画像が灰色になる。 重ねるのは行の下地と文字だけ）。<br/>
/// <b>文字は行の領域の内側へ描き、行の高さの中央へ寄せる</b>（4 つの UI で同じ見た目にする）。
/// </remarks>
public sealed class TextRecognitionOverlayControl : Control
{
    private TextRecognitionDrawPlan _plan = TextRecognitionDrawPlan.Empty;
    private TextRecognitionAppearance _appearance = TextRecognitionAppearance.Default;
    private IBrush? _lineBrush;
    private IBrush? _selectionBrush;
    private IBrush? _textBrush;
    private IBrush? _borderBrush;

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
            InvalidateVisual();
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
            InvalidateVisual();
        }
    }

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        base.Render(context);

        if (_plan.Lines.IsDefaultOrEmpty)
        {
            return;
        }

        // 行の下地 → 選択 → 枠線 → 文字（順序は TextRecognitionDrawPlan が定める外部仕様）
        if (_lineBrush is { } line)
        {
            foreach (var text in _plan.Lines)
            {
                context.FillRectangle(line, text.Bounds.ToAvaloniaRect());
            }
        }

        if (_selectionBrush is { } selection)
        {
            foreach (var rect in _plan.SelectionRects)
            {
                context.FillRectangle(selection, rect.ToAvaloniaRect());
            }
        }

        if (_borderBrush is { } border && _plan.BorderThickness > 0)
        {
            var pen = new AvPen(border, _plan.BorderThickness);
            foreach (var text in _plan.Lines)
            {
                context.DrawRectangle(null, pen, text.Bounds.ToAvaloniaRect());
            }
        }

        if (_textBrush is not { } foreground)
        {
            return;
        }

        var typeface = new Typeface(FontFamily.Default);
        foreach (var text in _plan.Lines)
        {
            if (string.IsNullOrEmpty(text.Text))
            {
                continue;
            }

            var formatted = new FormattedText(
                text.Text,
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                typeface,
                text.FontSize,
                foreground)
            {
                MaxTextWidth = text.Bounds.Width,
                MaxTextHeight = text.Bounds.Height,
                Trimming = TextTrimming.CharacterEllipsis,
            };

            // 行の高さに合わせて縦方向の中央へ寄せる（他の UI 版と同じ位置に重なる）
            var top = text.Bounds.Y + Math.Max(0, (text.Bounds.Height - formatted.Height) / 2);
            using (context.PushClip(text.Bounds.ToAvaloniaRect()))
            {
                context.DrawText(formatted, new Avalonia.Point(text.Bounds.X, top));
            }
        }
    }

    /// <summary>外観からブラシを作り直す。</summary>
    private void RebuildBrushes()
    {
        _lineBrush = new SolidColorBrush(_appearance.LineBackgroundColor.ToAvaloniaColor());
        _selectionBrush = new SolidColorBrush(_appearance.SelectionColor.ToAvaloniaColor());
        _textBrush = new SolidColorBrush(_appearance.TextColor.ToAvaloniaColor());
        _borderBrush = new SolidColorBrush(_appearance.BorderColor.ToAvaloniaColor());
    }
}
