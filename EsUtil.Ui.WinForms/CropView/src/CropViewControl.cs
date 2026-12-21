using System.ComponentModel;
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
using EsUtil.Ui.WinForms.Interop.Imaging;
using EsUtil.Ui.WinForms.Loupe;
using EsUtil.Ui.WinForms.Marquee;
using EsUtil.Ui.WinForms.ZoomView;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using CoreLogMessage = EsUtil.Feature.CropView.Logging.CropViewLogMessage;
using UiLogMessage = EsUtil.Ui.WinForms.CropView.Logging.CropViewLogMessage;

namespace EsUtil.Ui.WinForms.CropView;

/// <summary>画像の表示と領域選択（ズームビュー + 選択矩形 + ルーペ）を 1 つにまとめた複合コントロール（WinForms 実装）。</summary>
/// <remarks>
/// ズームビューの上へ選択矩形とルーペを重ね、内包コントロールの生成・座標変換・イベント購読・状態同期を本クラスに集約する。<br/>
/// <see cref="CropViewMode.None"/> または <see cref="CropViewOptions.IsSelectionEnabled"/> が false の場合は画像表示のみ（ズームビュー）として動作し、
/// 選択矩形を隠して入力を受け取らないため、ポインター・ホイールはズームビューが直接受け取る。
/// </remarks>
public sealed class CropViewControl : Control
{
    /// <summary>ズームビューコントロール（画像表示。 最下層）。</summary>
    private readonly ZoomViewControl _zoomView = new() { Dock = DockStyle.Fill };

    /// <summary>選択矩形コントロール（選択枠・ハンドル・マスク・ラベル）。</summary>
    private readonly MarqueeControl _marquee = new(new SelectionOverlayCursorService()) { Dock = DockStyle.Fill };

    /// <summary>ルーペコントロール（拡大鏡）。</summary>
    private readonly LoupeControl _loupe = new();

    /// <summary>ズームビューの表示変換から組み立てた座標変換ポート。</summary>
    private readonly ICoordTransform _coordTransform;

    /// <summary>直前にルーペを置いた領域（残像を消すために使う）。 未配置は <see cref="Rectangle.Empty"/>。</summary>
    private Rectangle _lastLoupeBounds = Rectangle.Empty;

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
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw,
            true);

        _coordTransform = new CoordTransform(
            dip => _zoomView.ClientToDisplayedSource(dip),
            source => _zoomView.DisplayedSourceToClient(source),
            SourceArea);

        _marquee.SetCoordTransform(_coordTransform);
        _loupe.SetCoordTransform(_coordTransform);

        _marquee.SelectionChanged += (_, _) => _loupe.Invalidate();
        _marquee.LoupePositionMoved += (_, e) => OnLoupePositionMoved(e.Point);
        _marquee.ConfirmRequested += (_, e) => RaiseConfirmRequested(e.Rect);
        _marquee.CancelRequested += (_, _) => RaiseCancelRequested();
        _marquee.Rendered += OnMarqueeRendered;
        _marquee.MouseWheel += OnMarqueeWheel;

        _loupe.Rendered += OnLoupeRendered;

        _zoomView.ViewportChanged += OnZoomViewportChanged;

        // 重ねる相手（ズームビュー）の子にする（親の描画を透かして画像の上へ描ける）
        _zoomView.Controls.Add(_marquee);
        _zoomView.Controls.Add(_loupe);
        _loupe.BringToFront();
        Controls.Add(_zoomView);

        ApplyOptions();
    }

    // ====================================================================
    // 公開 API: 設定・モード・表示スイッチ
    // ====================================================================

    /// <summary>設定（選択矩形・ルーペ・ラベル・破線・ズーム）を取得または設定する。</summary>
    /// <value>設定の単一値。 既定は <see cref="CropViewOptions.Default"/>。</value>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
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
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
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
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsSelectionEnabled
    {
        get => _options.IsSelectionEnabled;
        set => Options = _options with { IsSelectionEnabled = value };
    }

    /// <summary>ルーペを表示するかどうかを取得または設定する。</summary>
    /// <value>true の場合は選択矩形を使うモードでルーペを表示する。 false の場合は表示しない。</value>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowLoupe
    {
        get => _options.ShowLoupe;
        set => Options = _options with { ShowLoupe = value };
    }

    // ====================================================================
    // 公開 API: 内包コントロール
    // ====================================================================

    /// <summary>内包するズームビューコントロールを取得する。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ZoomViewControl ZoomView => _zoomView;

    /// <summary>内包する選択矩形コントロールを取得する。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public MarqueeControl Marquee => _marquee;

    /// <summary>内包するルーペコントロールを取得する。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public LoupeControl Loupe => _loupe;

    // ====================================================================
    // 公開 API: 選択状態・操作
    // ====================================================================

    /// <summary>現在の選択状態（選択矩形の有無）を取得する。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool HasSelection => _marquee.HasSelection;

    /// <summary>現在の選択矩形（対象座標）を取得する。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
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
            _marquee.Focus();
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

        PerformLayout();
    }

    /// <summary>ルーペを非表示にして後片付けする（拡大元画像・中心を解放する）。</summary>
    public void ClearLoupe()
    {
        _loupe.Source = null;
        _loupe.CenterPoint = null;
        UpdateLoupeVisibility();
        PerformLayout();
    }

    /// <summary>ルーペ中心（対象座標）。 未設定時は null。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public EsPoint? LoupeCenterPoint => _loupe.CenterPoint;

    // ====================================================================
    // 公開 API: 画像・ズームビュー
    // ====================================================================

    /// <summary>表示する画像を取得または設定する。</summary>
    /// <value>ズーム対象の画像。 null の場合は何も表示しない。 設定すると Fit 表示へリセットする。</value>
    /// <remarks>設定するとルーペの拡大元へも同じ画像を設定する。 null を設定すると選択とルーペを解除する。</remarks>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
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
                return;
            }

            SetLoupeSource(value);
            UpdateLoupeVisibility();
            _marquee.InvalidateRender();
        }
    }

    /// <summary>ズームビューの外観を取得または設定する。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ZoomViewAppearance ZoomAppearance
    {
        get => _zoomView.Appearance;
        set => _zoomView.Appearance = value;
    }

    /// <summary>画像の中央寄せ / 左上寄せを取得または設定する。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsCenterAlign
    {
        get => _zoomView.IsCenterAlign;
        set => _zoomView.IsCenterAlign = value;
    }

    /// <summary>現在の実効ズーム率（%）を取得または設定する。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double ZoomPercent
    {
        get => _zoomView.ZoomPercent;
        set => _zoomView.ZoomPercent = value;
    }

    /// <summary>現在 Fit 表示中かどうかを取得する。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsFit => _zoomView.IsFit;

    /// <summary>現在のズーム状態でズームインが可能かどうかを取得する。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool CanZoomIn => _zoomView.CanZoomIn;

    /// <summary>現在のズーム状態でズームアウトが可能かどうかを取得する。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool CanZoomOut => _zoomView.CanZoomOut;

    /// <summary>ズームインする。</summary>
    public void ZoomIn() => _zoomView.ZoomIn();

    /// <summary>ズームアウトする。</summary>
    public void ZoomOut() => _zoomView.ZoomOut();

    /// <summary>Fit 表示（ビューポートに収まる自動倍率）へ戻す。</summary>
    public void ZoomFit() => _zoomView.ZoomFit();

    /// <summary>重ねた要素から転送されたドラッグのパンを開始する。</summary>
    /// <param name="position">ポインタ位置（このコントロールの座標）。</param>
    public void BeginDragPan(EsPoint position) => _zoomView.BeginDragPan(position);

    /// <summary>重ねた要素から転送されたドラッグ中のポインタ位置を反映する。</summary>
    /// <param name="position">ポインタ位置（このコントロールの座標）。</param>
    public void DragPan(EsPoint position) => _zoomView.DragPan(position);

    /// <summary>重ねた要素から転送されたドラッグのパンを終了する。</summary>
    public void EndDragPan() => _zoomView.EndDragPan();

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
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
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
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public LoupeAppearance LoupeAppearance
    {
        get => _loupe.Appearance;
        set => _loupe.Appearance = value;
    }

    /// <summary>操作ラベルの文言を描画時に生成するデリゲート。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<string?>? OperationTextProvider { get; set; }

    /// <summary>情報ラベルの文言を描画時に生成するデリゲート。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<string?>? InfoTextProvider { get; set; }

    /// <summary>サイズラベルの文言を描画時に評価するデリゲート。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<string?>? SizeLabelOverrideProvider
    {
        get => _marquee.SizeLabelOverrideProvider;
        set => _marquee.SizeLabelOverrideProvider = value;
    }

    /// <summary>サイズラベルの表示スケーリングを矩形ごとに解決するプロバイダ。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<EsRect, double>? SizeLabelDisplayScalingProvider
    {
        get => _marquee.SizeLabelDisplayScalingProvider;
        set => _marquee.SizeLabelDisplayScalingProvider = value;
    }

    /// <summary>DPI スケーリング係数（対象座標 / ローカル DIP の倍率）。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double ClientToSourceScaling
    {
        get => _marquee.ClientToSourceScaling;
        set => _marquee.ClientToSourceScaling = value;
    }

    /// <summary>サイズラベル表示用の DPI スケーリング係数。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double DisplayScaleScaling
    {
        get => _marquee.DisplayScaleScaling;
        set => _marquee.DisplayScaleScaling = value;
    }

    /// <summary>ルーペの DIP → 物理ピクセル倍率。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double LoupeClientToPixelScaling
    {
        get => _loupe.ClientToPixelScaling;
        set => _loupe.ClientToPixelScaling = value;
    }

    /// <summary>ログの出力先を取得または設定する（内包コントロールへ伝搬する）。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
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
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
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
        _marquee.Visible = values.IsMarqueeVisible;
        _marquee.Enabled = values.IsMarqueeHitTestVisible;

        _loupe.Options = values.Loupe;
        _loupe.PositionOffset = values.LoupeOffset;

        _zoomView.ApplyConfig(_options.Zoom);

        UpdateLoupeVisibility();

        _marquee.InvalidateRender();
        _loupe.Invalidate();
        PerformLayout();
    }

    /// <summary>ルーペの表示可否をモード・設定・拡大元画像・中心から更新する。</summary>
    private void UpdateLoupeVisibility()
    {
        var state = CropViewState.Resolve(_mode, _options);
        var isVisible = state.IsLoupeVisible(_loupe.Source is not null, _loupe.CenterPoint is not null);
        _loupe.Visible = isVisible;

        var showCoordLabel = CropViewState.ShouldShowCursorCoordLabel(_hostAppearance.ShowCoordLabel, isVisible);
        if (_marquee.Appearance.ShowCoordLabel != showCoordLabel)
        {
            _marquee.Appearance = _marquee.Appearance with { ShowCoordLabel = showCoordLabel };
            _marquee.InvalidateRender();
        }
    }

    /// <summary>ルーペの中心位置を設定して表示可否を更新する。</summary>
    private void UpdateLoupePosition(EsPoint sourcePos)
    {
        _loupe.CenterPoint = sourcePos;
        UpdateLoupeVisibility();
        PerformLayout();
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
            GdiText.Measure);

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
        if (e.Content.CaptureTopLeft is { } topLeft)
        {
            DrawSelectionOverlay(e.Context, topLeft, e.Content.ZoomLevel, e.Content.ClientPixelSize);
        }

        RaiseLoupeRendered(e);
    }

    /// <summary>ルーペ画像上の選択矩形破線を描画面へ描画する。</summary>
    /// <param name="graphics">描画先の描画面（ルーペ画像の物理ピクセル座標系）。 null 不可。</param>
    /// <param name="captureTopLeft">ルーペの切り出し領域の左上（対象座標系）。</param>
    /// <param name="scale">対象座標 → ルーペ画像ピクセル座標の変換係数。</param>
    /// <param name="clientPixelSize">ルーペ画像の一辺のサイズ（ピクセル）。</param>
    internal void DrawSelectionOverlay(Graphics graphics, EsPoint captureTopLeft, double scale, int clientPixelSize)
    {
        var state = CropViewState.Resolve(_mode, _options);
        if (!state.ShouldDrawSelectionOverlay(_marquee.HasSelection))
        {
            return;
        }

        CropViewGraphicsRenderer.DrawSelectionRect(
            graphics,
            _marquee.SelectionSourceRect,
            captureTopLeft,
            scale,
            clientPixelSize,
            _options.Overlay.SelectionRectColorA,
            _options.Overlay.SelectionRectColorB);
    }

    /// <summary>選択矩形が受け取ったホイールをズームビューへ転送する。</summary>
    private void OnMarqueeWheel(object? sender, MouseEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        var delta = e.Delta / (double)SystemInformation.MouseWheelScrollDelta;
        var intent = ZoomWheelIntent.Resolve(
            (ModifierKeys & Keys.Control) != 0, (ModifierKeys & Keys.Shift) != 0, delta);

        if (intent.IsZoom)
        {
            var scaling = _zoomView.ResolveClientScaling();
            _zoomView.ZoomByWheel(
                intent.ZoomIn,
                new EsPoint(
                    DpiScaler.ToDip(e.Location.X, scaling),
                    DpiScaler.ToDip(e.Location.Y, scaling)));
        }
        else
        {
            _zoomView.PanByWheel(new EsVector(0, delta), intent.ScrollHorizontal);
        }
    }

    /// <summary>ズームビューのビューポート変化へ追従する。</summary>
    private void OnZoomViewportChanged(object? sender, EventArgs e)
    {
        _marquee.InvalidateRender();
        UpdateLoupeVisibility();
        PerformLayout();
        RaiseViewportChanged();
    }

    /// <summary>子コントロールを配置する（ルーペはコアの解決結果の位置とサイズで置く）。</summary>
    /// <param name="levent">レイアウトの情報。 null 不可。</param>
    protected override void OnLayout(LayoutEventArgs levent)
    {
        ArgumentNullException.ThrowIfNull(levent);
        base.OnLayout(levent);

        if (!_loupe.Visible)
        {
            HideLoupe();
            return;
        }

        var layout = _loupe.ResolveLayout(_loupe.ToDipSize(_zoomView.ClientSize));
        if (layout.Position is not { } position)
        {
            HideLoupe();
            return;
        }

        var size = _loupe.ToClientPixel(layout.ClientSize);
        var bounds = new Rectangle(_loupe.ToClientPixel(position.X), _loupe.ToClientPixel(position.Y), size, size);
        if (bounds != _loupe.Bounds)
        {
            var previous = _lastLoupeBounds;
            _loupe.Bounds = bounds;
            _lastLoupeBounds = bounds;

            if (previous is { IsEmpty: false })
            {
                InvalidateBelow(previous);
            }

            Invalidate(bounds);
            Update();
        }
    }

    /// <summary>ルーペを消し、直前の位置を消す。</summary>
    private void HideLoupe()
    {
        ClearLoupeTrace();
        _loupe.Bounds = Rectangle.Empty;
        _lastLoupeBounds = Rectangle.Empty;
    }

    /// <summary>直前のルーペの領域を下の描画ごと描き直す。</summary>
    private void ClearLoupeTrace()
    {
        if (_lastLoupeBounds is not { IsEmpty: false } previous)
        {
            return;
        }

        InvalidateBelow(previous);
        _lastLoupeBounds = Rectangle.Empty;
    }

    /// <summary>ルーペの下にある描画を指定領域で描き直す。</summary>
    /// <param name="bounds">描き直す領域（クライアント座標）。</param>
    private void InvalidateBelow(Rectangle bounds)
    {
        bounds.Inflate(2, 2);

        if (_marquee.Visible)
        {
            _marquee.Invalidate(bounds);
            _marquee.Update();
            return;
        }

        _zoomView.Invalidate(bounds);
        _zoomView.Update();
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
