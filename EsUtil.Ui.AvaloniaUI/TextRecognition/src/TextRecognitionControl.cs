using Avalonia.Controls;
using Avalonia;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Input.Platform;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Avalonia.Threading;
using EsUtil.Platform.Core;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Ocr;
using EsUtil.Ui.AvaloniaUI.Interop;
using EsUtil.Ui.AvaloniaUI.Interop.Imaging;
using EsUtil.Ui.AvaloniaUI.TextRecognition.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using AvPen = Avalonia.Media.Pen;

namespace EsUtil.Ui.AvaloniaUI.TextRecognition;

/// <summary>画像を文字認識し、その結果を画像の上へ重ねて表示するコントロール（Avalonia UI 版）。</summary>
/// <remarks>
/// <b>認識も表示も本コントロールが行う</b>: ホストは画像（<see cref="Source"/>）と、画像の表示矩形
/// （<see cref="ImageDisplayRect"/>）を設定し、<see cref="RecognizeAsync"/> を呼ぶだけでよい。<br/>
/// <b>判断と計算はコアが持つ</b>: エンジンの生成は <see cref="Factory"/>（<see cref="ITextRecognizerFactory"/>。
/// ホストが渡す）、前処理・行の組み立ては <see cref="TextRecognitionCore"/>、選択の範囲と描画計画は
/// <see cref="TextRecognitionPresenter"/>（`EsUtil.Feature.TextRecognition.Core`）が単一所有する。 本クラスは
/// 描画 API への写像と、入力の転送だけを行う。<br/>
/// <b>文字はコアが決めた位置（TextX / TextY）から描く</b>（UI 側で中央へ寄せると選択の矩形とずれる）。
/// </remarks>
public sealed class TextRecognitionControl : Control, ITextRecognitionTextMeasurer, Avalonia.Rendering.ICustomHitTest
{
    private TopLevel? _attachedTopLevel;
    private readonly TextRecognitionPresenter _presentation;
    private TextRecognitionCore? _core;
    private ITextRecognizerFactory? _factory;
    private EsReadOnlyBitmap? _source;
    private TextRecognitionDrawPlan _plan = TextRecognitionDrawPlan.Empty;
    private IBrush? _lineBrush;
    private IBrush? _selectionBrush;
    private IBrush? _textBrush;
    private IBrush? _borderBrush;
    private ILogger _log = NullLogger.Instance;
    private string? _logPrefix;
    private bool _isSelectingText;
    private readonly ContextMenu _selectionContextMenu;
    private readonly MenuItem _copyMenuItem;

    /// <summary>文字認識のコントロールを初期化する（エンジンはホストが設定する）。</summary>
    public TextRecognitionControl()
        : this(null)
    {
    }

    /// <summary>文字認識のコントロールを初期化する。</summary>
    /// <param name="factory">エンジンを選ぶ仕組み（ホストが渡す）。 null の場合は認識できない。</param>
    public TextRecognitionControl(ITextRecognizerFactory? factory)
    {
        // 透明な面でもマウス選択を受け取り、Ctrl+C はウィンドウへ届いたキーでコピーする。
        IsHitTestVisible = true;
        IsTabStop = true;
        Focusable = true;
        ClipToBounds = true;
        _presentation = new TextRecognitionPresenter { Measurer = this };
        _presentation.Changed += OnPresentationChanged;
        Factory = factory;
        RebuildBrushes();
        ActualThemeVariantChanged += (_, _) => ApplyAppearance();
        DoubleTapped += OnControlDoubleTapped;
        _copyMenuItem = new MenuItem { Header = "コピー" };
        _copyMenuItem.Click += (_, _) => _ = TryCopySelectedTextAsync();
        _selectionContextMenu = new ContextMenu();
        _selectionContextMenu.Items.Add(_copyMenuItem);
    }

    /// <summary>結果・選択・計画が変わったときに発生する。</summary>
    public event EventHandler? Changed;

    /// <summary>エンジンを選ぶ仕組みを取得または設定する（ホストが渡す）。</summary>
    /// <value>null の場合は認識できない（表示だけを行う）。</value>
    /// <remarks><b>本コントロールはエンジンの実装を作らない</b>（OneOCR / RapidOCR の実装は EsUtil の Engines が持つ）。</remarks>
    public ITextRecognizerFactory? Factory
    {
        get => _factory;
        set
        {
            if (ReferenceEquals(_factory, value))
            {
                return;
            }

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
    public string? LogPrefix
    {
        get => _core?.LogPrefix ?? _logPrefix;
        set
        {
            _logPrefix = value;
            TextRecognitionLogMessage.Prefix = string.IsNullOrWhiteSpace(value)
                ? TextRecognitionLogMessage.DefaultPrefix
                : value;
            if (_core is not null)
            {
                _core.LogPrefix = value;
            }
        }
    }

    /// <summary>表示の状態（結果・選択・表示矩形・実測・描画計画）を取得する。</summary>
    public TextRecognitionPresenter Presentation => _presentation;

    /// <summary>認識する画像を取得または設定する。</summary>
    /// <value>null の場合は認識しない。 破棄は設定した側が行う。</value>
    /// <remarks>差し替えると前の結果と選択を捨てる（結果は画像に属する）。</remarks>
    public EsReadOnlyBitmap? Source
    {
        get => _source;
        set
        {
            if (ReferenceEquals(_source, value))
            {
                return;
            }

            _source = value;
            _presentation.Clear();
        }
    }

    /// <summary>画像の表示矩形（プレビューの座標・DIP）を取得または設定する。</summary>
    /// <value>既定は空（計画も空になる）。</value>
    public EsRect ImageDisplayRect
    {
        get => _presentation.ImageDisplayRect;
        set => _presentation.ImageDisplayRect = value;
    }

    /// <summary>指定するエンジンを取得または設定する。</summary>
    /// <value>既定は <see cref="TextRecognitionEngine.Auto"/>（OneOCR → RapidOCR → Windows の OCR の順に試す）。</value>
    public TextRecognitionEngine Engine
    {
        get => _core?.Engine ?? TextRecognitionEngine.Auto;
        set
        {
            if (_core is not null)
            {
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
    /// <value>未認識の場合は null。</value>
    public TextRecognitionDocument? Document => _presentation.Document;

    /// <summary>認識した結果を持っているかどうかを取得する。</summary>
    public bool HasDocument => _presentation.HasDocument;

    /// <summary>選択の範囲を取得または設定する。</summary>
    public TextRecognitionTextRange? Selection
    {
        get => _presentation.Selection;
        set => _presentation.Selection = value;
    }

    /// <summary>選択した文字があるかどうかを取得する。</summary>
    public bool HasSelection => Selection is { IsEmpty: false };

    /// <summary>重ね表示の外観を取得または設定する。</summary>
    /// <value>既定は <see cref="TextRecognitionAppearance.Default"/>。</value>
    public TextRecognitionAppearance Appearance
    {
        get => _presentation.Appearance;
        set
        {
            _presentation.Appearance = value;
            ApplyAppearance();
        }
    }

    /// <summary>表示する計画を取得または設定する。</summary>
    /// <value>状態が変わると自動で更新される（明示的に差し替えることもできる）。</value>
    public TextRecognitionDrawPlan Plan
    {
        get => _plan;
        set
        {
            _plan = value ?? TextRecognitionDrawPlan.Empty;
            InvalidateVisual();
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

        var document = await core.RecognizeAsync(image, TextRecognitionMode.Region, cancellationToken)
            .ConfigureAwait(true);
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
    /// <returns>コピーする文字列。 結果が無い場合は空文字。</returns>
    public string GetText() => _presentation.GetText();

    /// <summary>指定した取り出し方で文字列を求める。</summary>
    /// <param name="mode">取り出し方（行・1 行・表・語）。</param>
    /// <param name="clickPoint">語モードのときに対象の語を指す位置（元画像ピクセル）。</param>
    /// <returns>取り出した文字列。</returns>
    public string GetText(TextRecognitionMode mode, EsPointInt? clickPoint = null)
        => _presentation.GetText(mode, clickPoint);

    /// <summary>選択した文字だけをクリップボードへコピーする。</summary>
    /// <returns>選択があり、クリップボードへ書けた場合は <see langword="true"/>。</returns>
    /// <remarks>クリップボードへ書けなかった場合は Warning で記録する（選択が無い場合は記録しない）。</remarks>
    public async Task<bool> TryCopySelectedTextAsync()
    {
        if (!HasSelection)
        {
            return false;
        }

        var text = GetText();
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        if (TopLevel.GetTopLevel(this)?.Clipboard is not { } clipboard)
        {
            _log.LogCopyRejected(TextRecognitionLogMessage.ClipboardUnavailableReason);
            return false;
        }

        try
        {
            await clipboard.SetTextAsync(text).ConfigureAwait(true);
            return true;
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // クリップボードが使用中の場合はコピーできなかったと返す（例外は利用者向けの結果にしない）。
            _log.LogCopyFailed(ex);
            return false;
        }
    }

    /// <summary>すべてを選択する。</summary>
    public void SelectAll() => _presentation.SelectAll();

    /// <summary>選択を解除する。</summary>
    public void ClearSelection() => _presentation.ClearSelection();

    /// <summary>押した位置から文字の選択を始める。</summary>
    /// <param name="displayPoint">表示座標（DIP）の位置。</param>
    /// <returns>文字の上だった場合は <see langword="true"/>（ホストはパンを行わない）。</returns>
    public bool TryBeginSelection(EsPoint displayPoint) => _presentation.TryBeginSelection(displayPoint);

    /// <summary>ドラッグ中の位置まで選択を広げる。</summary>
    /// <param name="displayPoint">表示座標（DIP）の位置。</param>
    public void ExtendSelection(EsPoint displayPoint) => _presentation.ExtendSelection(displayPoint);

    /// <summary>押した位置の語を選ぶ（ダブルクリック相当）。</summary>
    /// <param name="displayPoint">表示座標（DIP）の位置。</param>
    /// <returns>語を選べた場合は <see langword="true"/>。</returns>
    public bool TrySelectWordAt(EsPoint displayPoint) => _presentation.TrySelectWordAt(displayPoint);

    /// <summary>可用性を測り直す。</summary>
    /// <returns>測り直した可用性。</returns>
    public TextRecognitionAvailability RefreshAvailability()
        => _core?.RefreshAvailability() ?? TextRecognitionAvailability.Unavailable();

    /// <inheritdoc />
    public TextRecognitionTextMetrics Measure(string text, double fontSize)
        => TextRecognitionTextMeasurer.Instance.Measure(text, fontSize);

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
            var radius = Math.Max(0, _presentation.Appearance.HighlightCornerRadius);
            foreach (var text in _plan.Lines)
            {
                var rect = text.Bounds.ToAvaloniaRect();
                context.DrawRectangle(line, null, new Avalonia.RoundedRect(rect, radius), default);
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
            var radius = Math.Max(0, _presentation.Appearance.HighlightCornerRadius);
            foreach (var text in _plan.Lines)
            {
                context.DrawRectangle(null, pen, new Avalonia.RoundedRect(text.Bounds.ToAvaloniaRect(), radius), default);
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
                maxWidth: Math.Max(1, text.Bounds.Width),
                maxHeight: Math.Max(1, text.Bounds.Height));

            using (context.PushClip(text.Bounds.ToAvaloniaRect()))
            {
                layout.Draw(context, new Avalonia.Point(text.TextX, text.TextY));
            }
        }
    }

    /// <summary>視覚ツリーへ接続したときに、Ctrl+C をウィンドウから受け取る。</summary>
    /// <param name="e">接続の引数。</param>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (TopLevel.GetTopLevel(this) is { } topLevel)
        {
            _attachedTopLevel = topLevel;
            topLevel.AddHandler(KeyDownEvent, OnTopLevelKeyDown, RoutingStrategies.Tunnel, true);
        }
    }

    /// <summary>視覚ツリーから切り離されたときに、ウィンドウのキー監視を解除する。</summary>
    /// <param name="e">切断の引数。</param>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_attachedTopLevel is { } topLevel)
        {
            topLevel.RemoveHandler(KeyDownEvent, OnTopLevelKeyDown);
            _attachedTopLevel = null;
        }

        base.OnDetachedFromVisualTree(e);
    }

    /// <summary>ウィンドウへ届いた Ctrl+C を選択した文字のコピーへ接続する。</summary>
    /// <param name="sender">送信元。</param>
    /// <param name="e">キーの引数。</param>
    private void OnTopLevelKeyDown(object? sender, KeyEventArgs e)
    {
        _ = sender;
        if (e.Key == Key.C
            && (e.KeyModifiers & KeyModifiers.Control) != 0)
        {
            _ = TryCopySelectedTextAsync();
            e.Handled = HasSelection;
        }
    }

    /// <summary>状態の変化を計画へ反映する（UI スレッドへ移す）。</summary>
    /// <param name="sender">送信元。</param>
    /// <param name="e">イベントの引数。</param>
    /// <remarks>
    /// <b>認識は背景で終わる</b>: 結果の通知は認識したスレッドから来るため、UI の要素へ触る前に
    /// UI スレッドへ移す（移さないと「別のスレッドが所有している」例外になる。 実測 2026-12-03）。
    /// </remarks>
    private void OnPresentationChanged(object? sender, EventArgs e)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            RefreshPlan();
            return;
        }

        Dispatcher.UIThread.Post(RefreshPlan);
    }

    /// <summary>計画を作り直して再描画を予約する。</summary>
    private void RefreshPlan()
    {
        _plan = _presentation.ResolveDrawPlan();
        InvalidateVisual();
        RaiseChanged();
    }

    /// <summary>外観からブラシを作り直す。</summary>
    private void ApplyAppearance()
    {
        var appearance = _presentation.Appearance;
        _lineBrush = SolidColorBrushCache.GetOrCreate(appearance.HighlightColor);
        _selectionBrush = ResolveSelectionBrush();
        _textBrush = SolidColorBrushCache.GetOrCreate(appearance.TextColor);
        _borderBrush = SolidColorBrushCache.GetOrCreate(appearance.BorderColor);
        InvalidateVisual();
    }

    /// <summary>OS または UI の既定の選択色をブラシへ解決する。</summary>
    /// <returns>テーマの選択ブラシ。取得できない場合は既定のアクセント色。</returns>
    private IBrush ResolveSelectionBrush()
    {
        if (this.TryFindResource("TextControlSelectionHighlightColor", out var selectionResource))
        {
            if (selectionResource is IBrush brush)
            {
                return brush;
            }

            if (selectionResource is Color color)
            {
                return new SolidColorBrush(color);
            }
        }

        if (this.TryFindResource("SystemControlHighlightListAccentLowBrush", out var resource))
        {
            if (resource is IBrush brush)
            {
                return brush;
            }

            if (resource is Color color)
            {
                return new SolidColorBrush(color);
            }
        }

        if (this.TryFindResource("SystemAccentColor", out var accentResource)
            && accentResource is Color accent)
        {
            return new SolidColorBrush(accent);
        }

        return SolidColorBrushCache.GetOrCreate(0x993399FFu);
    }

    /// <summary>外観からブラシを作り直す。</summary>
    private void RebuildBrushes() => ApplyAppearance();

    /// <summary>透明な全面をヒットテストの対象にする。</summary>
    /// <param name="point">コントロール内の位置。</param>
    /// <returns>コントロールの矩形内の場合は <see langword="true"/>。</returns>
    bool Avalonia.Rendering.ICustomHitTest.HitTest(Point point)
        => IsVisible && IsHitTestVisible && new Rect(Bounds.Size).Contains(point);

    /// <summary>マウスの押下から文字の選択を始める。</summary>
    /// <param name="e">ポインターの引数。</param>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var point = e.GetCurrentPoint(this);
        if (point.Properties.IsRightButtonPressed)
        {
            var position = e.GetPosition(this);
            if (_presentation.ContainsSelectionPoint(new EsPoint(position.X, position.Y)))
            {
                _copyMenuItem.IsEnabled = HasSelection;
                _selectionContextMenu.Open(this);
                e.Handled = true;
            }

            return;
        }

        if (!point.Properties.IsLeftButtonPressed)
        {
            return;
        }

        if (!_presentation.TryBeginSelection(new EsPoint(e.GetPosition(this).X, e.GetPosition(this).Y)))
        {
            return;
        }

        Focus();
        _isSelectingText = true;
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    /// <summary>ドラッグ中の位置まで文字の選択を広げる。</summary>
    /// <param name="e">ポインターの引数。</param>
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!_isSelectingText)
        {
            return;
        }

        var position = e.GetPosition(this);
        _presentation.ExtendSelection(new EsPoint(position.X, position.Y));
        e.Handled = true;
    }

    /// <summary>ポインターの離上で文字の選択を終了する。</summary>
    /// <param name="e">ポインターの引数。</param>
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!_isSelectingText)
        {
            return;
        }

        _isSelectingText = false;
        e.Pointer.Capture(null);
        e.Handled = true;
    }

    /// <summary>ダブルクリックした位置の語を選ぶ。</summary>
    /// <param name="sender">送信元。</param>
    /// <param name="e">ダブルクリックの引数。</param>
    private void OnControlDoubleTapped(object? sender, TappedEventArgs e)
    {
        _ = sender;
        var position = e.GetPosition(this);
        if (_presentation.TrySelectWordAt(new EsPoint(position.X, position.Y)))
        {
            Focus();
            e.Handled = true;
        }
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
}
