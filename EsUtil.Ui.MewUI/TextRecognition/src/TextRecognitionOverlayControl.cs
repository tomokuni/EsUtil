using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using Aprillz.MewUI.Text;
using EsUtil.Ui.MewUI.Interop;

namespace EsUtil.Ui.MewUI.TextRecognition;

/// <summary>文字認識（OCR）の結果を画像へ重ねる表示（行の下地・選択・枠線・文字）。</summary>
/// <remarks>
/// <b>描画計画をそのまま写すだけ</b>: 位置・文字の大きさ・描く順序は <see cref="TextRecognitionPresenter"/> が
/// 単一所有する。 本クラスは矩形を塗り・文字を描くだけで、入力を受け取らない（<c>IsHitTestVisible</c> は false）。<br/>
/// <b>文字はコアが決めた位置（TextX / TextY）から描く</b>（実測した位置をそのまま使う。 UI 側で中央へ寄せない）。<br/>
/// <b>描画コンテキストの原点はウィンドウの左上</b>であるため、自領域の左上へ原点を移してから描く。
/// </remarks>
public sealed class TextRecognitionOverlayControl : Control, ITextRecognitionTextMeasurer
{
    /// <summary>レイアウトのキャッシュ（文字列・大きさ・DPI ごとに 1 つ）。</summary>
    /// <remarks>文字列が毎フレーム変わらない限り作り直さない（超えたら捨てる）。</remarks>
    private static readonly Dictionary<(string Text, double FontSize, uint Dpi), ITextLayout> s_layouts = [];

    /// <summary>キャッシュに保持するレイアウトの上限。</summary>
    private const int CacheLimit = 128;

    private TextRecognitionDrawPlan _plan = TextRecognitionDrawPlan.Empty;
    private TextRecognitionAppearance _appearance = TextRecognitionAppearance.Default;

    /// <summary>文字認識の重ね表示を初期化する。</summary>
    public TextRecognitionOverlayControl() => IsHitTestVisible = false;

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
            InvalidateVisual();
        }
    }

    /// <inheritdoc />
    protected override Size MeasureContent(Size availableSize) => Size.Empty;

    /// <inheritdoc />
    protected override void OnRender(IGraphicsContext context)
    {
        if (_plan.Lines.IsDefaultOrEmpty)
        {
            return;
        }

        context.Save();
        // 描画コンテキストはウィンドウ絶対座標であるため、自領域の左上へ原点を移す
        context.Translate(Bounds.X, Bounds.Y);
        try
        {
            PaintTo(context);
        }
        finally
        {
            context.Restore();
        }
    }

    /// <summary>自領域の左上を原点として計画を描く。</summary>
    /// <param name="context">描画先。</param>
    /// <remarks>
    /// <b>描画だけを切り出す</b>: コントロールをウィンドウへ載せずに画素を検証できるようにするため、
    /// <see cref="OnRender"/> からもテストからも本メソッドを呼ぶ。
    /// </remarks>
    internal void PaintTo(IGraphicsContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (_plan.Lines.IsDefaultOrEmpty)
        {
            return;
        }

        // 実測と描画で同じ DPI を使う（文字の実寸は DPI で変わる）
        TextRecognitionTextMeasurer.Dpi = (uint)Math.Round(context.DpiScale * 96);

        // 行の下地 → 選択 → 枠線 → 文字（順序は TextRecognitionDrawPlan が定める外部仕様）
        var line = _appearance.LineBackgroundColor.ToMewUIColor();
        var selection = _appearance.SelectionColor.ToMewUIColor();
        var border = _appearance.BorderColor.ToMewUIColor();
        var text = _appearance.TextColor.ToMewUIColor();

        foreach (var item in _plan.Lines)
        {
            context.FillRectangle(item.Bounds.ToMewUIRect(), line);
        }

        foreach (var rect in _plan.SelectionRects)
        {
            context.FillRectangle(rect.ToMewUIRect(), selection);
        }

        if (_plan.BorderThickness > 0)
        {
            foreach (var item in _plan.Lines)
            {
                context.DrawRectangle(item.Bounds.ToMewUIRect(), border, _plan.BorderThickness);
            }
        }

        foreach (var item in _plan.Lines)
        {
            if (string.IsNullOrEmpty(item.Text))
            {
                continue;
            }

            var bounds = item.Bounds.ToMewUIRect();
            var layout = ResolveLayout(context, item.Text, item.FontSize);
            var options = new TextDrawOptions { Foreground = text };

            // 行の高さに合わせて縦方向の中央へ寄せる（他の UI 版と同じ位置に重なる）
            var top = bounds.Y + Math.Max(0, (bounds.Height - layout.MeasuredSize.Height) / 2);

            context.Save();
            context.IntersectClip(bounds);
            try
            {
                context.Text.Draw(layout, new Point(bounds.X, top), in options);
            }
            finally
            {
                context.Restore();
            }
        }
    }

    /// <summary>文字列と大きさに対応するレイアウトを取得する（初回だけ生成する）。</summary>
    /// <param name="context">描画先のコンテキスト（DPI の取得元）。</param>
    /// <param name="text">描画するテキスト。</param>
    /// <param name="fontSize">フォントサイズ（DIP）。</param>
    /// <returns>レイアウト。</returns>
    private static ITextLayout ResolveLayout(IGraphicsContext context, string text, double fontSize)
    {
        var dpi = (uint)Math.Round(context.DpiScale * 96);
        var key = (text, fontSize, dpi);
        if (s_layouts.TryGetValue(key, out var cached))
        {
            return cached;
        }

        if (s_layouts.Count >= CacheLimit)
        {
            s_layouts.Clear();
        }

        var layout = TextRecognitionTextMeasurer.CreateLayout(text, fontSize, dpi);
        s_layouts[key] = layout;
        return layout;
    }

    /// <inheritdoc />
    public TextRecognitionTextMetrics Measure(string text, double fontSize)
        => TextRecognitionTextMeasurer.Instance.Measure(text, fontSize);
}
