using System.ComponentModel;
using System.Drawing.Drawing2D;
using EsUtil.Platform.Core.Coord;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Ocr;
using EsUtil.Platform.Core.Native.Win;
using EsUtil.Ui.WinForms.Interop;
using EsUtil.Ui.WinForms.Interop.Imaging;
using EsUtil.Ui.WinForms.TextRecognition.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using DrawingBrush = System.Drawing.SolidBrush;
using DrawingFont = System.Drawing.Font;

namespace EsUtil.Ui.WinForms.TextRecognition;

/// <summary>画像を文字認識し、その結果を画像の上へ重ねて表示するコントロール（WinForms 版）。</summary>
/// <remarks>
/// <b>認識も表示も本コントロールが行う</b>: ホストは画像（<see cref="Source"/>）と、画像の表示矩形
/// （<see cref="ImageDisplayRect"/>）を設定し、<see cref="RecognizeAsync"/> を呼ぶだけでよい。<br/>
/// <b>画像も自分で描く</b>: WinForms のコントロールは下の兄弟コントロールと合成できないため、
/// 画像の上へ重ねるには自分の面へ画像を描いてから塗る（<see cref="Source"/> を設定した場合だけ）。<br/>
/// <b>判断と計算はコアが持つ</b>: エンジンの生成は <see cref="Factory"/>（<see cref="ITextRecognizerFactory"/>。
/// ホストが渡す）、前処理・行の組み立ては <see cref="TextRecognitionCore"/>、選択の範囲と描画計画は
/// <see cref="TextRecognitionPresenter"/>（`EsUtil.Feature.TextRecognition.Core`）が単一所有する。 本クラスは
/// GDI+ への写像と、入力の転送だけを行う。<br/>
/// <b>文字はコアが決めた位置（TextX / TextY）から描く</b>（UI 側で中央へ寄せると選択の矩形とずれる）。
/// </remarks>
public sealed class TextRecognitionControl : Control, ITextRecognitionTextMeasurer
{
    /// <summary>選択した文字をコピーする Windows のクリップボード。</summary>
    private static readonly WinClipboard s_clipboard = new();

    /// <summary>文字の描画に使うフォントのキャッシュ（大きさごとに 1 つ）。</summary>
    private readonly Dictionary<double, DrawingFont> _fonts = [];

    /// <summary>文字の実寸を測る仕組み（初回の測定で作る）。</summary>
    private TextRecognitionTextMeasurer? _measurer;

    private readonly TextRecognitionPresenter _presentation;
    private TextRecognitionCore? _core;
    private ITextRecognizerFactory? _factory;
    private TextRecognitionDrawPlan _plan = TextRecognitionDrawPlan.Empty;
    private EsReadOnlyBitmap? _source;
    private DrawingBitmapLease? _imageLease;
    private EsRect? _sourceBounds;
    private bool _isSelectingText;
    private double _clientToPixelScaling = DpiScaler.StandardScaling;
    private ILogger _log = NullLogger.Instance;
    private string? _logPrefix;
    private readonly ContextMenuStrip _selectionContextMenu;
    private readonly ToolStripMenuItem _copyMenuItem;

    /// <summary>文字認識のコントロールを初期化する（エンジンはホストが設定する）。</summary>
    public TextRecognitionControl()
        : this(null)
    {
    }

    /// <summary>文字認識のコントロールを初期化する。</summary>
    /// <param name="factory">エンジンを選ぶ仕組み（ホストが渡す）。 null の場合は認識できない。</param>
    public TextRecognitionControl(ITextRecognizerFactory? factory)
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw | ControlStyles.Selectable,
            true);
        TabStop = true;
        _presentation = new TextRecognitionPresenter { Measurer = this };
        _presentation.Changed += OnPresentationChanged;
        Factory = factory;
        _copyMenuItem = new ToolStripMenuItem("コピー");
        _copyMenuItem.Click += (_, _) => _ = TryCopyAsync();
        _selectionContextMenu = new ContextMenuStrip { ShowImageMargin = false };
        _selectionContextMenu.Items.Add(_copyMenuItem);
    }

    /// <summary>結果・選択・計画が変わったときに発生する。</summary>
    public event EventHandler? Changed;

    /// <summary>エンジンを選ぶ仕組みを取得または設定する（ホストが渡す）。</summary>
    /// <value>null の場合は認識できない（表示だけを行う）。</value>
    /// <remarks><b>本コントロールはエンジンの実装を作らない</b>（OneOCR / RapidOCR の実装は EsUtil の Engines が持つ）。</remarks>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ITextRecognizerFactory? Factory
    {
        get => _factory;
        set
        {
            if (ReferenceEquals(_factory, value))
            {
                return;
            }

            _core?.InvalidateRecognitionRequests();
            _factory = value;
            _core = value is null
                ? null
                : new TextRecognitionCore(value)
                {
                    Logger = _log,
                    LogPrefix = _logPrefix,
                };
        }
    }

    /// <summary>ログの出力先を取得または設定する。</summary>
    /// <value>ロガー。 null を設定すると <see cref="NullLogger"/> になる。</value>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ILogger Logger
    {
        get => _log;
        set
        {
            _log = value ?? NullLogger.Instance;
            if (_core is not null)
            {
                _core.Logger = _log;
            }
        }
    }

    /// <summary>ログの接頭辞を取得または設定する（ロガーと一緒に設定する）。</summary>
    /// <value>接頭辞。 null または空白を設定すると既定値へ戻す。</value>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? LogPrefix
    {
        get => _core?.LogPrefix ?? _logPrefix;
        set
        {
            _logPrefix = value;
            if (_core is not null)
            {
                _core.LogPrefix = value;
            }
        }
    }

    /// <summary>認識する画像を取得または設定する。</summary>
    /// <value>null の場合は認識せず、画像も描かない。 破棄は設定した側が行う。</value>
    /// <remarks><b>GDI+ ビットマップは設定したときだけリースを取得する</b>（描画のたびに複製しない。同一ソースは共有する）。</remarks>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public EsReadOnlyBitmap? Source
    {
        get => _source;
        set
        {
            if (ReferenceEquals(_source, value))
            {
                return;
            }

            _core?.InvalidateRecognitionRequests();
            _source = value;
            _imageLease?.Dispose();
            _imageLease = value is { IsDisposed: false } available
                ? EsBitmapDrawingInterop.AcquireDrawingBitmap(available)
                : null;
            _presentation.Clear();
            Invalidate();
        }
    }

    /// <summary>画像の表示矩形（プレビューの座標・DIP）を取得または設定する。</summary>
    /// <value>空の場合は画像を描かない。</value>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public EsRect ImageDisplayRect
    {
        get => _presentation.ImageDisplayRect;
        set
        {
            _sourceBounds = value.IsEmpty ? null : value;
            _presentation.ImageDisplayRect = value;
            Invalidate();
        }
    }


    /// <summary>指定するエンジンを取得または設定する。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TextRecognitionEngine Engine
    {
        get => _core?.Engine ?? TextRecognitionEngine.Auto;
        set
        {
            if (_core is not null)
            {
                _core.InvalidateRecognitionRequests();
                _core.Engine = value;
            }
        }
    }

    /// <summary>実際に使うエンジンを取得する。</summary>
    public TextRecognitionEngine ActiveEngine => _core?.ActiveEngine ?? TextRecognitionEngine.Auto;

    /// <summary>実際に使うエンジンの表示名を取得する。</summary>
    public string ActiveEngineName
        => _core?.ActiveEngineName ?? TextRecognitionEngines.GetDisplayName(TextRecognitionEngine.Auto);

    /// <summary>認識を実行できるかどうかを取得する。</summary>
    public bool IsAvailable => _core?.Availability.IsAvailable ?? false;

    /// <summary>認識した結果を取得する。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TextRecognitionDocument? Document
    {
        get => _presentation.Document;
        set => _presentation.SetDocument(value);
    }

    /// <summary>認識した結果を持っているかどうかを取得する。</summary>
    public bool HasDocument => _presentation.HasDocument;

    /// <summary>選択の範囲を取得または設定する。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TextRecognitionTextRange? Selection
    {
        get => _presentation.Selection;
        set => _presentation.Selection = value;
    }

    /// <summary>矩形選択方式の選択の範囲（元画像ピクセル）を取得または設定する。</summary>
    /// <value>選択が無い場合は null。</value>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public EsRectInt? RectangleSelection
    {
        get => _presentation.RectangleSelection;
        set => _presentation.RectangleSelection = value;
    }

    /// <summary>ドラッグで選択する方式を取得または設定する。</summary>
    /// <value>既定は行選択方式（<see cref="TextRecognitionSelectionMode.Line"/>）。</value>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TextRecognitionSelectionMode SelectionMode
    {
        get => _presentation.SelectionMode;
        set => _presentation.SelectionMode = value;
    }

    /// <summary>選択した文字があるかどうかを取得する。</summary>
    public bool HasSelection => _presentation.HasSelection;

    /// <summary>重ね表示の外観を取得または設定する。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TextRecognitionAppearance Appearance
    {
        get => _presentation.Appearance;
        set
        {
            _presentation.Appearance = value;
            Invalidate();
        }
    }

    /// <summary>表示する計画を取得または設定する。</summary>
    /// <remarks>
    /// <b>行が 1 つも無くても表示したままにする</b>: 本コントロールは画像も描くため、隠すと画像が消える。
    /// </remarks>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TextRecognitionDrawPlan Plan
    {
        get => _plan;
        set
        {
            _plan = value ?? TextRecognitionDrawPlan.Empty;
            Invalidate();
            RaiseChanged();
        }
    }

    /// <summary>画像を文字認識し、結果を重ねて表示する。</summary>
    /// <param name="cancellationToken">処理の取り消し。</param>
    /// <returns>認識結果。 実行できない・認識できなかった場合は null。</returns>
    /// <exception cref="InvalidOperationException"><see cref="Source"/> または <see cref="Factory"/> が設定されていない場合。</exception>
    public async Task<TextRecognitionDocument?> RecognizeAsync(CancellationToken cancellationToken = default)
    {
        if (_source is not { } image)
        {
            throw new InvalidOperationException("認識する画像（Source）が設定されていません。");
        }

        var core = _core ?? throw new InvalidOperationException(
            "エンジンを選ぶ仕組み（Factory）が設定されていません。");

        var requestGeneration = core.BeginRecognitionRequest();
        var document = await core.RecognizeAsync(image, TextRecognitionMode.Region, cancellationToken)
            .ConfigureAwait(true);
        if (!ReferenceEquals(_source, image)
            || !ReferenceEquals(_core, core)
            || !core.IsRecognitionRequestCurrent(requestGeneration))
        {
            return null;
        }

        _presentation.SetDocument(document);
        return document;
    }

    /// <summary>保存済みの結果を読み込む。</summary>
    /// <param name="imagePath">元画像のパス。</param>
    /// <returns>読み込めた場合は <see langword="true"/>。</returns>
    public bool TryLoadForImage(string imagePath)
    {
        if (_core is null || !_core.TryLoadForImage(imagePath, out var document))
        {
            return false;
        }

        _core.InvalidateRecognitionRequests();
        _presentation.SetDocument(document);
        return true;
    }

    /// <summary>結果を保存する。</summary>
    /// <param name="imagePath">元画像のパス。</param>
    /// <exception cref="InvalidOperationException">結果またはエンジンが設定されていない場合。</exception>
    /// <exception cref="IOException">ファイルへ書けない場合。</exception>
    public void SaveForImage(string imagePath)
    {
        var core = _core ?? throw new InvalidOperationException(
            "エンジンを選ぶ仕組み（Factory）が設定されていません。");
        var document = _presentation.Document
            ?? throw new InvalidOperationException("保存する結果がありません。");
        core.SaveForImage(imagePath, document);
    }

    /// <summary>コピーする文字列を求める（選択があればその範囲、無ければ全体）。</summary>
    public string GetText() => _presentation.GetText();

    /// <summary>指定した取り出し方で文字列を求める。</summary>
    /// <param name="mode">取り出し方（行・1 行・表・語）。</param>
    /// <param name="clickPoint">語モードのときに対象の語を指す位置（元画像ピクセル）。</param>
    /// <returns>取り出した文字列。</returns>
    public string GetText(TextRecognitionMode mode, EsPointInt? clickPoint = null)
        => _presentation.GetText(mode, clickPoint);

    /// <summary>選択した文字だけをクリップボードへコピーする。</summary>
    /// <returns>コピー操作の完了待ち。</returns>
    public async Task CopyAsync()
    {
        _ = await TryCopyAsync();
    }

    /// <summary>選択した文字だけをクリップボードへコピーし、成功判定を返す。</summary>
    /// <returns>選択があり、クリップボードへ書けた場合は <see langword="true"/>。</returns>
    /// <remarks>クリップボードへ書けなかった場合は Warning で記録する（選択が無い場合は記録しない）。</remarks>
    public Task<bool> TryCopyAsync()
    {
        if (!HasSelection)
        {
            return Task.FromResult(false);
        }

        var text = GetText();
        if (string.IsNullOrEmpty(text))
        {
            return Task.FromResult(false);
        }

        if (s_clipboard.TryWriteText(text))
        {
            return Task.FromResult(true);
        }

        _log.LogCopyRejected(TextRecognitionLogMessage.ClipboardRejectedReason, prefix: _logPrefix);
        return Task.FromResult(false);
    }

    /// <summary>すべてを選択する。</summary>
    public void SelectAll() => _presentation.SelectAll();

    /// <summary>選択を解除する。</summary>
    public void ClearSelection() => _presentation.ClearSelection();

    /// <summary>押した位置から文字の選択を始める。</summary>
    public bool TryBeginSelection(EsPoint displayPoint) => _presentation.TryBeginSelection(displayPoint);

    /// <summary>ドラッグ中の位置まで選択を広げる。</summary>
    public void ExtendSelection(EsPoint displayPoint) => _presentation.ExtendSelection(displayPoint);

    /// <summary>押した位置の語を選ぶ（ダブルクリック相当）。</summary>
    public bool TrySelectWordAt(EsPoint displayPoint) => _presentation.TrySelectWordAt(displayPoint);

    /// <summary>可用性を測り直す。</summary>
    /// <returns>測り直した可用性。</returns>
    public TextRecognitionAvailability RefreshAvailability()
        => _core?.RefreshAvailability() ?? TextRecognitionAvailability.CreateUnavailable();

    /// <inheritdoc />
    public TextRecognitionTextMetrics Measure(string text, double fontSize)
    {
        _measurer ??= new TextRecognitionTextMeasurer((size, scaling) =>
            new DrawingFont(Font.FontFamily, (float)(size * scaling), Font.Style, GraphicsUnit.Pixel));
        return _measurer.Measure(text, fontSize, DpiScaler.NormalizeScaling(_clientToPixelScaling));
    }

    /// <summary>使用するフォントが変わったときに、行ごとに作ったフォントと計画を作り直す。</summary>
    /// <param name="e">イベントの引数。</param>
    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);

        foreach (var font in _fonts.Values)
        {
            font.Dispose();
        }

        _fonts.Clear();
        _measurer = null;
        RefreshPlan();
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

        var state = graphics.Save();
        try
        {
            graphics.ScaleTransform(scaling, scaling);

            // 面の下（画像の外側）を背景色で埋める（コントロールは透明にできない）
            using (var background = new DrawingBrush(BackColor))
            {
                graphics.FillRectangle(background, 0, 0, clientSize.Width / scaling, clientSize.Height / scaling);
            }

            if (_imageLease?.Bitmap is { } image && _sourceBounds is { } area)
            {
                ImageRenderer.DrawScaled(graphics, image, area);
            }

            DrawPlan(graphics);
        }
        finally
        {
            graphics.Restore(state);
        }
    }

    /// <summary>状態の変化を計画へ反映する（UI スレッドへ移す）。</summary>
    /// <remarks>
    /// <b>認識は背景で終わる</b>: 結果の通知は認識したスレッドから来るため、UI の要素へ触る前に
    /// UI スレッドへ移す（移さないと「別のスレッドが所有している」例外になる）。
    /// </remarks>
    private void OnPresentationChanged(object? sender, EventArgs e)
    {
        if (InvokeRequired && IsHandleCreated)
        {
            BeginInvoke(RefreshPlan);
            return;
        }

        RefreshPlan();
    }

    /// <summary>計画を作り直して再描画を予約する。</summary>
    private void RefreshPlan()
    {
        _plan = _presentation.ResolveDrawPlan();
        Invalidate();
        RaiseChanged();
    }

    /// <summary>行の下地・選択・枠線・文字を描く。</summary>
    /// <param name="graphics">描画先（DIP）。</param>
    private void DrawPlan(Graphics graphics)
    {
        if (_plan.Lines.IsDefaultOrEmpty)
        {
            return;
        }

        var appearance = _presentation.Appearance;
        var radius = appearance.HighlightCornerRadius;
        using var text = new DrawingBrush(appearance.TextColor);
        using var format = TextRecognitionTextMeasurer.CreateFormat(measurable: false);

        foreach (var item in _plan.ResolveDrawItems())
        {
            switch (item.Kind)
            {
                case TextRecognitionDrawItemKind.LineBackground:
                    GdiFill.FillRoundRect(graphics, item.Bounds, radius, appearance.HighlightColor);
                    break;
                case TextRecognitionDrawItemKind.Selection:
                    GdiFill.FillRect(graphics, item.Bounds, appearance.SelectionColor);
                    break;
                case TextRecognitionDrawItemKind.Border:
                    DrawBorder(graphics, item, radius);
                    break;
                case TextRecognitionDrawItemKind.Text:
                    DrawText(graphics, item, text, format);
                    break;
            }
        }
    }

    private void DrawBorder(Graphics graphics, TextRecognitionDrawItem item, double radius)
    {
        var appearance = _presentation.Appearance;
        using var borderPen = new Pen(appearance.BorderColor, (float)_plan.BorderThickness);
        using var path = GdiFill.CreateRoundRect(item.Bounds, radius);
        graphics.DrawPath(borderPen, path);
    }

    private void DrawText(
        Graphics graphics,
        TextRecognitionDrawItem item,
        DrawingBrush text,
        System.Drawing.StringFormat format)
    {
        if (string.IsNullOrEmpty(item.Text))
        {
            return;
        }

        var bounds = item.Bounds.ToRectangleF();
        var clip = graphics.Clip;
        try
        {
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
            Font.FontFamily,
            Math.Max(0.1f, (float)fontSize),
            Font.Style,
            GraphicsUnit.Pixel);
        _fonts[fontSize] = font;
        return font;
    }

    /// <summary>マウス押下から文字の選択を始める。</summary>
    /// <param name="e">マウスの引数。</param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnMouseDown(e);
        if ((e.Button & MouseButtons.Right) != 0)
        {
            var rightPoint = ToLocalDip(e.Location);
            if (_presentation.ContainsSelectionPoint(rightPoint))
            {
                _copyMenuItem.Enabled = HasSelection;
                _selectionContextMenu.Show(this, e.Location);
            }

            return;
        }

        if ((e.Button & MouseButtons.Left) == 0)
        {
            return;
        }

        var point = ToLocalDip(e.Location);
        if (_presentation.TryBeginSelection(point))
        {
            Focus();
            _isSelectingText = true;
            Capture = true;
        }
    }

    /// <summary>ドラッグ中の位置まで文字の選択を広げる。</summary>
    /// <param name="e">マウスの引数。</param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnMouseMove(e);
        if (!_isSelectingText)
        {
            return;
        }

        _presentation.ExtendSelection(ToLocalDip(e.Location));
    }

    /// <summary>マウスの離上で文字の選択を終了する。</summary>
    /// <param name="e">マウスの引数。</param>
    protected override void OnMouseUp(MouseEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnMouseUp(e);
        if (!_isSelectingText)
        {
            return;
        }

        _isSelectingText = false;
        Capture = false;
    }

    /// <summary>ダブルクリックした位置の語を選ぶ。</summary>
    /// <param name="e">マウスの引数。</param>
    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnMouseDoubleClick(e);
        if (_presentation.TrySelectWordAt(ToLocalDip(e.Location)))
        {
            Focus();
        }
    }

    /// <summary>Ctrl+Cで選択した文字をクリップボードへコピーする。</summary>
    /// <param name="e">キーの引数。</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnKeyDown(e);
        if (e.Control && e.KeyCode == Keys.C)
        {
            _ = TryCopyAsync();
            e.Handled = HasSelection;
            e.SuppressKeyPress = e.Handled;
        }
    }

    /// <summary>クライアント座標を表示座標（DIP）へ変換する。</summary>
    /// <param name="point">クライアント座標。</param>
    /// <returns>表示座標（DIP）。</returns>
    private EsPoint ToLocalDip(Point point)
    {
        var scaling = DpiScaler.NormalizeScaling(_clientToPixelScaling);
        return new EsPoint(point.X / scaling, point.Y / scaling);
    }

    /// <summary>ハンドルの生成時に DPI のスケーリング係数を取り込む。</summary>
    /// <param name="e">イベントの引数。</param>
    protected override void OnHandleCreated(EventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnHandleCreated(e);
        _clientToPixelScaling = DpiScaler.NormalizeScaling(DpiScaler.ToScaling(DeviceDpi));
        _measurer = null;
        RefreshPlan();
    }

    /// <summary>DPI の変更時に描画と文字の実寸を作り直す。</summary>
    /// <param name="deviceDpiOld">変更前の DPI。</param>
    /// <param name="deviceDpiNew">変更後の DPI。</param>
    protected override void RescaleConstantsForDpi(int deviceDpiOld, int deviceDpiNew)
    {
        base.RescaleConstantsForDpi(deviceDpiOld, deviceDpiNew);
        _clientToPixelScaling = DpiScaler.NormalizeScaling(DpiScaler.ToScaling(deviceDpiNew));
        _measurer = null;
        RefreshPlan();
    }

    /// <summary>結果の変更を購読者へ通知する。</summary>
    private void RaiseChanged()
    {
        var handler = Changed;
        if (handler is not null)
        {
            handler(this, EventArgs.Empty);
        }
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
            _imageLease?.Dispose();
            _imageLease = null;
        }

        base.Dispose(disposing);
    }
}
