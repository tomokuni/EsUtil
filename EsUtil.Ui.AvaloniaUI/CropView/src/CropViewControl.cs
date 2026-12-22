using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using EsUtil.Feature.Loupe;
using EsUtil.Feature.Marquee;
using EsUtil.Feature.ZoomView;
using EsUtil.Platform.Core.Coord;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Ui.AvaloniaUI.Interop;
using EsUtil.Ui.AvaloniaUI.Interop.Imaging;
using EsUtil.Ui.AvaloniaUI.Loupe;
using EsUtil.Ui.AvaloniaUI.Marquee;
using EsUtil.Ui.AvaloniaUI.ZoomView;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using AreaSelectorControl = EsUtil.Ui.AvaloniaUI.AreaSelector.AreaSelectorControl;
using CoreLogMessage = EsUtil.Feature.CropView.Logging.CropViewLogMessage;
using UiLogMessage = EsUtil.Ui.AvaloniaUI.CropView.Logging.CropViewLogMessage;

namespace EsUtil.Ui.AvaloniaUI.CropView;

/// <summary>画像の表示と領域選択（ズームビュー + 領域選択コントロール）を 1 つにまとめた複合コントロール（AvaloniaUI 実装）。</summary>
/// <remarks>
/// <b>適用パターン</b>: Facade / Composite。<br/>
/// 下から <see cref="ZoomViewControl"/>（画像表示・ズーム・パン）→ <see cref="AreaSelectorControl"/>（選択矩形・ルーペ・ラベル・破線）の順に重ね、<br/>
/// 座標変換・イベント・ホイール転送の結線だけを本クラスに集約する（描画は領域選択コントロールが単一所有する）。<br/>
/// <br/>
/// <b>表示スイッチ</b>: <see cref="CropViewOptions.IsSelectionEnabled"/> が false の場合は画像表示のみ（ズームビュー）として動作し、<br/>
/// 領域選択コントロールを隠して入力を受け取らないため、ポインター・ホイールはズームビューが直接受け取る。<br/>
/// <see cref="CropViewOptions.ShowLoupe"/> が false の場合はルーペを表示しない（選択矩形は使える）。<br/>
/// <see cref="Options"/> を設定すると内包コントロールへ一括で適用される。<br/>
/// <br/>
/// <b>自動結線</b>: 座標変換は内包するズームビューの表示変換から組み立てるため、ホストは座標変換ポートを設定しない。<br/>
/// ホイールは領域選択コントロールが受け取ったときだけズームビューへ転送する（選択を使わない間はズームビューが直接受け取る）。<br/>
/// ズームビューのビューポート変化は領域選択コントロールの再描画とルーペの再配置へ自動で追従する。
/// </remarks>
public sealed class CropViewControl : Panel
{
    /// <summary>ズームビューコントロール（画像表示。 最下層）。</summary>
    private readonly ZoomViewControl _zoomView = new() { ZIndex = 0 };

    /// <summary>領域選択コントロール（選択枠・ハンドル・マスク・ラベル・ルーペ。 ズームビューの上）。</summary>
    private readonly AreaSelectorControl _areaSelector = new() { ZIndex = 10 };

    /// <summary>ズームビューの表示変換から組み立てた座標変換ポート。</summary>
    private readonly ICoordTransform _coordTransform;

    /// <summary>表示中の画像のサイズ（対象座標の境界。 未設定時は default）。</summary>
    private EsSize _sourceSize;

    /// <summary>設定（領域選択・ズーム）。</summary>
    private CropViewOptions _options = CropViewOptions.Default;

    /// <summary>ホストが与えた選択矩形の外観（表示可否を導出する前の素材）。</summary>
    private MarqueeAppearance _hostAppearance = MarqueeAppearance.Default;

    /// <summary>設定・画像・内包コントロールへ適用する値を統合する状態。</summary>
    private readonly CropViewSession _session = new();

    /// <summary>ログの出力先。</summary>
    private ILogger _logger = NullLogger.Instance;

    /// <summary>ログの接頭辞（未設定は null）。</summary>
    private string? _logPrefix;

    /// <summary>既定の設定で複合コントロールを初期化する。</summary>
    /// <remarks>
    /// 子コントロールを重なり順（ズームビュー → 領域選択コントロール）で追加し、座標変換・イベント・ホイール転送を配線する。<br/>
    /// 座標変換はズームビューの表示変換（<see cref="ZoomViewControl.ClientToDisplayedSource"/> / <see cref="ZoomViewControl.DisplayedSourceToClient"/>）から組み立てる。
    /// </remarks>
    public CropViewControl()
    {
        _coordTransform = new CoordTransform(
            dip => _zoomView.ClientToDisplayedSource(dip.ToAvaloniaPoint()).ToEsPoint(),
            source => _zoomView.DisplayedSourceToClient(source.ToAvaloniaPoint()).ToEsPoint(),
            () => _sourceSize.Width > 0 && _sourceSize.Height > 0 ? _sourceSize : null);

        Children.Add(_zoomView);
        Children.Add(_areaSelector);

        _areaSelector.SetCoordTransform(_coordTransform);

        _areaSelector.ConfirmRequested += (_, e) => RaiseConfirmRequested(e.SelectionSourceRect);
        _areaSelector.CancelRequested += (_, _) => RaiseCancelRequested();
        _areaSelector.LoupePositionMoved += (_, e) => RaiseLoupePositionMoved(e.Position);
        _areaSelector.LoupeRendered += (_, e) => RaiseLoupeRendered(e);
        _areaSelector.PointerWheelChanged += OnAreaSelectorWheelChanged;

        _zoomView.ViewportChanged += OnZoomViewportChanged;

        ApplyOptions();
    }

    // ====================================================================
    // 公開 API: 設定・表示スイッチ
    // ====================================================================

    /// <summary>設定（領域選択・ズーム）を取得または設定する。</summary>
    /// <value>設定の単一値。 既定は <see cref="CropViewOptions.Default"/>。</value>
    /// <remarks>
    /// 一部の項目だけを変える場合は <c>CropViewOptions.Default with { ... }</c> の形で指定する。<br/>
    /// 同じ値の再設定では更新をスキップする。 設定すると内包コントロールへ一括で適用する。
    /// </remarks>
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
    /// <remarks><see cref="CropViewOptions.IsSelectionEnabled"/> の読み書きである。</remarks>
    public bool IsSelectionEnabled
    {
        get => _options.IsSelectionEnabled;
        set => Options = _options with { IsSelectionEnabled = value };
    }

    /// <summary>ルーペを表示するかどうかを取得または設定する。</summary>
    /// <value>true の場合は選択矩形を使うときにルーペを表示する。 false の場合は表示しない。</value>
    /// <remarks><see cref="CropViewOptions.ShowLoupe"/> の読み書きである。</remarks>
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

    /// <summary>内包する選択矩形コントロールをテストへ限定して参照する。</summary>
    internal MarqueeControl Marquee => _areaSelector.Marquee;

    /// <summary>内包するルーペコントロールをテストへ限定して参照する。</summary>
    internal LoupeControl Loupe => _areaSelector.Loupe;

    /// <summary>ズームビューへ構成処理を適用する。</summary>
    /// <param name="apply">ズームビューへ適用する処理。</param>
    public void UseZoomView(Action<ZoomViewControl> apply)
    {
        ArgumentNullException.ThrowIfNull(apply);
        apply(_zoomView);
    }

    /// <summary>領域選択コントロールを再描画対象として通知する。</summary>
    public void NotifyAreaSelectorViewportChanged() => _areaSelector.NotifyViewportChanged();

    /// <summary>領域選択コントロールへ付加ラベルのプロバイダを一括適用する。</summary>
    public void ApplyAreaSelectorLabelProviders(
        Func<string?>? sizeLabelOverrideProvider,
        Func<EsRect, double>? sizeLabelDisplayScalingProvider,
        Func<string?>? operationTextProvider,
        Func<string?>? infoTextProvider)
    {
        _areaSelector.SizeLabelOverrideProvider = sizeLabelOverrideProvider;
        _areaSelector.SizeLabelDisplayScalingProvider = sizeLabelDisplayScalingProvider;
        _areaSelector.OperationTextProvider = operationTextProvider;
        _areaSelector.InfoTextProvider = infoTextProvider;
    }


    // ====================================================================
    // 公開 API: 選択状態・操作
    // ====================================================================

    /// <summary>現在の選択状態（選択矩形の有無）を取得する。</summary>
    /// <value>選択矩形がある場合は true。</value>
    public bool HasSelection => _areaSelector.HasSelection;

    /// <summary>現在の選択矩形（対象座標）を取得する。</summary>
    /// <value>選択矩形。 未選択時は 0x0 の空矩形。</value>
    public Rect SelectionSourceRect => _areaSelector.SelectionSourceRect;

    /// <summary>Enter キーまたは <see cref="RequestConfirm"/> による確定要求イベント。</summary>
    public event EventHandler<SelectionConfirmedEventArgs>? ConfirmRequested;

    /// <summary>Escape キーまたは <see cref="RequestCancel"/> によるキャンセル要求イベント。</summary>
    public event EventHandler? CancelRequested;

    /// <summary>ルーペ中心の更新イベント（対象座標）。</summary>
    public event EventHandler<LoupePositionEventArgs>? LoupePositionMoved;

    /// <summary>ルーペ描画完了イベント（ホストが付加情報を描画できる）。</summary>
    /// <remarks><see cref="LoupeControl.Rendered"/> を中継する。 描画コンテキストは描画中のみ有効である。</remarks>
    public event EventHandler<LoupeRenderedEventArgs>? LoupeRendered;

    /// <summary>選択確定を要求する（Enter キー相当）。</summary>
    public void RequestConfirm() => _areaSelector.RequestConfirm();

    /// <summary>選択キャンセルを要求する（Escape キー相当）。</summary>
    public void RequestCancel() => _areaSelector.RequestCancel();

    /// <summary>選択矩形をプログラム的に設定する。</summary>
    /// <param name="rect">選択矩形（対象座標）。</param>
    /// <remarks>成立しない寸法（幅または高さが 0 以下）は選択解除として扱う。</remarks>
    public void SetSelection(Rect rect) => _areaSelector.SetSelection(rect);

    /// <summary>選択状態をクリアする。</summary>
    public void ClearSelection() => _areaSelector.ClearSelection();

    /// <summary>選択矩形コントロールへフォーカスを設定する（矢印キー nudge の受付開始）。</summary>
    public void FocusMarquee() => _areaSelector.FocusMarquee();

    /// <summary>選択オーバーレイ（暗転マスク・選択矩形）の再描画を要求する。</summary>
    public void RequestRedraw() => _areaSelector.RequestRedraw();

    // ====================================================================
    // 公開 API: ルーペ
    // ====================================================================

    /// <summary>ルーペの中心位置（対象座標）を設定して表示を開始する。</summary>
    /// <param name="sourcePos">ルーペ中心（対象座標）。</param>
    /// <remarks>拡大元画像が未設定の間は表示しない（<see cref="SetLoupeSource"/> の後に呼び出す）。</remarks>
    public void SetLoupePosition(Point sourcePos) => _areaSelector.SetLoupePosition(sourcePos);

    /// <summary>ルーペの拡大元画像と表示用の射影を設定する。</summary>
    /// <param name="source">拡大元のコア画像。 null で解除する。</param>
    /// <param name="display">表示用の射影（省略可）。 0 コピーで描ける Avalonia の画像を渡せる。</param>
    /// <remarks>拡大元画像が未設定の間はルーペを表示しない。 解除時は表示も解除する。</remarks>
    public void SetLoupeSource(EsReadOnlyBitmap? source, IImage? display = null)
        => _areaSelector.SetLoupeSource(source, display);

    /// <summary>ルーペを非表示にして後片付けする（拡大元画像・表示用の射影・中心を解放する）。</summary>
    public void ClearLoupe() => _areaSelector.ClearLoupe();

    /// <summary>ルーペ中心（対象座標）。 未設定時は null。</summary>
    public Point? LoupeCenterPoint => _areaSelector.LoupeCenterPoint;

    /// <summary>ルーペの拡大元画像を取得する。</summary>
    public EsReadOnlyBitmap? LoupeSource => _areaSelector.Loupe.Source;

    /// <summary>ルーペの表示用射影を取得する。</summary>
    public IImage? LoupeDisplaySource => _areaSelector.Loupe.DisplaySource;

    /// <summary>ルーペを表示中かどうかを取得する。</summary>
    public bool IsLoupeVisible => _areaSelector.Loupe.IsVisible;

    // ====================================================================
    // 公開 API: 画像・ズームビュー
    // ====================================================================

    /// <summary>表示する画像を取得または設定する。</summary>
    /// <value>ズーム対象の画像。 null の場合は何も表示しない。 設定すると Fit 表示へリセットする。</value>
    /// <remarks>
    /// <see cref="EsBitmapAdapter"/> を設定した場合はコアの画像をルーペの拡大元として自動で設定する。<br/>
    /// それ以外の画像はルーペの拡大元を <see cref="SetLoupeSource"/> で設定する。<br/>
    /// null を設定すると選択を解除し、ルーペの拡大元も解除する。
    /// </remarks>
    public IImage? Source
    {
        get => _zoomView.Source;
        set
        {
            _zoomView.Source = value;
            var loupeSource = value is EsBitmapAdapter adapter ? adapter.GetEsBitmap() : null;
            var sourceSize = value is { } image ? image.Size.ToEsSize() : default;
            var change = _session.SetSource(loupeSource, sourceSize, value is not null);
            _sourceSize = change.SourceSize;

            if (!change.IsChanged)
            {
                return;
            }

            if (change.ShouldClearSelection)
            {
                _areaSelector.ClearSelection();
                _areaSelector.ClearLoupe();
                _areaSelector.RequestRedraw();
                return;
            }

            if (change.ShouldClearLoupeSource)
            {
                _areaSelector.ClearLoupe();
            }
            else if (change.LoupeSource is { } source)
            {
                _areaSelector.SetLoupeSource(source, value);
            }

            _areaSelector.RequestRedraw();
        }
    }

    /// <summary>ズームビューの外観を取得または設定する。</summary>
    /// <value>外観の単一値。 既定は <see cref="ZoomViewAppearance.Default"/>。</value>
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
    public void BeginPan(Point position) => _zoomView.BeginPan(position);

    /// <summary>重ねた要素から転送されたドラッグ中のポインタ位置を反映する。</summary>
    /// <param name="position">ポインタ位置（このコントロールの座標）。</param>
    public void PanTo(Point position) => _zoomView.PanTo(position);

    /// <summary>重ねた要素から転送されたドラッグのパンを終了する。</summary>
    public void EndPan() => _zoomView.EndPan();

    /// <summary>ホストが受けたホイール操作をズームビューへ転送する。</summary>
    public void ForwardWheel(Vector delta, bool shift, bool zoomIn, Point position)
        => _zoomView.ForwardWheel(delta, shift, zoomIn, position);

    /// <summary>ホイールの回転量をズームビューへパン操作として転送する。</summary>
    public void PanByWheel(Vector delta, bool shift) => _zoomView.PanByWheel(delta, shift);

    /// <summary>ホイール操作によるズームをズームビューへ適用する。</summary>
    public void ZoomByWheel(bool zoomIn, Point? pointerPosition = null)
        => _zoomView.ZoomByWheel(zoomIn, pointerPosition);

    /// <summary>画像の表示矩形（ビューポート座標・DIP）を取得する。</summary>
    public Rect ImageRectViewport() => _zoomView.ImageRectViewport();

    /// <summary>ビューポート座標をコンテンツ座標（対象座標）へ変換する。</summary>
    /// <param name="clientPos">ビューポート座標（DIP）。</param>
    /// <returns>コンテンツ座標（対象座標）。</returns>
    /// <remarks>内包するズームビューの表示変換（Fit 中央寄せを含む）へ委譲する。</remarks>
    public Point ClientToSource(Point clientPos) => _zoomView.ClientToDisplayedSource(clientPos);

    /// <summary>コンテンツ座標（対象座標）をビューポート座標へ変換する。</summary>
    /// <param name="sourcePos">コンテンツ座標（対象座標）。</param>
    /// <returns>ビューポート座標（DIP）。</returns>
    /// <remarks>内包するズームビューの表示変換（Fit 中央寄せを含む）へ委譲する。</remarks>
    public Point SourceToClient(Point sourcePos) => _zoomView.DisplayedSourceToClient(sourcePos);

    /// <summary>ズーム率が変更されたときに発火する。</summary>
    /// <remarks><see cref="ZoomViewControl.ZoomChanged"/> を中継する。</remarks>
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
    /// <value>外観の単一値。 既定は <see cref="MarqueeAppearance.Default"/>。</value>
    /// <remarks>表示可否（ハンドル等）は設定時に領域選択コントロールが導出する。</remarks>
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
    /// <value>外観の単一値。 既定は <see cref="LoupeAppearance.Default"/>。</value>
    public LoupeAppearance LoupeAppearance
    {
        get => _areaSelector.LoupeAppearance;
        set => _areaSelector.LoupeAppearance = value;
    }

    /// <summary>操作ラベルの文言を描画時に生成するデリゲート。</summary>
    public Func<string?>? OperationTextProvider
    {
        get => _areaSelector.OperationTextProvider;
        set => _areaSelector.OperationTextProvider = value;
    }

    /// <summary>情報ラベルの文言を描画時に生成するデリゲート。</summary>
    public Func<string?>? InfoTextProvider
    {
        get => _areaSelector.InfoTextProvider;
        set => _areaSelector.InfoTextProvider = value;
    }

    /// <summary>サイズラベルの文言を描画時に評価するデリゲート。</summary>
    public Func<string?>? SizeLabelOverrideProvider
    {
        get => _areaSelector.SizeLabelOverrideProvider;
        set => _areaSelector.SizeLabelOverrideProvider = value;
    }

    /// <summary>サイズラベルの表示スケーリングを矩形ごとに解決するプロバイダ。</summary>
    public Func<EsRect, double>? SizeLabelDisplayScalingProvider
    {
        get => _areaSelector.SizeLabelDisplayScalingProvider;
        set => _areaSelector.SizeLabelDisplayScalingProvider = value;
    }

    /// <summary>暗転マスクを描くかどうかを取得する。</summary>
    public bool ShowOuterMask => _areaSelector.ShowOuterMask;

    /// <summary>DPI スケーリング係数（対象座標 / ローカル DIP の倍率）。</summary>
    public double ClientToSourceScaling
    {
        get => _areaSelector.ClientToSourceScaling;
        set => _areaSelector.ClientToSourceScaling = value;
    }

    /// <summary>サイズラベル表示用の DPI スケーリング係数。</summary>
    public double DisplayScaleScaling
    {
        get => _areaSelector.DisplayScaleScaling;
        set => _areaSelector.DisplayScaleScaling = value;
    }

    /// <summary>ルーペの DIP → 物理ピクセル倍率。</summary>
    public double LoupeClientToPixelScaling
    {
        get => _areaSelector.LoupeClientToPixelScaling;
        set => _areaSelector.LoupeClientToPixelScaling = value;
    }

    /// <summary>ログの出力先を取得または設定する（内包コントロールへ伝搬する）。</summary>
    /// <value>ロガー。 null を設定した場合は出力なしになる。</value>
    public ILogger Logger
    {
        get => _logger;
        set
        {
            _logger = value ?? NullLogger.Instance;
            _areaSelector.Logger = _logger;
            _zoomView.Logger = _logger;
        }
    }

    /// <summary>ログの接頭辞を取得または設定する。</summary>
    /// <value>接頭辞（例: <c>[CropView]</c>）。 null または空白を設定すると既定値へ戻す。</value>
    public string? LogPrefix
    {
        get => _logPrefix;
        set
        {
            _logPrefix = value;
            CoreLogMessage.SetPrefix(value);
            UiLogMessage.SetPrefix(value);
            _areaSelector.LogPrefix = value;
            _zoomView.LogPrefix = value;
        }
    }

    // ====================================================================
    // 内部実装
    // ====================================================================

    /// <summary>設定を内包コントロールへ分配する。</summary>
    private void ApplyOptions()
    {
        var values = _session.SetOptions(_options, _hostAppearance);

        _areaSelector.MarqueeAppearance = _hostAppearance;
        _areaSelector.Options = values.AreaSelector;
        _areaSelector.Mode = values.AreaSelectorMode;
        _areaSelector.IsVisible = values.IsAreaSelectorVisible;
        _areaSelector.IsHitTestVisible = values.IsAreaSelectorHitTestVisible;

        _zoomView.ApplyConfig(_options.Zoom);
    }

    /// <summary>領域選択コントロールが受け取ったホイールをズームビューへ転送する。</summary>
    private void OnAreaSelectorWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        var intent = ZoomWheelIntent.Resolve(
            (e.KeyModifiers & KeyModifiers.Control) != 0, (e.KeyModifiers & KeyModifiers.Shift) != 0, e.Delta.Y);
        if (intent.IsZoom)
        {
            _zoomView.ZoomByWheel(intent.ZoomIn, ToViewportPosition(e.GetPosition(_areaSelector).ToEsPoint()));
        }
        else
        {
            _zoomView.PanByWheel(new EsVector(e.Delta.X, e.Delta.Y).ToAvaloniaVector(), intent.ScrollHorizontal);
        }

        e.Handled = true;
    }

    /// <summary>領域選択コントロールのローカル座標をズームビューのローカル座標へ変換する。</summary>
    private Point ToViewportPosition(EsPoint areaPosition)
        => _areaSelector.TranslatePoint(areaPosition.ToAvaloniaPoint(), _zoomView) ?? areaPosition.ToAvaloniaPoint();

    /// <summary>ズームビューのビューポート変化へ追従する。</summary>
    private void OnZoomViewportChanged(object? sender, EventArgs e)
    {
        _areaSelector.NotifyViewportChanged();
        RaiseViewportChanged();
    }

    /// <summary>確定要求イベントを発火する。</summary>
    private void RaiseConfirmRequested(Rect rect)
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
    private void RaiseLoupePositionMoved(Point position)
    {
        if (LoupePositionMoved is { } handler)
        {
            handler(this, new LoupePositionEventArgs(position));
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

    /// <summary>子コントロール（ズームビュー / 領域選択）をパネル全面へ配置する。</summary>
    /// <param name="finalSize">パネルの最終サイズ。</param>
    /// <returns>パネルの最終サイズ。</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var fullRect = new Rect(finalSize);
        foreach (var child in Children)
        {
            child.Arrange(fullRect);
        }

        return finalSize;
    }
}