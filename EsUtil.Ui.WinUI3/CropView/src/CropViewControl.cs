using EsUtil.Feature.CropView.Core.Internal;
using EsUtil.Feature.Loupe;
using EsUtil.Feature.Marquee;
using EsUtil.Feature.SelectionOverlay;
using EsUtil.Feature.SelectionOverlay.Core.Internal;
using EsUtil.Feature.ZoomView;
using EsUtil.Platform.Core;
using EsUtil.Platform.Core.Coord;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Ui.WinUI3.Interop;
using EsUtil.Ui.WinUI3.Interop.Imaging;
using EsUtil.Ui.WinUI3.Loupe;
using EsUtil.Ui.WinUI3.Marquee;
using EsUtil.Ui.WinUI3.ZoomView;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;
using Windows.System;
using CoreLogMessage = EsUtil.Feature.CropView.Logging.CropViewLogMessage;
using UiLogMessage = EsUtil.Ui.WinUI3.CropView.Logging.CropViewLogMessage;

namespace EsUtil.Ui.WinUI3.CropView;

/// <summary>画像の表示と領域選択（ズームビュー + 選択矩形 + ルーペ）を 1 つにまとめた複合コントロール（WinUI 3 実装）。</summary>
/// <remarks>
/// 下から <see cref="ZoomViewControl"/> → <see cref="MarqueeControl"/> → <see cref="LoupeControl"/> の順に重ね、
/// 内包コントロールの生成・座標変換・イベント購読・状態同期を本クラスに集約する。<br/>
/// <see cref="CropViewMode.None"/> または <see cref="CropViewOptions.IsSelectionEnabled"/> が false の場合は画像表示のみ（ズームビュー）として動作し、
/// 選択矩形を隠して入力を受け取らないため、ポインター・ホイールはズームビューが直接受け取る。
/// </remarks>
public sealed partial class CropViewControl : Panel
{
    /// <summary>マウス ホイール 1 ノッチあたりの回転量（WinUI 3 は 120 単位で報告する）。</summary>
    private const double WheelDeltaPerNotch = 120.0;

    /// <summary>ズームビューコントロール（画像表示。 最下層）。</summary>
    private readonly ZoomViewControl _zoomView = new();

    /// <summary>選択矩形コントロール（選択枠・ハンドル・マスク・ラベル。 ズームビューの上）。</summary>
    private readonly MarqueeControl _marquee = new(new SelectionOverlayCursorService()) { IsHitTestVisible = true };

    /// <summary>ルーペコントロール（拡大鏡。 最上層で入力を受け取らない）。</summary>
    private readonly LoupeControl _loupe = new() { IsHitTestVisible = false, Visibility = Visibility.Collapsed };

    /// <summary>ズームビューの表示変換から組み立てた座標変換ポート。</summary>
    private readonly ICoordTransform _coordTransform;

    /// <summary>設定（選択矩形・ルーペ・ラベル・ズーム）。</summary>
    private CropViewOptions _options = CropViewOptions.Default;

    /// <summary>動作モード（既定は Crop）。</summary>
    private CropViewMode _mode = CropViewMode.Crop;

    /// <summary>ホストが与えた選択矩形の外観（モードから導出する表示可否を上書きする前の値）。</summary>
    private MarqueeAppearance _hostAppearance = MarqueeAppearance.Default;

    /// <summary>ログの出力先。</summary>
    private ILogger _logger = NullLogger.Instance;

    /// <summary>ログの接頭辞（未設定は null）。</summary>
    private string? _logPrefix;

    /// <summary>既定の設定で複合コントロールを初期化する。</summary>
    public CropViewControl()
    {
        _coordTransform = new CoordTransform(
            dip => _zoomView.ClientToDisplayedSource(dip),
            source => _zoomView.DisplayedSourceToClient(source),
            SourceArea);

        Children.Add(_zoomView);
        Children.Add(_marquee);
        Children.Add(_loupe);

        _marquee.SetCoordTransform(_coordTransform);
        _loupe.SetCoordTransform(_coordTransform);

        _marquee.SelectionChanged += (_, _) => _loupe.InvalidateRender();
        _marquee.LoupePositionMoved += (_, e) => OnLoupePositionMoved(e.Point);
        _marquee.ConfirmRequested += (_, e) => RaiseConfirmRequested(e.Rect);
        _marquee.CancelRequested += (_, _) => RaiseCancelRequested();
        _marquee.Rendered += OnMarqueeRendered;
        _marquee.PointerWheelChanged += OnMarqueeWheel;

        _loupe.Rendered += OnLoupeRendered;

        _zoomView.ViewportChanged += OnZoomViewportChanged;

        ApplyOptions();
    }

    // ====================================================================
    // 公開 API: 設定・モード・表示スイッチ
    // ====================================================================

    /// <summary>設定（選択矩形・ルーペ・ラベル・破線・ズーム）を取得または設定する。</summary>
    /// <value>設定の単一値。 既定は <see cref="CropViewOptions.Default"/>。</value>
    public CropViewOptions Options
    {
        get => _options;
        set
        {
            if (_options == value)
            {
                return;
            }

            _options = value;
            ApplyOptions();
        }
    }

    /// <summary>動作モードを取得または設定する。</summary>
    /// <value><see cref="CropViewMode"/>（Crop / AreaSelect / None）。 既定は Crop。</value>
    public CropViewMode Mode
    {
        get => _mode;
        set
        {
            if (_mode == value)
            {
                return;
            }

            _mode = value;
            ApplyOptions();
            CoreLogMessage.LogModeChanged(Logger, value.ToString());
        }
    }

    /// <summary>選択矩形（とルーペ）を使うかどうかを取得または設定する。</summary>
    /// <value>true の場合は選択矩形を使う。 false の場合は画像表示のみ（ズームビュー）として動作する。</value>
    public bool IsSelectionEnabled
    {
        get => _options.IsSelectionEnabled;
        set => Options = _options with { IsSelectionEnabled = value };
    }

    /// <summary>ルーペを表示するかどうかを取得または設定する。</summary>
    /// <value>true の場合は選択矩形を使うモードでルーペを表示する。 false の場合は表示しない。</value>
    public bool ShowLoupe
    {
        get => _options.ShowLoupe;
        set => Options = _options with { ShowLoupe = value };
    }

    // ====================================================================
    // 公開 API: 内包コントロール
    // ====================================================================

    /// <summary>内包するズームビューコントロールを取得する。</summary>
    public ZoomViewControl ZoomView => _zoomView;

    /// <summary>内包する選択矩形コントロールを取得する。</summary>
    public MarqueeControl Marquee => _marquee;

    /// <summary>内包するルーペコントロールを取得する。</summary>
    public LoupeControl Loupe => _loupe;

    // ====================================================================
    // 公開 API: 選択状態・操作
    // ====================================================================

    /// <summary>現在の選択状態（選択矩形の有無）を取得する。</summary>
    public bool HasSelection => _marquee.HasSelection;

    /// <summary>現在の選択矩形（対象座標）を取得する。</summary>
    public EsRect SelectionSourceRect => _marquee.SelectionSourceRect;

    /// <summary>Enter キーまたは <see cref="RequestConfirm"/> による確定要求イベント。</summary>
    public event EventHandler<SelectionConfirmedEventArgs>? ConfirmRequested;

    /// <summary>Escape キーまたは <see cref="RequestCancel"/> によるキャンセル要求イベント。</summary>
    public event EventHandler? CancelRequested;

    /// <summary>ルーペ中心の更新イベント（対象座標）。</summary>
    public event EventHandler<LoupePositionEventArgs>? LoupePositionMoved;

    /// <summary>ルーペ描画完了イベント（ホストが付加情報を描画できる）。</summary>
    public event EventHandler<LoupeRenderedEventArgs>? LoupeRendered;

    /// <summary>選択確定を要求する（Enter キー相当）。</summary>
    public void RequestConfirm()
    {
        try
        {
            _marquee.RequestConfirm();
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 公開ファサードとして内部の例外を集約して記録し、呼び出し側へ伝搬する（例外処理規約 §4）
            UiLogMessage.LogOperationError(Logger, ex, nameof(RequestConfirm));
            throw;
        }
    }

    /// <summary>選択キャンセルを要求する（Escape キー相当）。</summary>
    public void RequestCancel()
    {
        try
        {
            _marquee.RequestCancel();
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 公開ファサードとして内部の例外を集約して記録し、呼び出し側へ伝搬する（例外処理規約 §4）
            UiLogMessage.LogOperationError(Logger, ex, nameof(RequestCancel));
            throw;
        }
    }

    /// <summary>選択矩形をプログラム的に設定する。</summary>
    /// <param name="rect">選択矩形（対象座標）。</param>
    public void SetSelection(EsRect rect)
    {
        if (SelectionUsability.IsUsable(rect.Width, rect.Height))
        {
            _marquee.SetSelection(rect);
        }
        else
        {
            ClearSelection();
        }
    }

    /// <summary>選択状態をクリアする。</summary>
    public void ClearSelection()
    {
        try
        {
            _marquee.ClearSelection();
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 公開ファサードとして内部の例外を集約して記録し、呼び出し側へ伝搬する（例外処理規約 §4）
            UiLogMessage.LogOperationError(Logger, ex, nameof(ClearSelection));
            throw;
        }
    }

    /// <summary>選択矩形コントロールへフォーカスを設定する（矢印キー nudge の受付開始）。</summary>
    public void FocusMarquee()
    {
        try
        {
            _marquee.Focus(FocusState.Programmatic);
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 公開ファサードとして内部の例外を集約して記録し、呼び出し側へ伝搬する（例外処理規約 §4）
            UiLogMessage.LogOperationError(Logger, ex, nameof(FocusMarquee));
            throw;
        }
    }

    /// <summary>選択オーバーレイ（暗転マスク・選択矩形）の再描画を要求する。</summary>
    public void RequestRedraw()
    {
        try
        {
            _marquee.InvalidateRender();
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 公開ファサードとして内部の例外を集約して記録し、呼び出し側へ伝搬する（例外処理規約 §4）
            UiLogMessage.LogOperationError(Logger, ex, nameof(RequestRedraw));
            throw;
        }
    }

    // ====================================================================
    // 公開 API: ルーペ
    // ====================================================================

    /// <summary>ルーペの中心位置（対象座標）を設定して表示を開始する。</summary>
    /// <param name="sourcePos">ルーペ中心（対象座標）。</param>
    public void SetLoupePosition(EsPoint sourcePos)
    {
        try
        {
            UpdateLoupePosition(sourcePos);
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 公開ファサードとして内部の例外を集約して記録し、呼び出し側へ伝搬する（例外処理規約 §4）
            UiLogMessage.LogOperationError(Logger, ex, nameof(SetLoupePosition));
            throw;
        }
    }

    /// <summary>ルーペの拡大元画像を設定する。</summary>
    /// <param name="source">拡大元の画像。 null の場合は解除する。</param>
    public void SetLoupeSource(EsReadOnlyBitmap? source)
    {
        _loupe.Source = source;

        if (source is null)
        {
            UpdateLoupeVisibility();
        }

        InvalidateArrange();
    }

    /// <summary>ルーペを非表示にして後片付けする（拡大元画像・中心を解放する）。</summary>
    public void ClearLoupe()
    {
        _loupe.Source = null;
        _loupe.CenterPoint = null;
        UpdateLoupeVisibility();
        InvalidateArrange();
    }

    /// <summary>ルーペ中心（対象座標）。 未設定時は null。</summary>
    public EsPoint? LoupeCenterPoint => _loupe.CenterPoint;

    // ====================================================================
    // 公開 API: 画像・ズームビュー
    // ====================================================================

    /// <summary>表示する画像を取得または設定する。</summary>
    /// <value>ズーム対象の画像。 null の場合は何も表示しない。 設定すると Fit 表示へリセットする。</value>
    /// <remarks>設定するとルーペの拡大元へも同じ画像を設定する。 null を設定すると選択とルーペを解除する。</remarks>
    public EsReadOnlyBitmap? Source
    {
        get => _zoomView.Source;
        set
        {
            _zoomView.Source = value;

            if (value is null)
            {
                _marquee.ClearSelection();
                ClearLoupe();
                _marquee.InvalidateRender();
                return;
            }

            SetLoupeSource(value);
            UpdateLoupeVisibility();
            _marquee.InvalidateRender();
        }
    }

    /// <summary>ズームビューの外観を取得または設定する。</summary>
    public ZoomViewAppearance ZoomAppearance
    {
        get => _zoomView.Appearance;
        set => _zoomView.Appearance = value;
    }

    /// <summary>画像の中央寄せ / 左上寄せを取得または設定する。</summary>
    public bool IsCenterAlign
    {
        get => _zoomView.IsCenterAlign;
        set => _zoomView.IsCenterAlign = value;
    }

    /// <summary>現在の実効ズーム率（%）を取得または設定する。</summary>
    public double ZoomPercent
    {
        get => _zoomView.ZoomPercent;
        set => _zoomView.ZoomPercent = value;
    }

    /// <summary>現在 Fit 表示中かどうかを取得する。</summary>
    public bool IsFit => _zoomView.IsFit;

    /// <summary>現在のズーム状態でズームインが可能かどうかを取得する。</summary>
    public bool CanZoomIn => _zoomView.CanZoomIn;

    /// <summary>現在のズーム状態でズームアウトが可能かどうかを取得する。</summary>
    public bool CanZoomOut => _zoomView.CanZoomOut;

    /// <summary>ズームインする。</summary>
    public void ZoomIn() => _zoomView.ZoomIn();

    /// <summary>ズームアウトする。</summary>
    public void ZoomOut() => _zoomView.ZoomOut();

    /// <summary>Fit 表示（ビューポートに収まる自動倍率）へ戻す。</summary>
    public void ZoomFit() => _zoomView.ZoomFit();

    /// <summary>重ねた要素から転送されたドラッグのパンを開始する。</summary>
    /// <param name="position">ポインタ位置（このコントロールの座標）。</param>
    public void BeginPan(EsPoint position) => _zoomView.BeginPan(position);

    /// <summary>重ねた要素から転送されたドラッグ中のポインタ位置を反映する。</summary>
    /// <param name="position">ポインタ位置（このコントロールの座標）。</param>
    public void PanTo(EsPoint position) => _zoomView.PanTo(position);

    /// <summary>重ねた要素から転送されたドラッグのパンを終了する。</summary>
    public void EndPan() => _zoomView.EndPan();

    /// <summary>ビューポート座標をコンテンツ座標（対象座標）へ変換する。</summary>
    /// <param name="clientPos">ビューポート座標（DIP）。</param>
    /// <returns>コンテンツ座標（対象座標）。</returns>
    public EsPoint ClientToSource(EsPoint clientPos) => _zoomView.ClientToDisplayedSource(clientPos);

    /// <summary>コンテンツ座標（対象座標）をビューポート座標へ変換する。</summary>
    /// <param name="sourcePos">コンテンツ座標（対象座標）。</param>
    /// <returns>ビューポート座標（DIP）。</returns>
    public EsPoint SourceToClient(EsPoint sourcePos) => _zoomView.DisplayedSourceToClient(sourcePos);

    /// <summary>ズーム率が変更されたときに発火する。</summary>
    public event EventHandler<ZoomChangedEventArgs>? ZoomChanged
    {
        add => _zoomView.ZoomChanged += value;
        remove => _zoomView.ZoomChanged -= value;
    }

    /// <summary>ビューポート（パン・ズーム・表示サイズ）が変化したときに発火する。</summary>
    public event EventHandler? ViewportChanged;

    // ====================================================================
    // 公開 API: 外観・ラベル・環境値・ログ
    // ====================================================================

    /// <summary>選択矩形コントロールの外観を取得または設定する。</summary>
    public MarqueeAppearance MarqueeAppearance
    {
        get => _marquee.Appearance;
        set
        {
            _hostAppearance = value;
            ApplyOptions();
        }
    }

    /// <summary>ルーペの外観を取得または設定する。</summary>
    public LoupeAppearance LoupeAppearance
    {
        get => _loupe.Appearance;
        set => _loupe.Appearance = value;
    }

    /// <summary>操作ラベルの文言を描画時に生成するデリゲート。</summary>
    public Func<string?>? OperationTextProvider { get; set; }

    /// <summary>情報ラベルの文言を描画時に生成するデリゲート。</summary>
    public Func<string?>? InfoTextProvider { get; set; }

    /// <summary>サイズラベルの文言を描画時に評価するデリゲート。</summary>
    public Func<string?>? SizeLabelOverrideProvider
    {
        get => _marquee.SizeLabelOverrideProvider;
        set => _marquee.SizeLabelOverrideProvider = value;
    }

    /// <summary>サイズラベルの表示スケーリングを矩形ごとに解決するプロバイダ。</summary>
    public Func<EsRect, double>? SizeLabelDisplayScalingProvider
    {
        get => _marquee.SizeLabelDisplayScalingProvider;
        set => _marquee.SizeLabelDisplayScalingProvider = value;
    }

    /// <summary>DPI スケーリング係数（対象座標 / ローカル DIP の倍率）。</summary>
    public double ClientToSourceScaling
    {
        get => _marquee.ClientToSourceScaling;
        set => _marquee.ClientToSourceScaling = value;
    }

    /// <summary>サイズラベル表示用の DPI スケーリング係数。</summary>
    public double DisplayScaleScaling
    {
        get => _marquee.DisplayScaleScaling;
        set => _marquee.DisplayScaleScaling = value;
    }

    /// <summary>ルーペの DIP → 物理ピクセル倍率。</summary>
    public double LoupeClientToPixelScaling
    {
        get => _loupe.ClientToPixelScaling;
        set => _loupe.ClientToPixelScaling = value;
    }

    /// <summary>ログの出力先を取得または設定する（内包コントロールへ伝搬する）。</summary>
    public ILogger Logger
    {
        get => _logger;
        set
        {
            _logger = value ?? NullLogger.Instance;
            _marquee.Logger = _logger;
            _loupe.Logger = _logger;
            _zoomView.Logger = _logger;
        }
    }

    /// <summary>ログの接頭辞を取得または設定する。</summary>
    public string? LogPrefix
    {
        get => _logPrefix;
        set
        {
            _logPrefix = value;
            CoreLogMessage.SetPrefix(value);
            UiLogMessage.SetPrefix(value);
            _marquee.LogPrefix = value;
            _loupe.LogPrefix = value;
            _zoomView.LogPrefix = value;
        }
    }

    // ====================================================================
    // 内部実装
    // ====================================================================

    /// <summary>対象座標の境界（画像サイズ）を返す。</summary>
    private EsSize? SourceArea()
    {
        if (_zoomView.Source is not { } source)
        {
            return null;
        }

        var size = source.Size;
        return new EsSize(size.Width, size.Height);
    }

    /// <summary>設定とモードを内包コントロールへ分配する。</summary>
    private void ApplyOptions()
    {
        var values = CropViewChildValues.Resolve(_options, _mode, _hostAppearance);

        _marquee.Options = values.Marquee;
        _marquee.Appearance = values.MarqueeAppearance;
        _marquee.Visibility = values.IsMarqueeVisible ? Visibility.Visible : Visibility.Collapsed;
        _marquee.IsHitTestVisible = values.IsMarqueeHitTestVisible;

        _loupe.Options = values.Loupe;
        _loupe.PositionOffset = values.LoupeOffset;

        _zoomView.ApplyConfig(_options.Zoom);

        UpdateLoupeVisibility();

        _marquee.InvalidateRender();
        _loupe.InvalidateRender();
        InvalidateArrange();
    }

    /// <summary>ルーペの表示可否をモード・設定・拡大元画像・中心から更新する。</summary>
    private void UpdateLoupeVisibility()
    {
        var state = CropViewState.Resolve(_mode, _options);
        var isVisible = state.IsLoupeVisible(_loupe.Source is not null, _loupe.CenterPoint is not null);
        _loupe.Visibility = isVisible ? Visibility.Visible : Visibility.Collapsed;

        var showCoordLabel = CropViewState.ShouldShowCursorCoordLabel(_hostAppearance.ShowCoordLabel, isVisible);
        if (_marquee.Appearance.ShowCoordLabel != showCoordLabel)
        {
            _marquee.Appearance = _marquee.Appearance with { ShowCoordLabel = showCoordLabel };
            _marquee.InvalidateRender();
        }

        InvalidateArrange();
    }

    /// <summary>ルーペの中心位置を設定して表示可否を更新する。</summary>
    private void UpdateLoupePosition(EsPoint sourcePos)
    {
        _loupe.CenterPoint = sourcePos;
        UpdateLoupeVisibility();
    }

    /// <summary>ルーペ位置の更新を処理する。</summary>
    private void OnLoupePositionMoved(EsPoint sourcePos)
    {
        var position = _marquee.TryGetCurrentLoupePosition(out var current) ? current : sourcePos;
        UpdateLoupePosition(position);
        RaiseLoupePositionMoved(position);
    }

    /// <summary>選択矩形コントロールの描画完了時に付加情報ラベルを描く。</summary>
    private void OnMarqueeRendered(object? sender, MarqueeRenderedEventArgs e)
    {
        var placements = SelectionOverlayLabelRenderer.Resolve(
            e.Content,
            _options.Overlay.Labels,
            MarqueeAppearance,
            OperationTextProvider?.Invoke(),
            InfoTextProvider?.Invoke(),
            TextMeasure.Measure);

        foreach (var placement in placements)
        {
            e.AddRect(
                placement.DipRect.X,
                placement.DipRect.Y,
                placement.DipRect.Width,
                placement.DipRect.Height,
                placement.BackgroundColor.ToPackedArgb());
            e.AddText(
                placement.DipRect.X + placement.PaddingX,
                placement.DipRect.Y + placement.PaddingY,
                placement.Text,
                placement.FontSize,
                placement.TextColor.ToPackedArgb());
        }
    }

    /// <summary>ルーペの描画完了時に選択矩形の破線を描く。</summary>
    private void OnLoupeRendered(object? sender, LoupeRenderedEventArgs e)
    {
        var state = CropViewState.Resolve(_mode, _options);
        if (state.ShouldDrawSelectionOverlay(_marquee.HasSelection) && e.Content.CaptureTopLeft is { } topLeft)
        {
            foreach (var dash in SelectionOutlineRasterizer.EnumerateVisibleDashes(
                _marquee.SelectionSourceRect, topLeft, e.Content.ZoomLevel, e.Content.ClientPixelSize))
            {
                var color = dash.IsColorA ? _options.Overlay.SelectionRectColorA : _options.Overlay.SelectionRectColorB;
                e.AddRect(dash.Bounds.X, dash.Bounds.Y, dash.Bounds.Width, dash.Bounds.Height, color.ToPackedArgb());
            }
        }

        RaiseLoupeRendered(e);
    }

    /// <summary>選択矩形が受け取ったホイールをズームビューへ転送する。</summary>
    private void OnMarqueeWheel(object sender, PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(_marquee);
        var delta = point.Properties.MouseWheelDelta / WheelDeltaPerNotch;
        var modifiers = e.KeyModifiers;
        var intent = ZoomWheelIntent.Resolve(
            (modifiers & VirtualKeyModifiers.Control) != 0,
            (modifiers & VirtualKeyModifiers.Shift) != 0,
            delta);

        if (intent.IsZoom)
        {
            _zoomView.ZoomByWheel(intent.ZoomIn, TranslatePositionFrom(_marquee, point.Position.ToEsPoint()));
        }
        else if (point.Properties.IsHorizontalMouseWheel)
        {
            _zoomView.PanByWheel(new EsVector(delta, 0), intent.ScrollHorizontal);
        }
        else
        {
            _zoomView.PanByWheel(new EsVector(0, delta), intent.ScrollHorizontal);
        }

        e.Handled = true;
    }

    /// <summary>指定要素のローカル座標を本コントロールのローカル座標へ変換する。</summary>
    private EsPoint TranslatePositionFrom(UIElement element, EsPoint position)
        => element.TransformToVisual(this).TransformPoint(position.ToWinUIPoint()).ToEsPoint();

    /// <summary>ズームビューのビューポート変化へ追従する。</summary>
    private void OnZoomViewportChanged(object? sender, EventArgs e)
    {
        _marquee.InvalidateRender();
        _loupe.RefreshPosition();
        UpdateLoupeVisibility();
        RaiseViewportChanged();
    }

    /// <summary>ルーペが表示されているかどうかを取得する。</summary>
    private bool IsLoupeShown => _loupe.Visibility == Visibility.Visible;

    /// <summary>要求サイズを返す（親の残余を埋める）。</summary>
    /// <param name="availableSize">親から提示された利用可能サイズ。</param>
    /// <returns>常に 0 サイズ。</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        _zoomView.Measure(availableSize);
        _marquee.Measure(availableSize);
        _loupe.Measure(availableSize);
        return default;
    }

    /// <summary>子コントロールを配置する（ズームビューと選択矩形は全面、ルーペは中心 + オフセット）。</summary>
    /// <param name="finalSize">本コントロールへ割り当てられたサイズ（DIP）。</param>
    /// <returns>実際に使用したサイズ（割り当てのまま）。</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        _zoomView.Arrange(new Rect(0, 0, finalSize.Width, finalSize.Height));
        _marquee.Arrange(new Rect(0, 0, finalSize.Width, finalSize.Height));

        var layout = IsLoupeShown
            ? _loupe.ResolveLayout(new EsSize(finalSize.Width, finalSize.Height))
            : default;

        if (layout.Position is not { } position)
        {
            _loupe.Arrange(new Rect(0, 0, 0, 0));
            return finalSize;
        }

        _loupe.Width = layout.ClientSize;
        _loupe.Height = layout.ClientSize;
        _loupe.Arrange(new Rect(position.X, position.Y, layout.ClientSize, layout.ClientSize));
        return finalSize;
    }

    /// <summary>確定要求イベントを発火する。</summary>
    private void RaiseConfirmRequested(EsRect rect)
    {
        if (ConfirmRequested is { } handler)
        {
            handler(this, new SelectionConfirmedEventArgs(rect));
        }
    }

    /// <summary>キャンセル要求イベントを発火する。</summary>
    private void RaiseCancelRequested()
    {
        if (CancelRequested is { } handler)
        {
            handler(this, EventArgs.Empty);
        }
    }

    /// <summary>ルーペ中心更新イベントを発火する。</summary>
    private void RaiseLoupePositionMoved(EsPoint sourcePos)
    {
        if (LoupePositionMoved is { } handler)
        {
            handler(this, new LoupePositionEventArgs(sourcePos));
        }
    }

    /// <summary>ルーペ描画完了イベントを発火する。</summary>
    private void RaiseLoupeRendered(LoupeRenderedEventArgs e)
    {
        if (LoupeRendered is { } handler)
        {
            handler(this, e);
        }
    }

    /// <summary>ビューポート変化イベントを発火する。</summary>
    private void RaiseViewportChanged()
    {
        if (ViewportChanged is { } handler)
        {
            handler(this, EventArgs.Empty);
        }
    }
}
