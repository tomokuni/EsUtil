using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using EsUtil.Ui.AvaloniaUI.Interop;
using AvPen = Avalonia.Media.Pen;

namespace EsUtil.Ui.AvaloniaUI.TextRecognition;

/// <summary>文字認識（OCR）の結果を画像へ重ねる表示（行の下地・選択・枠線・文字）。</summary>
/// <remarks>
/// <b>描画計画をそのまま写すだけ</b>: 位置・文字の大きさ・描く順序は <see cref="TextRecognitionPresenter"/> が
/// 単一所有する。 本クラスは矩形を塗り・文字を描くだけで、入力を受け取らない（<c>IsHitTestVisible</c> は false）。<br/>
/// <b>画像の位置以外は覆わない</b>（全面を半透明で覆うと画像が灰色になる。 重ねるのは行の下地と文字だけ）。<br/>
/// <b>文字はコアが決めた位置（TextX / TextY）から描く</b>（実測した位置をそのまま使う。 UI 側で中央へ寄せない）。
/// </remarks>
public sealed class TextRecognitionOverlayControl : Control, ITextRecognitionTextMeasurer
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

        foreach (var text in _plan.Lines)
        {
            if (string.IsNullOrEmpty(text.Text))
            {
                continue;
            }

            // 実測（Measurer）と同じレイアウトで描く（測った位置と描いた位置を一致させる）
            using var layout = new TextLayout(
                text.Text,
                TextRecognitionTextMeasurer.Typeface,
                text.FontSize,
                foreground,
                TextAlignment.Left,
                TextWrapping.NoWrap,
                TextTrimming.CharacterEllipsis,
                maxWidth: Math.Max(1, text.Bounds.Width),
                maxHeight: Math.Max(1, text.Bounds.Height));

            using (context.PushClip(text.Bounds.ToAvaloniaRect()))
            {
                layout.Draw(context, new Avalonia.Point(text.TextX, text.TextY));
            }
        }
    }

    /// <inheritdoc />
    public TextRecognitionTextMetrics Measure(string text, double fontSize)
        => TextRecognitionTextMeasurer.Instance.Measure(text, fontSize);

    /// <summary>外観からブラシを作り直す。</summary>
    private void RebuildBrushes()
    {
        _lineBrush = new SolidColorBrush(_appearance.LineBackgroundColor.ToAvaloniaColor());
        _selectionBrush = new SolidColorBrush(_appearance.SelectionColor.ToAvaloniaColor());
        _textBrush = new SolidColorBrush(_appearance.TextColor.ToAvaloniaColor());
        _borderBrush = new SolidColorBrush(_appearance.BorderColor.ToAvaloniaColor());
    }
}
