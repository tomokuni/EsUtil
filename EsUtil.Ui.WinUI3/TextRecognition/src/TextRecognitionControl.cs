using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Ocr;
using EsUtil.Platform.Core.Native.Win;
using EsUtil.Ui.WinUI3.Interop;
using EsUtil.Ui.WinUI3.TextRecognition.Logging;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace EsUtil.Ui.WinUI3.TextRecognition;

/// <summary>画像を文字認識し、その結果を画像の上へ重ねて表示するコントロール（WinUI 3 版）。</summary>
/// <remarks>
/// <b>認識も表示も本コントロールが行う</b>: ホストは画像（<see cref="Source"/>）と、画像の表示矩形
/// （<see cref="ImageDisplayRect"/>）を設定し、<see cref="RecognizeAsync"/> を呼ぶだけでよい。<br/>
/// <b>判断と計算はコアが持つ</b>: エンジンの生成は <see cref="Factory"/>（<see cref="ITextRecognizerFactory"/>。
/// ホストが渡す）、前処理・行の組み立ては <see cref="TextRecognitionCore"/>、選択の範囲と描画計画は
/// <see cref="TextRecognitionPresenter"/>（`EsUtil.Feature.TextRecognition.Core`）が単一所有する。 本クラスは
/// XAML の要素への写像と、入力の転送だけを行う。<br/>
/// <b>並べる順序は <see cref="TextRecognitionShapePlan"/> が単一所有する</b>（4 つの UI 版で重なり方を揃える）。
/// </remarks>
public sealed partial class TextRecognitionControl : Canvas, ITextRecognitionTextMeasurer
{
    private readonly TextRecognitionPresenter _presentation;
    private readonly WinClipboard _clipboard = new();
    private TextRecognitionCore? _core;
    private ITextRecognizerFactory? _factory;
    private TextRecognitionDrawPlan _plan = TextRecognitionDrawPlan.Empty;
    private EsReadOnlyBitmap? _source;
    private readonly SolidColorBrush _lineBrush = new(Colors.Transparent);
    private readonly SolidColorBrush _selectionBrush = new(Colors.Transparent);
    private readonly SolidColorBrush _textBrush = new(Colors.Transparent);
    private readonly SolidColorBrush _borderBrush = new(Colors.Transparent);
    private bool _isSelectingText;
    private int _refreshQueued;
    private ILogger _log = NullLogger.Instance;
    private string? _logPrefix;
    private readonly MenuFlyout _selectionContextMenu;
    private readonly MenuFlyoutItem _copyMenuItem;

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
        Background = new SolidColorBrush(Colors.Transparent);
        IsTabStop = true;
        _presentation = new TextRecognitionPresenter { Measurer = this };
        _presentation.Changed += OnPresentationChanged;
        Factory = factory;
        RebuildBrushes();
        ActualThemeChanged += (_, _) => RebuildBrushes();
        PointerPressed += OnPointerPressed;
        PointerMoved += OnPointerMoved;
        PointerReleased += OnPointerReleased;
        DoubleTapped += OnDoubleTapped;
        KeyDown += OnKeyDown;
        _copyMenuItem = new MenuFlyoutItem { Text = "コピー" };
        _copyMenuItem.Click += (_, _) => _ = TryCopyAsync();
        _selectionContextMenu = new MenuFlyout();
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
            TextRecognitionLogMessage.Prefix = string.IsNullOrWhiteSpace(value)
                ? TextRecognitionLogMessage.DefaultPrefix
                : value;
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
        set
        {
            _presentation.Appearance = value;
            RebuildBrushes();
        }
    }

    /// <summary>表示する計画を取得または設定する。</summary>
    public TextRecognitionDrawPlan Plan
    {
        get => _plan;
        set
        {
            _plan = value ?? TextRecognitionDrawPlan.Empty;
            Rebuild();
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

        if (!_clipboard.TryWriteText(text))
        {
            _log.LogCopyRejected(TextRecognitionLogMessage.ClipboardRejectedReason);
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

    /// <summary>状態の変化を計画へ反映する（UI スレッドへ移す）。</summary>
    /// <remarks>
    /// <b>認識は背景で終わる</b>: 結果の通知は認識したスレッドから来るため、UI の要素へ触る前に
    /// UI スレッドへ移す（移さないと「別のスレッドが所有している」例外になる）。<br/>
    /// <b>連続する変更は 1 回の再計画へまとめる</b>: ドラッグ中の選択の更新はマウスの移動のたびに届くため、
    /// 変更ごとに積むと再計画の実行が遅れて操作が遅れる（積んでいる間に次の変更が来たら、その 1 回で最新の状態を反映する）。
    /// </remarks>
    private void OnPresentationChanged(object? sender, EventArgs e)
    {
        if (Interlocked.Exchange(ref _refreshQueued, 1) != 0)
        {
            return;
        }

        if (!DispatcherQueue.TryEnqueue(() =>
        {
            Volatile.Write(ref _refreshQueued, 0);
            RefreshPlan();
        }))
        {
            Volatile.Write(ref _refreshQueued, 0);
        }
    }

    /// <summary>計画を作り直す。</summary>
    private void RefreshPlan()
    {
        _plan = _presentation.ResolveDrawPlan();
        Rebuild();
        RaiseChanged();
    }

    /// <summary>外観からブラシを作り直す。</summary>
    private void RebuildBrushes()
    {
        var appearance = _presentation.Appearance;
        _lineBrush.Color = appearance.HighlightColor.ToWinUIColor();
        _selectionBrush.Color = appearance.SelectionColor.ToWinUIColor();
        _textBrush.Color = appearance.TextColor.ToWinUIColor();
        _borderBrush.Color = appearance.BorderColor.ToWinUIColor();
        Rebuild();
    }

    /// <summary>計画の要素を並べ直す。</summary>
    private void Rebuild()
    {
        Children.Clear();

        foreach (var shape in TextRecognitionShapePlan.Resolve(_plan))
        {
            Children.Add(shape.Kind switch
            {
                TextRecognitionShapeKind.LineBackground => CreateRoundedRect(
                    shape.Bounds,
                    _lineBrush,
                    stroke: null,
                    0,
                    _presentation.Appearance.HighlightCornerRadius),
                TextRecognitionShapeKind.Selection => CreateRect(shape.Bounds, _selectionBrush, stroke: null, 0),
                TextRecognitionShapeKind.Border => CreateRoundedRect(
                    shape.Bounds,
                    fill: null,
                    _borderBrush,
                    _plan.BorderThickness,
                    _presentation.Appearance.HighlightCornerRadius),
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
            TextTrimming = TextTrimming.None,
            Width = Math.Max(0, shape.Bounds.Width),
            Height = Math.Max(0, shape.Bounds.Height),
            TextAlignment = Microsoft.UI.Xaml.TextAlignment.Left,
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
    private static Rectangle CreateRect(EsRect rect, Brush? fill, Brush? stroke, double thickness)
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

    /// <summary>角丸の矩形の図形を作る。</summary>
    /// <param name="rect">配置する矩形（表示座標）。</param>
    /// <param name="fill">塗るブラシ。</param>
    /// <param name="stroke">枠線のブラシ。</param>
    /// <param name="thickness">枠線の太さ。</param>
    /// <param name="radius">角丸の半径（DIP）。</param>
    /// <returns>角丸の矩形。</returns>
    private static Rectangle CreateRoundedRect(
        EsRect rect, Brush? fill, Brush? stroke, double thickness, double radius)
    {
        var resolvedRadius = Math.Max(0, radius);
        var shape = new Rectangle
        {
            Width = Math.Max(0, rect.Width),
            Height = Math.Max(0, rect.Height),
            RadiusX = resolvedRadius,
            RadiusY = resolvedRadius,
            Fill = fill,
            Stroke = stroke,
            StrokeThickness = thickness,
        };

        SetLeft(shape, rect.X);
        SetTop(shape, rect.Y);
        return shape;
    }

    /// <summary>ポインターの押下から文字の選択を始める。</summary>
    /// <param name="sender">送信元。</param>
    /// <param name="e">ポインターの引数。</param>
    private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        _ = sender;
        var point = e.GetCurrentPoint(this);
        if (point.Properties.IsRightButtonPressed)
        {
            var rightPosition = point.Position;
            if (_presentation.ContainsSelectionPoint(new EsPoint(rightPosition.X, rightPosition.Y)))
            {
                _copyMenuItem.IsEnabled = HasSelection;
                _selectionContextMenu.ShowAt(this, rightPosition);
                e.Handled = true;
            }

            return;
        }

        if (!point.Properties.IsLeftButtonPressed)
        {
            return;
        }

        var position = point.Position;
        var displayPoint = new EsPoint(position.X, position.Y);
        if (!_presentation.TryBeginSelection(displayPoint))
        {
            return;
        }

        _isSelectingText = true;
        Focus(FocusState.Programmatic);
        CapturePointer(e.Pointer);
        e.Handled = true;
    }

    /// <summary>ドラッグ中の位置まで文字の選択を広げる。</summary>
    /// <param name="sender">送信元。</param>
    /// <param name="e">ポインターの引数。</param>
    private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        _ = sender;
        if (!_isSelectingText)
        {
            return;
        }

        var position = e.GetCurrentPoint(this).Position;
        _presentation.ExtendSelection(new EsPoint(position.X, position.Y));
        e.Handled = true;
    }

    /// <summary>ポインターの離上で文字の選択を終了する。</summary>
    /// <param name="sender">送信元。</param>
    /// <param name="e">ポインターの引数。</param>
    private void OnPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        _ = sender;
        if (!_isSelectingText)
        {
            return;
        }

        _isSelectingText = false;
        ReleasePointerCapture(e.Pointer);
        e.Handled = true;
    }

    /// <summary>ダブルクリックした位置の語を選ぶ。</summary>
    /// <param name="sender">送信元。</param>
    /// <param name="e">ダブルクリックの引数。</param>
    private void OnDoubleTapped(object sender, Microsoft.UI.Xaml.Input.DoubleTappedRoutedEventArgs e)
    {
        _ = sender;
        var position = e.GetPosition(this);
        if (_presentation.TrySelectWordAt(new EsPoint(position.X, position.Y)))
        {
            Focus(FocusState.Programmatic);
            e.Handled = true;
        }
    }

    /// <summary>Ctrl+Cで選択した文字をクリップボードへコピーする。</summary>
    /// <param name="sender">送信元。</param>
    /// <param name="e">キーの引数。</param>
    private void OnKeyDown(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
    {
        _ = sender;
        var control = Microsoft.UI.Input.InputKeyboardSource
            .GetKeyStateForCurrentThread(VirtualKey.Control);
        if (e.Key == VirtualKey.C
            && (control & Windows.UI.Core.CoreVirtualKeyStates.Down) != 0)
        {
            _ = TryCopyAsync();
            e.Handled = HasSelection;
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
