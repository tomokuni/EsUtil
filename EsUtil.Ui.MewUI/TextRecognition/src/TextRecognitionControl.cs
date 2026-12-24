using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using Aprillz.MewUI.Text;
using EsUtil.Platform.Core.Coord;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Ocr;
using EsUtil.Platform.Core.Native.Win;
using EsUtil.Ui.MewUI.Interop;
using EsUtil.Ui.MewUI.TextRecognition.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace EsUtil.Ui.MewUI.TextRecognition;

/// <summary>画像を文字認識し、その結果を画像の上へ重ねて表示するコントロール（MewUI 版）。</summary>
/// <remarks>
/// <b>認識も表示も本コントロールが行う</b>: ホストは画像（<see cref="Source"/>）と、画像の表示矩形
/// （<see cref="ImageDisplayRect"/>）を設定し、<see cref="RecognizeAsync"/> を呼ぶだけでよい。<br/>
/// <b>判断と計算はコアが持つ</b>: エンジンの生成は <see cref="Factory"/>（<see cref="ITextRecognizerFactory"/>。
/// ホストが渡す）、前処理・行の組み立ては <see cref="TextRecognitionCore"/>、選択の範囲と描画計画は
/// <see cref="TextRecognitionPresenter"/>（`EsUtil.Feature.TextRecognition.Core`）が単一所有する。 本クラスは
/// 描画 API への写像と、入力の転送だけを行う。<br/>
/// <b>文字はコアが決めた位置（TextX / TextY）から描く</b>（UI 側で中央へ寄せると選択の矩形とずれる）。
/// </remarks>
public sealed class TextRecognitionControl : Control, ITextRecognitionTextMeasurer
{
    /// <summary>選択した文字をコピーする Windows のクリップボード。</summary>
    private static readonly WinClipboard s_clipboard = new();

    private readonly TextRecognitionPresenter _presentation;
    private TextRecognitionCore? _core;
    private ITextRecognizerFactory? _factory;
    private TextRecognitionDrawPlan _plan = TextRecognitionDrawPlan.Empty;
    private EsReadOnlyBitmap? _source;
    private bool _isSelectingText;
    private ILogger _log = NullLogger.Instance;
    private string? _logPrefix;
    private uint _measuredDpi = 96;
    private readonly ContextMenu _selectionContextMenu;
    private readonly Command _copyCommand;
    private readonly CommandScope _copyCommandScope;

    /// <summary>文字認識のコントロールを初期化する（エンジンはホストが設定する）。</summary>
    public TextRecognitionControl()
        : this(null)
    {
    }

    /// <summary>文字認識のコントロールを初期化する。</summary>
    /// <param name="factory">エンジンを選ぶ仕組み（ホストが渡す）。 null の場合は認識できない。</param>
    public TextRecognitionControl(ITextRecognizerFactory? factory)
    {
        IsHitTestVisible = true;
        Focusable = true;
        IsTabStop = true;
        _presentation = new TextRecognitionPresenter { Measurer = this };
        _presentation.Changed += OnPresentationChanged;
        Factory = factory;
        _copyCommand = new Command("text-recognition.copy", "コピー", null);
        _copyCommandScope = new CommandScope(null!);
        _copyCommandScope.Register(
            _copyCommand,
            this,
            static control => _ = control.TryCopyAsync(),
            static control => control.HasSelection);
        _selectionContextMenu = new ContextMenu();
        _selectionContextMenu.SetCommandTarget(CommandTarget.From(_copyCommandScope));
        _selectionContextMenu.AddItem("コピー", _copyCommand, null);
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
            if (_core is not null)
            {
                _core.LogPrefix = value;
            }
        }
    }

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

            _core?.InvalidateRecognitionRequests();
            _source = value;
            _presentation.Clear();
        }
    }

    /// <summary>画像の表示矩形（プレビューの座標・DIP）を取得または設定する。</summary>
    public EsRect ImageDisplayRect
    {
        get => _presentation.ImageDisplayRect;
        set => _presentation.ImageDisplayRect = value;
    }

    /// <summary>指定するエンジンを取得または設定する。</summary>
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
    public TextRecognitionDocument? Document
    {
        get => _presentation.Document;
        set => _presentation.SetDocument(value);
    }

    /// <summary>認識した結果を持っているかどうかを取得する。</summary>
    public bool HasDocument => _presentation.HasDocument;

    /// <summary>選択の範囲を取得または設定する。</summary>
    public TextRecognitionTextRange? Selection
    {
        get => _presentation.Selection;
        set => _presentation.Selection = value;
    }

    /// <summary>矩形選択方式の選択の範囲（元画像ピクセル）を取得または設定する。</summary>
    /// <value>選択が無い場合は null。</value>
    public EsRectInt? RectangleSelection
    {
        get => _presentation.RectangleSelection;
        set => _presentation.RectangleSelection = value;
    }

    /// <summary>ドラッグで選択する方式を取得または設定する。</summary>
    /// <value>既定は行選択方式（<see cref="TextRecognitionSelectionMode.Line"/>）。</value>
    public TextRecognitionSelectionMode SelectionMode
    {
        get => _presentation.SelectionMode;
        set => _presentation.SelectionMode = value;
    }

    /// <summary>選択した文字があるかどうかを取得する。</summary>
    public bool HasSelection => _presentation.HasSelection;

    /// <summary>重ね表示の外観を取得または設定する。</summary>
    public TextRecognitionAppearance Appearance
    {
        get => _presentation.Appearance;
        set => _presentation.Appearance = value;
    }

    /// <summary>表示する計画を取得または設定する。</summary>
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
    /// <returns>コピーする文字列。 結果が無い場合は空文字。</returns>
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

        if (!s_clipboard.TryWriteText(text))
        {
            _log.LogCopyRejected(TextRecognitionLogMessage.ClipboardRejectedReason, prefix: _logPrefix);
            return Task.FromResult(false);
        }

        return Task.FromResult(true);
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
        => _core?.RefreshAvailability() ?? TextRecognitionAvailability.CreateUnavailable();

    /// <inheritdoc />
    public TextRecognitionTextMetrics Measure(string text, double fontSize)
        => TextRecognitionTextMeasurer.Instance.Measure(text, fontSize);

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
        var dpi = (uint)Math.Round(DpiScaler.ToDpi(context.DpiScale));
        if (_measuredDpi != dpi)
        {
            _measuredDpi = dpi;
            TextRecognitionTextMeasurer.Dpi = dpi;
            RefreshPlan();
            return;
        }

        TextRecognitionTextMeasurer.Dpi = dpi;

        var appearance = _presentation.Appearance;
        var line = appearance.HighlightColor.ToMewUIColor();
        var selection = appearance.SelectionColor.ToMewUIColor();
        var border = appearance.BorderColor.ToMewUIColor();
        var text = appearance.TextColor.ToMewUIColor();
        var radius = Math.Max(0, appearance.HighlightCornerRadius);

        foreach (var item in _plan.ResolveDrawItems())
        {
            switch (item.Kind)
            {
                case TextRecognitionDrawItemKind.LineBackground:
                    var lineRect = item.Bounds.ToMewUIRect();
                    if (radius > 0)
                    {
                        context.FillRoundedRectangle(lineRect, radius, radius, line);
                    }
                    else
                    {
                        context.FillRectangle(lineRect, line);
                    }
                    break;
                case TextRecognitionDrawItemKind.Selection:
                    context.FillRectangle(item.Bounds.ToMewUIRect(), selection);
                    break;
                case TextRecognitionDrawItemKind.Border:
                    var borderRect = item.Bounds.ToMewUIRect();
                    if (radius > 0)
                    {
                        context.DrawRoundedRectangle(borderRect, radius, radius, border, _plan.BorderThickness);
                    }
                    else
                    {
                        context.DrawRectangle(borderRect, border, _plan.BorderThickness);
                    }
                    break;
                case TextRecognitionDrawItemKind.Text:
                    if (string.IsNullOrEmpty(item.Text))
                    {
                        continue;
                    }

                    var layout = ResolveLayout(context, item.Text, item.FontSize);
                    var options = new TextDrawOptions { Foreground = text };

                    context.Save();
                    context.IntersectClip(item.Bounds.ToMewUIRect());
                    try
                    {
                        context.Text.Draw(layout, new Point(item.TextX, item.TextY), in options);
                    }
                    finally
                    {
                        context.Restore();
                    }
                    break;
            }
        }
    }

    /// <summary>状態の変化を計画へ反映する（UI スレッドへ移す）。</summary>
    /// <remarks>
    /// <b>認識は背景で終わる</b>: 結果の通知は認識したスレッドから来るため、UI の要素へ触る前に
    /// UI スレッドへ移す（移さないと「別のスレッドが所有している」例外になる）。
    /// </remarks>
    private void OnPresentationChanged(object? sender, EventArgs e)
    {
        if (!Application.IsRunning)
        {
            // アプリがまだ初期化されていない（ウィンドウを作る前・単体テスト）場合はその場で反映する
            RefreshPlan();
            return;
        }

        if (Application.Current is not { } application || application.Dispatcher is not { } dispatcher)
        {
            RefreshPlan();
            return;
        }

        if (dispatcher.IsOnUIThread)
        {
            RefreshPlan();
            return;
        }

        dispatcher.BeginInvoke(RefreshPlan);
    }

    /// <summary>計画を作り直して再描画を予約する。</summary>
    private void RefreshPlan()
    {
        _plan = _presentation.ResolveDrawPlan();
        InvalidateVisual();
        RaiseChanged();
    }

    /// <summary>文字列と大きさに対応するレイアウトを取得する（初回だけ生成する）。</summary>
    /// <param name="context">描画先のコンテキスト（DPI の取得元）。</param>
    /// <param name="text">描画するテキスト。</param>
    /// <param name="fontSize">フォントサイズ（DIP）。</param>
    /// <returns>レイアウト。</returns>
    /// <remarks><b>実測と同じ組版を使う</b>（<see cref="TextRecognitionTextMeasurer.CreateLayout"/> が唯一の入口）。</remarks>
    private static ITextLayout ResolveLayout(IGraphicsContext context, string text, double fontSize)
    {
        var dpi = (uint)Math.Round(DpiScaler.ToDpi(context.DpiScale));
        return TextRecognitionTextMeasurer.CreateLayout(text, fontSize, dpi);
    }

    /// <summary>Ctrl+C で選択した文字をクリップボードへコピーする。</summary>
    /// <param name="e">キーの引数。</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.C && e.ControlKey)
        {
            _ = TryCopyAsync();
            e.Handled = HasSelection;
        }
    }

    /// <summary>ポインターの押下から文字の選択を始める。</summary>
    /// <param name="e">ポインターの引数。</param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.RightButton)
        {
            var rightPosition = e.GetPosition(this);
            if (_presentation.ContainsSelectionPoint(new EsPoint(rightPosition.X, rightPosition.Y)))
            {
                Focus();
                _selectionContextMenu.Show(this);
                e.Handled = true;
            }

            return;
        }

        if (!e.LeftButton)
        {
            return;
        }

        var position = e.GetPosition(this);
        if (_presentation.TryBeginSelection(new EsPoint(position.X, position.Y)))
        {
            Focus();
            _isSelectingText = true;
            CapturePointer();
            e.Handled = true;
        }
    }

    /// <summary>ドラッグ中の位置まで文字の選択を広げる。</summary>
    /// <param name="e">ポインターの引数。</param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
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
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_isSelectingText)
        {
            _isSelectingText = false;
            ReleasePointer();
            e.Handled = true;
        }
    }

    /// <summary>ダブルクリックした位置の語を選ぶ。</summary>
    /// <param name="e">ポインターの引数。</param>
    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        var position = e.GetPosition(this);
        if (_presentation.TrySelectWordAt(new EsPoint(position.X, position.Y)))
        {
            Focus();
            e.Handled = true;
        }
    }

    /// <summary>透明な全面をヒットテストの対象にする。</summary>
    /// <param name="point">ウィンドウ座標の位置。</param>
    /// <returns>コントロールの矩形内の場合はコントロール自身。</returns>
    protected override UIElement OnHitTest(Point point)
        => IsVisible && IsHitTestVisible && Bounds.Contains(point) ? this : null!;

    /// <summary>DPI が変わったときに文字レイアウトを作り直す。</summary>
    /// <param name="oldDpi">変更前の DPI。</param>
    /// <param name="newDpi">変更後の DPI。</param>
    protected override void OnDpiChanged(uint oldDpi, uint newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        _measuredDpi = newDpi;
        TextRecognitionTextMeasurer.Dpi = newDpi;
        RefreshPlan();
        InvalidateVisual();
    }

    /// <summary>ポインターのキャプチャを取得する。</summary>
    private void CapturePointer()
    {
        if (FindVisualRoot() is Window window)
        {
            window.CaptureMouse(this);
        }
    }

    /// <summary>ポインターのキャプチャを解放する。</summary>
    private void ReleasePointer()
    {
        if (FindVisualRoot() is Window window)
        {
            window.ReleaseMouseCapture();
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
