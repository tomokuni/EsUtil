using System.ComponentModel;
using EsUtil.Feature.Loupe;
using EsUtil.Feature.Marquee;
using EsUtil.Feature.ZoomView;
using EsUtil.Platform.Core.Coord;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Feature.Loupe.WinForms;
using EsUtil.Feature.ZoomView.WinForms;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using AreaSelectorControl = EsUtil.Feature.AreaSelector.WinForms.AreaSelectorControl;

namespace EsUtil.Feature.CropView.WinForms;

/// <summary>画像の表示と領域選択（ズームビュー + 領域選択コントロール）を 1 つにまとめた複合コントロール（WinForms 実装）。</summary>
/// <remarks>
/// ズームビューの上へ領域選択コントロールを重ね、座標変換・イベント・ホイール転送の結線だけを本クラスに集約する<br/>
/// （描画は領域選択コントロールが単一所有する）。<br/>
/// <see cref="CropViewOptions.IsSelectionEnabled"/> が false の場合は画像表示のみ（ズームビュー）として動作し、<br/>
/// 領域選択コントロールを隠して入力を受け取らないため、ポインター・ホイールはズームビューが直接受け取る。
/// </remarks>
public sealed class CropViewControl : Control
{
    /// <summary>ズームビューコントロール（画像表示。 最下層）。</summary>
    private readonly ZoomViewControl _zoomView = new() { Dock = DockStyle.Fill };

    /// <summary>領域選択コントロール（選択枠・ハンドル・マスク・ラベル・ルーペ。 ズームビューの上）。</summary>
    private readonly AreaSelectorControl _areaSelector = new() { Dock = DockStyle.Fill };

    /// <summary>ズームビューの表示変換から組み立てた座標変換ポート。</summary>
    private readonly ICoordTransform _coordTransform;

    /// <summary>設定（領域選択・ズーム）。</summary>
    private CropViewOptions _options = CropViewOptions.Default;

    /// <summary>ホストが与えた選択矩形の外観（表示可否を導出する前の素材）。</summary>
    private MarqueeAppearance _hostAppearance = MarqueeAppearance.Default;

    /// <summary>設定・画像・内包コントロールへ適用する値を統合する状態。</summary>
    private readonly CropViewCore _session = new();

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

        _areaSelector.SetCoordTransform(_coordTransform);

        _areaSelector.ConfirmRequested += (_, e) => RaiseConfirmRequested(e.SelectionSourceRect);
        _areaSelector.CancelRequested += (_, _) => RaiseCancelRequested();
        _areaSelector.LoupePositionMoved += (_, e) => RaiseLoupePositionMoved(e.Position);
        _areaSelector.LoupeRendered += (_, e) => RaiseLoupeRendered(e);
        _areaSelector.MouseWheel += OnAreaSelectorWheel;

        _zoomView.ViewportChanged += OnZoomViewportChanged;

        // 重ねる相手（ズームビュー）の子にする（親の描画を透かして画像の上へ描ける）
        _zoomView.Controls.Add(_areaSelector);
        _areaSelector.BringToFront();
        Controls.Add(_zoomView);

        ApplyOptions();
    }

    // ====================================================================
    // 公開 API: 設定・表示スイッチ
    // ====================================================================

    /// <summary>設定（領域選択・ズーム）を取得または設定する。</summary>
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

    /// <summary>選択矩形（とルーペ）を使うかどうかを取得または設定する。</summary>
    /// <value>true の場合は選択矩形を使う。 false の場合は画像表示のみ（ズームビュー）として動作する。</value>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsSelectionEnabled
    {
        get => _options.IsSelectionEnabled;
        set => Options = _options with { IsSelectionEnabled = value };
    }

    /// <summary>ルーペを表示するかどうかを取得または設定する。</summary>
    /// <value>true の場合は選択矩形を使うときにルーペを表示する。 false の場合は表示しない。</value>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowLoupe
    {
        get => _options.ShowLoupe;
        set => Options = _options with { ShowLoupe = value };
    }

    // ====================================================================
    // 公開 API: 内包コントロール
    // ====================================================================

    /// <summary>内包するズームビューをテストと構成部品へ限定して参照する。</summary>
    internal ZoomViewControl ZoomView => _zoomView;

    /// <summary>内包する領域選択コントロールをテストと構成部品へ限定して参照する。</summary>
    internal AreaSelectorControl AreaSelector => _areaSelector;

    // ====================================================================
    // 公開 API: 選択状態・操作
    // ====================================================================

    /// <summary>現在の選択状態（選択矩形の有無）を取得する。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool HasSelection => _areaSelector.HasSelection;

    /// <summary>現在の選択矩形（対象座標）を取得する。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public EsRect SelectionSourceRect => _areaSelector.SelectionSourceRect;

    /// <summary>Enter キーまたは <see cref="RequestConfirm"/> による確定要求イベント。</summary>
    public event EventHandler<SelectionConfirmedEventArgs>? ConfirmRequested;

    /// <summary>Escape キーまたは <see cref="RequestCancel"/> によるキャンセル要求イベント。</summary>
    public event EventHandler? CancelRequested;

    /// <summary>ルーペ中心の更新イベント（対象座標）。</summary>
    public event EventHandler<LoupePositionEventArgs>? LoupePositionMoved;

    /// <summary>ルーペ描画完了イベント（ホストが付加情報を描画できる）。</summary>
    public event EventHandler<LoupeRenderedEventArgs>? LoupeRendered;

    /// <summary>選択確定を要求する（Enter キー相当）。</summary>
    public void RequestConfirm() => _areaSelector.RequestConfirm();

    /// <summary>選択キャンセルを要求する（Escape キー相当）。</summary>
    public void RequestCancel() => _areaSelector.RequestCancel();

    /// <summary>選択矩形をプログラム的に設定する。</summary>
    /// <param name="rect">選択矩形（対象座標）。</param>
    public void SetSelection(EsRect rect) => _areaSelector.SetSelection(rect);

    /// <summary>選択状態をクリアする。</summary>
    public void ClearSelection() => _areaSelector.ClearSelection();

    /// <summary>選択矩形コントロールへフォーカスを設定する（矢印キー nudge の受付開始）。</summary>
    public void FocusMarquee() => _areaSelector.FocusMarquee();

    /// <summary>選択オーバーレイ（暗転マスク・選択矩形）の再描画を要求する。</summary>
    public void InvalidateRender() => _areaSelector.InvalidateRender();

    // ====================================================================
    // 公開 API: ルーペ
    // ====================================================================

    /// <summary>ルーペの中心位置（対象座標）を設定して表示を開始する。</summary>
    /// <param name="sourcePos">ルーペ中心（対象座標）。</param>
    public void SetLoupePosition(EsPoint sourcePos) => _areaSelector.SetLoupePosition(sourcePos);

    /// <summary>ルーペの拡大元画像と表示用の射影を設定する。</summary>
    /// <param name="source">拡大元の画像。 null の場合は解除する。</param>
    /// <param name="display">表示用の射影（省略可）。 尺寸が一致する場合に 0 コピーで描ける WinForms の画像。</param>
    public void SetLoupeSource(EsReadOnlyBitmap? source, Image? display = null)
        => _areaSelector.SetLoupeSource(source, display);

    /// <summary>ルーペを非表示にして後片付けする（拡大元画像・中心を解放する）。</summary>
    public void ClearLoupe() => _areaSelector.ClearLoupe();

    /// <summary>ルーペ中心（対象座標）。 未設定時は null。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public EsPoint? LoupeCenterPoint => _areaSelector.LoupeCenterPoint;

    /// <summary>ルーペの拡大元画像を取得する。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public EsReadOnlyBitmap? LoupeSource => _areaSelector.LoupeSource;

    /// <summary>ルーペの表示用射影を取得する。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Image? LoupeDisplaySource => _areaSelector.LoupeDisplaySource;

    /// <summary>ルーペを表示中かどうかを取得する。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsLoupeVisible => _areaSelector.IsLoupeVisible;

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
            var change = _session.SetSource(
                value,
                value is { IsDisposed: false } source
                    ? new EsSize(source.Size.Width, source.Size.Height)
                    : default);

            if (!change.IsChanged)
            {
                return;
            }

            if (change.ShouldClearSelection)
            {
                _areaSelector.ClearSelection();
                _areaSelector.ClearLoupe();
                _areaSelector.InvalidateRender();
                return;
            }

            if (change.ShouldClearLoupeSource)
            {
                _areaSelector.ClearLoupe();
            }
            else if (change.LoupeSource is { } loupeSource)
            {
                _areaSelector.SetLoupeSource(loupeSource, DisplaySource);
            }

            _areaSelector.InvalidateRender();
        }
    }

    /// <summary>ズーム画像の表示用射影を取得または設定する（省略可能）。</summary>
    /// <value>拡大元と寸法が一致するときだけ使われる表示用の射影。</value>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Image? DisplaySource
    {
        get => _zoomView.DisplaySource;
        set
        {
            _zoomView.DisplaySource = value;
            if (LoupeSource is { } loupeSource)
            {
                _areaSelector.SetLoupeSource(loupeSource, value);
            }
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

    /// <summary>重ねた要素から転送されたドラッグのパンを開始する（共通 API 名）。</summary>
    /// <param name="position">ポインター位置（このコントロールの座標）。</param>
    public void BeginPan(EsPoint position) => _zoomView.BeginPan(position);

    /// <summary>重ねた要素から転送されたドラッグ中のパン位置を反映する（共通 API 名）。</summary>
    /// <param name="position">ポインター位置（このコントロールの座標）。</param>
    public void PanTo(EsPoint position) => _zoomView.PanTo(position);

    /// <summary>重ねた要素から転送されたドラッグのパンを終了する（共通 API 名）。</summary>
    public void EndPan() => _zoomView.EndPan();

    /// <summary>ホイールの回転量をズームビューへパン操作として転送する。</summary>
    public void PanByWheel(EsVector delta, EsAxis axis) => _zoomView.PanByWheel(delta, axis);

    /// <summary>ホイール操作によるズームをズームビューへ適用する。</summary>
    public void ZoomByWheel(ZoomDirection direction, EsPoint? pointerPosition = null)
        => _zoomView.ZoomByWheel(direction, pointerPosition);

    /// <summary>画像の表示矩形（ビューポート座標・DIP）を取得する。</summary>
    public EsRect ResolveImageRectViewport() => _zoomView.ResolveImageRectViewport();

    /// <summary>クライアント座標からピクセルへ変換する倍率を取得する。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double ResolveClientScaling() => _zoomView.ResolveClientScaling();

    /// <summary>現在のクライアント DPIを取得する。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int ResolveDeviceDpi() => _zoomView.DeviceDpi;

    /// <summary>画像の周囲へ描く処理をズームビューへ設定する。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action<Graphics, RectangleF, double>? SurroundRenderer
    {
        get => _zoomView.SurroundRenderer;
        set => _zoomView.SurroundRenderer = value;
    }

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
        get => _areaSelector.MarqueeAppearance;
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
        get => _areaSelector.LoupeAppearance;
        set => _areaSelector.LoupeAppearance = value;
    }

    /// <summary>操作ラベルの文言を描画時に生成するデリゲート。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<string?>? OperationTextProvider
    {
        get => _areaSelector.OperationTextProvider;
        set => _areaSelector.OperationTextProvider = value;
    }

    /// <summary>情報ラベルの文言を描画時に生成するデリゲート。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<string?>? InfoTextProvider
    {
        get => _areaSelector.InfoTextProvider;
        set => _areaSelector.InfoTextProvider = value;
    }

    /// <summary>サイズラベルの文言を描画時に評価するデリゲート。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<string?>? SizeLabelOverrideProvider
    {
        get => _areaSelector.SizeLabelOverrideProvider;
        set => _areaSelector.SizeLabelOverrideProvider = value;
    }

    /// <summary>サイズラベルの表示スケーリングを矩形ごとに解決するプロバイダ。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<EsRect, double>? SizeLabelDisplayScalingProvider
    {
        get => _areaSelector.SizeLabelDisplayScalingProvider;
        set => _areaSelector.SizeLabelDisplayScalingProvider = value;
    }

    /// <summary>暗転マスクを描くかどうかを取得する。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowOuterMask => _areaSelector.ShowOuterMask;

    /// <summary>DPI スケーリング係数（対象座標 / ローカル DIP の倍率）。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double ClientToSourceScaling
    {
        get => _areaSelector.ClientToSourceScaling;
        set => _areaSelector.ClientToSourceScaling = value;
    }

    /// <summary>サイズラベル表示用の DPI スケーリング係数。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double DisplayScaleScaling
    {
        get => _areaSelector.DisplayScaleScaling;
        set => _areaSelector.DisplayScaleScaling = value;
    }

    /// <summary>ルーペの DIP → 物理ピクセル倍率。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double LoupeClientToPixelScaling
    {
        get => _areaSelector.LoupeClientToPixelScaling;
        set => _areaSelector.LoupeClientToPixelScaling = value;
    }

    /// <summary>ログの出力先を取得または設定する（内包コントロールへ伝搬する）。</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ILogger Logger
    {
        get => _logger;
        set
        {
            _logger = value ?? NullLogger.Instance;
            _session.Logger = _logger;
            _areaSelector.Logger = _logger;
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
            _session.LogPrefix = value;
            _areaSelector.LogPrefix = value;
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

    /// <summary>設定を内包コントロールへ分配する。</summary>
    private void ApplyOptions()
    {
        var values = _session.SetOptions(_options, _hostAppearance);

        _areaSelector.MarqueeAppearance = _hostAppearance;
        _areaSelector.Options = values.AreaSelector;
        _areaSelector.Mode = values.AreaSelectorMode;
        _areaSelector.Visible = values.IsAreaSelectorVisible;
        _areaSelector.Enabled = values.IsAreaSelectorHitTestVisible;

        _zoomView.ApplyConfig(_options.Zoom);
    }

    /// <summary>領域選択コントロールが受け取ったホイールをズームビューへ転送する。</summary>
    private void OnAreaSelectorWheel(object? sender, MouseEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        var delta = e.Delta / (double)SystemInformation.MouseWheelScrollDelta;
        var intentModifiers = ZoomWheelModifiers.None
            | ((ModifierKeys & Keys.Control) != 0 ? ZoomWheelModifiers.Control : ZoomWheelModifiers.None)
            | ((ModifierKeys & Keys.Shift) != 0 ? ZoomWheelModifiers.Shift : ZoomWheelModifiers.None);
        var intent = ZoomWheelIntent.Resolve(intentModifiers, delta);

        if (intent.Action == ZoomWheelAction.Zoom)
        {
            var scaling = _zoomView.ResolveClientScaling();
            _zoomView.ZoomByWheel(
                intent.Direction,
                new EsPoint(
                    DpiScaler.ToDip(e.Location.X, scaling),
                    DpiScaler.ToDip(e.Location.Y, scaling)));
        }
        else
        {
            _zoomView.PanByWheel(new EsVector(0, delta), intent.PanAxis);
        }
    }

    /// <summary>ズームビューのビューポート変化へ追従する。</summary>
    private void OnZoomViewportChanged(object? sender, EventArgs e)
    {
        _areaSelector.NotifyViewportChanged();
        RaiseViewportChanged();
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