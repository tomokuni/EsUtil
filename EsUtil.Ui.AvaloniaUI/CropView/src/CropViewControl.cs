using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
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
using EsUtil.Ui.AvaloniaUI.Interop;
using EsUtil.Ui.AvaloniaUI.Interop.Imaging;
using EsUtil.Ui.AvaloniaUI.Loupe;
using EsUtil.Ui.AvaloniaUI.Marquee;
using EsUtil.Ui.AvaloniaUI.ZoomView;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using CoreLogMessage = EsUtil.Feature.CropView.Logging.CropViewLogMessage;
using UiLogMessage = EsUtil.Ui.AvaloniaUI.CropView.Logging.CropViewLogMessage;

namespace EsUtil.Ui.AvaloniaUI.CropView;

/// <summary>画像の表示と領域選択（ズームビュー + 選択矩形 + ルーペ）を 1 つにまとめた複合コントロール（AvaloniaUI 実装）。</summary>
/// <remarks>
/// <b>適用パターン</b>: Facade / Composite。<br/>
/// 下から <see cref="ZoomViewControl"/>（画像表示・ズーム・パン）→ <see cref="MarqueeControl"/>（選択矩形）→
/// <see cref="LoupeControl"/>（拡大鏡）の順に重ね、内包コントロールの生成・座標変換・イベント購読・状態同期を本クラスに集約する。<br/>
/// <br/>
/// <b>モードと表示スイッチ</b>: <see cref="CropViewMode.Crop"/> / <see cref="CropViewMode.AreaSelect"/> は選択矩形とルーペを使う。<br/>
/// <see cref="CropViewMode.None"/> または <see cref="CropViewOptions.IsSelectionEnabled"/> が false の場合は画像表示のみ（ズームビュー）として動作し、<br/>
/// 選択矩形を隠して入力を受け取らないため、ポインター・ホイールはズームビューが直接受け取る。<br/>
/// <see cref="CropViewOptions.ShowLoupe"/> が false の場合はルーペを表示しない（選択矩形は使える）。<br/>
/// <see cref="Options"/> と <see cref="Mode"/> を設定すると内包コントロールへ一括で適用される。<br/>
/// <br/>
/// <b>自動結線</b>: 座標変換は内包するズームビューの表示変換から組み立てるため、ホストは座標変換ポートを設定しない。<br/>
/// ホイールは選択矩形が受け取ったときだけズームビューへ転送する（選択矩形を使わない間はズームビューが直接受け取る）。<br/>
/// ズームビューのビューポート変化は選択矩形の再描画とルーペの再配置へ自動で追従する。
/// </remarks>
public sealed class CropViewControl : Panel
{
    /// <summary>ズームビューコントロール（画像表示。 最下層）。</summary>
    private readonly ZoomViewControl _zoomView = new() { ZIndex = 0 };

    /// <summary>選択矩形コントロール（選択枠・ハンドル・マスク・ラベル。 ズームビューの上）。</summary>
    private readonly MarqueeControl _marquee = new(new SelectionOverlayCursorService())
    {
        IsHitTestVisible = true,
        ZIndex = 60,
        ClipToBounds = true,
    };

    /// <summary>ルーペコントロール（拡大鏡。 最上層で入力を受け取らない）。</summary>
    private readonly LoupeControl _loupe = new() { ZIndex = 70, IsHitTestVisible = false };

    /// <summary>ズームビューの表示変換から組み立てた座標変換ポート。</summary>
    private readonly ICoordTransform _coordTransform;

    /// <summary>表示中の画像のサイズ（対象座標の境界。 未設定時は default）。</summary>
    private EsSize _sourceSize;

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
    /// <remarks>
    /// 子コントロールを重なり順（ズームビュー → 選択矩形 → ルーペ）で追加し、座標変換・イベント・ホイール転送を配線する。<br/>
    /// 座標変換はズームビューの表示変換（<see cref="ZoomViewControl.ClientToDisplayedSource"/> / <see cref="ZoomViewControl.DisplayedSourceToClient"/>）から組み立てる。
    /// </remarks>
    public CropViewControl()
    {
        _coordTransform = new CoordTransform(
            dip => _zoomView.ClientToDisplayedSource(dip.ToAvaloniaPoint()).ToEsPoint(),
            source => _zoomView.DisplayedSourceToClient(source.ToAvaloniaPoint()).ToEsPoint(),
            () => _sourceSize.Width > 0 && _sourceSize.Height > 0 ? _sourceSize : null);

        _loupe.HorizontalAlignment = HorizontalAlignment.Left;
        _loupe.VerticalAlignment = VerticalAlignment.Top;

        Children.Add(_zoomView);
        Children.Add(_marquee);
        Children.Add(_loupe);

        _marquee.SetCoordTransform(_coordTransform);
        _loupe.SetCoordTransform(_coordTransform);

        _marquee.SelectionChanged += OnMarqueeSelectionChanged;
        _marquee.LoupePositionMoved += OnMarqueeLoupePositionMoved;
        _marquee.ConfirmRequested += (_, e) => RaiseConfirmRequested(e.Rect);
        _marquee.CancelRequested += (_, _) => RaiseCancelRequested();
        _marquee.Rendered += OnMarqueeRendered;
        _marquee.PointerWheelChanged += OnMarqueeWheelChanged;

        _loupe.Rendered += OnLoupeRendered;
        _loupe.CenterPointProvider = () =>
            _marquee.TryGetCurrentLoupePosition(out var current) ? current : null;

        _zoomView.ViewportChanged += OnZoomViewportChanged;

        ApplyOptions();
    }

    // ====================================================================
    // 公開 API: 設定・モード・表示スイッチ
    // ====================================================================

    /// <summary>設定（選択矩形・ルーペ・ラベル・破線・ズーム）を取得または設定する。</summary>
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

    /// <summary>動作モードを取得または設定する。</summary>
    /// <value><see cref="CropViewMode"/>（Crop / AreaSelect / None）。 既定は Crop。</value>
    /// <remarks>
    /// - Crop / AreaSelect: 選択矩形とルーペを表示し、選択矩形が入力を受け取る。<br/>
    /// - None: 画像表示のみ（選択矩形を隠して入力を受け取らない。 ズームビューが入力を受け取る）。
    /// </remarks>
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
    /// <remarks><see cref="CropViewOptions.IsSelectionEnabled"/> の読み書きである。</remarks>
    public bool IsSelectionEnabled
    {
        get => _options.IsSelectionEnabled;
        set => Options = _options with { IsSelectionEnabled = value };
    }

    /// <summary>ルーペを表示するかどうかを取得または設定する。</summary>
    /// <value>true の場合は選択矩形を使うモードでルーペを表示する。 false の場合は表示しない。</value>
    /// <remarks><see cref="CropViewOptions.ShowLoupe"/> の読み書きである。</remarks>
    public bool ShowLoupe
    {
        get => _options.ShowLoupe;
        set => Options = _options with { ShowLoupe = value };
    }

    // ====================================================================
    // 公開 API: 内包コントロール
    // ====================================================================

    /// <summary>内包するズームビューコントロールを取得する。</summary>
    /// <value>画像の表示・ズーム・パンを担うコントロール。</value>
    public ZoomViewControl ZoomView => _zoomView;

    /// <summary>内包する選択矩形コントロールを取得する。</summary>
    /// <value>選択矩形・ハンドル・暗転マスク・ラベルを担うコントロール。</value>
    public MarqueeControl Marquee => _marquee;

    /// <summary>内包するルーペコントロールを取得する。</summary>
    /// <value>拡大鏡を担うコントロール。</value>
    public LoupeControl Loupe => _loupe;

    // ====================================================================
    // 公開 API: 選択状態・操作
    // ====================================================================

    /// <summary>現在の選択状態（選択矩形の有無）を取得する。</summary>
    /// <value>選択矩形がある場合は true。</value>
    public bool HasSelection => _marquee.HasSelection;

    /// <summary>現在の選択矩形（対象座標）を取得する。</summary>
    /// <value>選択矩形。 未選択時は 0x0 の空矩形。</value>
    public Rect SelectionSourceRect => _marquee.SelectionSourceRect.ToAvaloniaRect();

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
    /// <remarks>成立しない寸法（幅または高さが 0 以下）は選択解除として扱う。</remarks>
    public void SetSelection(Rect rect)
    {
        if (SelectionUsability.IsUsable(rect.Width, rect.Height))
        {
            _marquee.SetSelection(rect.ToEsRect());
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
    /// <remarks>拡大元画像が未設定の間は表示しない（<see cref="SetLoupeSource"/> の後に呼び出す）。</remarks>
    public void SetLoupePosition(Point sourcePos)
    {
        if (_loupe.Parent is null)
        {
            return;
        }

        UpdateLoupePosition(sourcePos.ToEsPoint());
    }

    /// <summary>ルーペの拡大元画像と表示用の射影を設定する。</summary>
    /// <param name="source">拡大元のコア画像。 null で解除する。</param>
    /// <param name="display">表示用の射影（省略可）。 0 コピーで描ける Avalonia の画像を渡せる。</param>
    /// <remarks>拡大元画像が未設定の間はルーペを表示しない。 解除時は表示も解除する。</remarks>
    public void SetLoupeSource(EsReadOnlyBitmap? source, IImage? display = null)
    {
        _loupe.Source = source;
        _loupe.DisplaySource = display;

        if (source is null)
        {
            UpdateLoupeVisibility();
        }
    }

    /// <summary>ルーペを非表示にして後片付けする（拡大元画像・表示用の射影・中心を解放する）。</summary>
    public void ClearLoupe()
    {
        _loupe.Source = null;
        _loupe.DisplaySource = null;
        _loupe.CenterPoint = null;
        UpdateLoupeVisibility();
        _loupe.InvalidateRender();
    }

    /// <summary>ルーペ中心（対象座標）。 未設定時は null。</summary>
    public Point? LoupeCenterPoint => _loupe.CenterPoint is { } center ? center.ToAvaloniaPoint() : null;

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
            _sourceSize = value is { } image ? image.Size.ToEsSize() : default;

            if (value is null)
            {
                _marquee.ClearSelection();
                ClearLoupe();
                _marquee.InvalidateRender();
                return;
            }

            if (value is EsBitmapAdapter adapter)
            {
                _loupe.Source = adapter.GetEsBitmap();
                _loupe.DisplaySource = value;
            }

            UpdateLoupeVisibility();
            _marquee.InvalidateRender();
            _loupe.InvalidateRender();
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
    /// <remarks>モードから導出する表示可否（ハンドル）は設定時に上書きし直す。</remarks>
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
    /// <value>外観の単一値。 既定は <see cref="LoupeAppearance.Default"/>。</value>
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
    /// <value>ロガー。 null を設定した場合は出力なしになる。</value>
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
    /// <value>接頭辞（例: <c>[CropView]</c>）。 null または空白を設定すると既定値へ戻す。</value>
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

    /// <summary>設定とモードを内包コントロールへ分配する。</summary>
    private void ApplyOptions()
    {
        var values = CropViewChildValues.Resolve(_options, _mode, _hostAppearance);

        _marquee.Options = values.Marquee;
        _marquee.Appearance = values.MarqueeAppearance;
        _marquee.IsVisible = values.IsMarqueeVisible;
        _marquee.IsHitTestVisible = values.IsMarqueeHitTestVisible;

        _loupe.Options = values.Loupe;
        _loupe.PositionOffset = values.LoupeOffset;

        _zoomView.ApplyConfig(_options.Zoom);

        UpdateLoupeVisibility();

        _marquee.InvalidateRender();
        _loupe.InvalidateRender();
    }

    /// <summary>ルーペの表示可否をモード・設定・拡大元画像・中心から更新する。</summary>
    private void UpdateLoupeVisibility()
    {
        var state = CropViewState.Resolve(_mode, _options);
        var isVisible = state.IsLoupeVisible(_loupe.Source is not null, _loupe.CenterPoint is not null);
        _loupe.IsVisible = isVisible;

        var showCoordLabel = CropViewState.ShouldShowCursorCoordLabel(_hostAppearance.ShowCoordLabel, isVisible);
        if (_marquee.Appearance.ShowCoordLabel != showCoordLabel)
        {
            _marquee.Appearance = _marquee.Appearance with { ShowCoordLabel = showCoordLabel };
            _marquee.InvalidateRender();
        }
    }

    /// <summary>ルーペの中心位置を設定して表示可否を更新する。</summary>
    /// <param name="sourcePos">ルーペ中心（対象座標）。</param>
    private void UpdateLoupePosition(EsPoint sourcePos)
    {
        _loupe.CenterPoint = sourcePos;
        UpdateLoupeVisibility();
    }

    /// <summary>選択矩形の変更時にルーペ画像上の破線を描き直す。</summary>
    private void OnMarqueeSelectionChanged(object? sender, SelectionRectEventArgs e) => _loupe.InvalidateRender();

    /// <summary>ルーペ位置の更新を処理する。</summary>
    private void OnMarqueeLoupePositionMoved(object? sender, MarqueePointEventArgs e)
    {
        var position = _marquee.TryGetCurrentLoupePosition(out var current) ? current : e.Point;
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
            CropViewOutlineRenderer.DrawSelectionRect(
                e.Context,
                _marquee.SelectionSourceRect,
                topLeft,
                e.Content.ZoomLevel,
                e.Content.ClientPixelSize,
                _options.Overlay.SelectionRectColorA,
                _options.Overlay.SelectionRectColorB);
        }

        RaiseLoupeRendered(e);
    }

    /// <summary>選択矩形が受け取ったホイールをズームビューへ転送する。</summary>
    private void OnMarqueeWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        var intent = ZoomWheelIntent.Resolve(
            (e.KeyModifiers & KeyModifiers.Control) != 0, (e.KeyModifiers & KeyModifiers.Shift) != 0, e.Delta.Y);
        if (intent.IsZoom)
        {
            _zoomView.ZoomByWheel(intent.ZoomIn, ToViewportPosition(e.GetPosition(_marquee).ToEsPoint()));
        }
        else
        {
            _zoomView.PanByWheel(new EsVector(e.Delta.X, e.Delta.Y).ToAvaloniaVector(), intent.ScrollHorizontal);
        }

        e.Handled = true;
    }

    /// <summary>選択矩形のローカル座標をズームビューのローカル座標へ変換する。</summary>
    private Point ToViewportPosition(EsPoint overlayPosition)
        => _marquee.TranslatePoint(overlayPosition.ToAvaloniaPoint(), _zoomView) ?? overlayPosition.ToAvaloniaPoint();

    /// <summary>ズームビューのビューポート変化へ追従する。</summary>
    private void OnZoomViewportChanged(object? sender, EventArgs e)
    {
        _marquee.InvalidateRender();
        _loupe.RefreshPosition();
        UpdateLoupeVisibility();
        RaiseViewportChanged();
    }

    /// <summary>確定要求イベントを発火する。</summary>
    private void RaiseConfirmRequested(EsRect rect)
    {
        if (ConfirmRequested is { } handler)
        {
            handler(this, new SelectionConfirmedEventArgs(rect.ToAvaloniaRect()));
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
            handler(this, new LoupePositionEventArgs(sourcePos.ToAvaloniaPoint()));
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

    /// <summary>子コントロール（ズームビュー / 選択矩形 / ルーペ）をパネル全面へ配置する。</summary>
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
