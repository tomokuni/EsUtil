using System.ComponentModel;
using System.Drawing.Drawing2D;
using EsUtil.Platform.Core.Coord;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Ui.WinForms.Interop;
using EsUtil.Ui.WinForms.Interop.Imaging;
using DrawingBitmap = System.Drawing.Bitmap;
using DrawingBrush = System.Drawing.SolidBrush;
using DrawingFont = System.Drawing.Font;

namespace EsUtil.Ui.WinForms.TextRecognition;

/// <summary>文字認識（OCR）の結果を画像へ重ねる表示（行の下地・選択・枠線・文字）。</summary>
/// <remarks>
/// <b>画像も自分で描く</b>: WinForms のコントロールは下の兄弟コントロールと合成できないため、
/// 画像の上へ重ねるには自分の面へ画像を描いてから塗る（<see cref="Source"/> を設定した場合だけ）。<br/>
/// <b>描画計画をそのまま写すだけ</b>: 位置・文字の大きさ・描く順序は <see cref="TextRecognitionPresenter"/> が
/// 単一所有する。 入力は受け取らない（<c>WS_EX_TRANSPARENT</c> で下のコントロールへ通す）。<br/>
/// <b>文字はコアが決めた位置（TextX / TextY）から描く</b>（実測した位置をそのまま使う。 UI 側で中央へ寄せない）。
/// </remarks>
public sealed class TextRecognitionOverlayControl : Control, ITextRecognitionTextMeasurer
{
    /// <summary>マウス入力を下のコントロールへ通す拡張スタイル（<c>WS_EX_TRANSPARENT</c>）。</summary>
    /// <remarks>
    /// <see cref="Control.Enabled"/> = false だけでは入力が親へ渡り、下のコントロール（ズーム・パン）が操作できない。
    /// </remarks>
    private const int WsExTransparent = 0x20;

    /// <summary>文字の描画に使うフォントのキャッシュ（大きさごとに 1 つ）。</summary>
    private readonly Dictionary<double, DrawingFont> _fonts = [];

    /// <summary>文字の実寸を測る仕組み（初回の測定で作る）。</summary>
    private TextRecognitionTextMeasurer? _measurer;

    private TextRecognitionDrawPlan _plan = TextRecognitionDrawPlan.Empty;
    private TextRecognitionAppearance _appearance = TextRecognitionAppearance.Default;
    private DrawingBitmap? _image;
    private EsRect? _sourceBounds;

    /// <summary>文字認識の重ね表示を初期化する。</summary>
    public TextRecognitionOverlayControl()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer,
            true);
        Enabled = false;
        Visible = false;
    }

    /// <inheritdoc />
    protected override CreateParams CreateParams
    {
        get
        {
            var parameters = base.CreateParams;
            parameters.ExStyle |= WsExTransparent;
            return parameters;
        }
    }

    /// <summary>描画する計画を取得または設定する。</summary>
    /// <value>既定は <see cref="TextRecognitionDrawPlan.Empty"/>（何も描かない）。</value>
    /// <remarks>行が 1 つも無い場合は非表示にする（下のコントロールの操作を妨げない）。</remarks>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TextRecognitionDrawPlan Plan
    {
        get => _plan;
        set
        {
            _plan = value ?? TextRecognitionDrawPlan.Empty;
            Visible = !_plan.Lines.IsDefaultOrEmpty;
            Invalidate();
        }
    }

    /// <summary>重ね表示の外観を取得または設定する。</summary>
    /// <value>既定は <see cref="TextRecognitionAppearance.Default"/>。</value>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TextRecognitionAppearance Appearance
    {
        get => _appearance;
        set
        {
            _appearance = value ?? TextRecognitionAppearance.Default;
            Invalidate();
        }
    }

    /// <summary>重ねる画像を取得または設定する。</summary>
    /// <value>null の場合は画像を描かない（ホストが下で描いている場合）。</value>
    /// <remarks><b>複製は設定したときだけ</b>行う（描画のたびに全面を複製しない）。</remarks>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public EsReadOnlyBitmap? Source
    {
        get => null;
        set
        {
            _image?.Dispose();
            _image = value is null ? null : EsBitmapDrawingInterop.ToDrawingBitmap(value);
            Invalidate();
        }
    }

    /// <summary>画像の表示矩形（DIP）を取得または設定する。</summary>
    /// <value>null の場合は画像を描かない。</value>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public EsRect? SourceBounds
    {
        get => _sourceBounds;
        set
        {
            _sourceBounds = value;
            Invalidate();
        }
    }

    /// <summary>画像の無い部分を埋める色を取得または設定する。</summary>
    /// <value>既定は <see cref="SystemColors.Control"/>。</value>
    /// <remarks>コントロールは透明にできないため、面全体をこの色で埋めてから画像と計画を描く。</remarks>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color BackgroundColor { get; set; } = SystemColors.Control;

    /// <summary>文字の描画に使う基準のフォントを取得または設定する。</summary>
    /// <value>既定は <see cref="Control.DefaultFont"/>。 文字の大きさは行ごとにこのフォントから作る。</value>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DrawingFont BaseFont { get; set; } = DefaultFont;

    /// <inheritdoc />
    public TextRecognitionTextMetrics Measure(string text, double fontSize)
    {
        _measurer ??= new TextRecognitionTextMeasurer(GetFont);
        return _measurer.Measure(text, fontSize);
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        base.OnPaint(e);

        PaintTo(e.Graphics, ClientSize, (float)DpiScaler.ToScaling(DeviceDpi));
    }

    /// <summary>面へ計画を描く。</summary>
    /// <param name="graphics">描画先。</param>
    /// <param name="clientSize">面の大きさ（物理ピクセル）。</param>
    /// <param name="scaling">DIP から物理ピクセルへの倍率。</param>
    /// <remarks>
    /// <b>描画だけを切り出す</b>: ウィンドウ（ハンドル）を作らずに画素を検証できるようにするため、
    /// <see cref="OnPaint"/> からもテストからも本メソッドを呼ぶ。
    /// </remarks>
    internal void PaintTo(Graphics graphics, Size clientSize, float scaling)
    {
        ArgumentNullException.ThrowIfNull(graphics);

        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

        var state = graphics.Save();
        try
        {
            graphics.ScaleTransform(scaling, scaling);

            // 面の下（画像の外側）を背景色で埋める（コントロールは透明にできない）
            using (var background = new DrawingBrush(BackgroundColor))
            {
                graphics.FillRectangle(background, 0, 0, clientSize.Width / scaling, clientSize.Height / scaling);
            }

            if (_image is { } image && _sourceBounds is { } area)
            {
                graphics.DrawImage(image, area.ToRectangleF());
            }

            DrawPlan(graphics);
        }
        finally
        {
            graphics.Restore(state);
        }
    }

    /// <summary>行の下地・選択・枠線・文字を描く。</summary>
    /// <param name="graphics">描画先（DIP）。</param>
    private void DrawPlan(Graphics graphics)
    {
        if (_plan.Lines.IsDefaultOrEmpty)
        {
            return;
        }

        // 行の下地 → 選択 → 枠線 → 文字（順序は TextRecognitionDrawPlan が定める外部仕様）
        using (var line = new DrawingBrush(_appearance.LineBackgroundColor))
        {
            foreach (var item in _plan.Lines)
            {
                graphics.FillRectangle(line, item.Bounds.ToRectangleF());
            }
        }

        using (var selection = new DrawingBrush(_appearance.SelectionColor))
        {
            foreach (var rect in _plan.SelectionRects)
            {
                graphics.FillRectangle(selection, rect.ToRectangleF());
            }
        }

        if (_plan.BorderThickness > 0)
        {
            using var border = new Pen(_appearance.BorderColor, (float)_plan.BorderThickness);
            foreach (var item in _plan.Lines)
            {
                graphics.DrawRectangle(border, item.Bounds.ToRectangleF());
            }
        }

        using var text = new DrawingBrush(_appearance.TextColor);
        using var format = TextRecognitionTextMeasurer.CreateFormat(measurable: false);

        foreach (var item in _plan.Lines)
        {
            if (string.IsNullOrEmpty(item.Text))
            {
                continue;
            }

            var bounds = item.Bounds.ToRectangleF();
            var clip = graphics.Clip;
            try
            {
                // 行の領域の外へはみ出さない（認識した文字列の幅は元画像と一致しない）
                graphics.SetClip(bounds);
                graphics.DrawString(
                    item.Text,
                    GetFont(item.FontSize),
                    text,
                    new PointF((float)item.TextX, (float)item.TextY),
                    format);
            }
            finally
            {
                graphics.Clip = clip;
            }
        }
    }

    /// <summary>大きさに対応するフォントを取得する（初回だけ生成する）。</summary>
    /// <param name="fontSize">文字の大きさ（DIP）。</param>
    /// <returns>フォント。</returns>
    private DrawingFont GetFont(double fontSize)
    {
        if (_fonts.TryGetValue(fontSize, out var cached))
        {
            return cached;
        }

        var font = new DrawingFont(
            BaseFont.FontFamily,
            Math.Max(1, (float)fontSize),
            BaseFont.Style,
            GraphicsUnit.Pixel);
        _fonts[fontSize] = font;
        return font;
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (var font in _fonts.Values)
            {
                font.Dispose();
            }

            _fonts.Clear();
            _image?.Dispose();
            _image = null;
        }

        base.Dispose(disposing);
    }
}
