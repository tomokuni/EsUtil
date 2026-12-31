using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using EsUtil.Platform.Core.Coord;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core;
using EsUtil.Feature.ZoomView.MewUI.Logging;
using EsUtil.Platform.MewUI;
using Microsoft.Extensions.Logging;


namespace EsUtil.Feature.ZoomView.MewUI;

/// <summary>ズーム・パン可能な画像表示コントロール（MewUI 実装。 フレームワーク標準の描画で描く）。</summary>
/// <remarks>
/// <b>UI 層の責務は 3 つだけ</b>である（判断・値・計算はコアの <see cref="ZoomViewCore"/> が単一所有する）。<br/>
/// 1. <b>入力ブリッジ</b>: マウス・ホイールのイベントをコア型へ変換してセッションへ渡し、返された効果（再描画・ポインタキャプチャ）を適用する。<br/>
/// 2. <b>描画</b>: セッションの値（画像表示矩形・スクロールバー・外観）を MewUI の描画 API へ写す（外観値・判断を持たない）。<br/>
/// 3. <b>ホスト結線</b>: プロパティ機構（<c>MewProperty</c>）・DPI 追従・ポインタキャプチャ・レイアウト。<br/>
/// <br/>
/// <b>Avalonia 版との違い</b>: 内部の <c>Image</c> + <c>RenderTransform</c> + <c>ScrollBar</c> を持たず、<br/>
/// MewUI の描画コンテキストへ 1 回の <c>DrawImage</c> で描画する（中間ビットマップも Transform の合成も不要）。<br/>
/// スクロールバーはオーバーレイとして自前描画する（描画内容はセッションの値に従う）。<br/>
/// 見た目（スクロールバーの太さ・余白・下地色）は <see cref="ZoomViewAppearance"/> が単一所有し、<br/>
/// ホストが設定する（Avalonia 版は標準 <c>ScrollBar</c> を使うため太さ・余白は本値を使用しない）。
/// </remarks>
public sealed class ZoomViewControl : Control
{
    /// <summary><see cref="Source"/> プロパティ（ズーム対象の画像）。</summary>
    /// <remarks>設定すると Fit 表示（ズーム率 0・オフセット 0）へリセットする。</remarks>
    public static readonly MewProperty<EsReadOnlyBitmap?> SourceProperty =
        MewProperty<EsReadOnlyBitmap?>.Register<ZoomViewControl>(
            nameof(Source), null, MewPropertyOptions.AffectsRender,
            changed: static (owner, _, _) => owner.OnSourceChanged());

    /// <summary><see cref="DisplaySource"/> プロパティ（ホストが表示に使う画像の射影）。</summary>
    public static readonly MewProperty<IImage?> DisplaySourceProperty =
        MewProperty<IImage?>.Register<ZoomViewControl>(
            nameof(DisplaySource), null, MewPropertyOptions.AffectsRender);

    /// <summary><see cref="IsCenterAlign"/> プロパティ（画像がビューポートより小さい軸の中央寄せ）。</summary>
    public static readonly MewProperty<bool> CenterAlignProperty =
        MewProperty<bool>.Register<ZoomViewControl>(
            nameof(IsCenterAlign), true, MewPropertyOptions.AffectsRender,
            changed: static (owner, _, _) => owner.OnCenterAlignChanged());

    /// <summary><see cref="ClientToPixelScaling"/> プロパティ（DIP → 物理ピクセルのスケーリング係数）。</summary>
    public static readonly MewProperty<double> ClientToPixelScalingProperty =
        MewProperty<double>.Register<ZoomViewControl>(nameof(ClientToPixelScaling), 1.0, MewPropertyOptions.AffectsRender);

    /// <summary>ズームの状態・判断・計算を単一所有するセッション。</summary>
    private readonly ZoomViewCore _session;

    /// <summary>画像の描画と変換の保持を担う層。</summary>
    private readonly ZoomImageRenderer _imageRenderer = new();

    /// <summary>ズームビューコントロールを既定の設定で初期化する。</summary>
    public ZoomViewControl() : this(ZoomOptions.Default) { }

    /// <summary>ズームビューコントロールを指定の設定で初期化する。</summary>
    /// <param name="config">ズーム遷移の設定。 null の場合は既定値。</param>
    /// <remarks>
    /// 画像は静止画として扱い連続再描画を無効化する。 ズーム・パンの変更時のみ再描画する。<br/>
    /// セッションの通知（ズーム状態・ビューポートの変化）を購読し、自 UI の公開イベントへ転送する。
    /// </remarks>
    public ZoomViewControl(ZoomOptions? config)
    {
        _session = new ZoomViewCore(config);
        _session.Subscribe(OnSessionNotified);

        // 静止画のため、ズーム・パンの変更時（InvalidateVisual）だけ描画する
    }

    /// <summary>ズームの状態・判断・計算を単一所有するセッションを取得する（テスト用アクセサ）。</summary>
    /// <value>セッション。 ホストは本プロパティを使わず、コントロールの公開 API を使用する。</value>
    internal ZoomViewCore Session => _session;

    /// <summary>ズーム遷移の設定を適用する（複合コントロールから設定を分配するための内部入口）。</summary>
    /// <param name="config">新しいズーム遷移の設定。</param>
    /// <remarks>設定は生成時に渡す。 複合コントロールの設定変更からも反映できるよう内部入口だけを持つ。</remarks>
    internal void ApplyConfig(ZoomOptions config) => Apply(_session.ApplyConfig(config));

    /// <summary>ズーム操作ログの出力先を取得または設定する。</summary>
    /// <value>ロガー。 null を設定した場合は出力なしとして扱う。</value>
    /// <remarks>null の吸収（<c>?? NullLogger.Instance</c>）は呼び出し側で行う（規則は .github/ログ規約.md が所有する）。</remarks>
    public ILogger Logger
    {
        get => _session.Logger;
        set => _session.Logger = value;
    }

    /// <summary>ログの接頭辞を取得または設定する（ロガーと一緒に設定する）。</summary>
    /// <value>接頭辞（例: <c>[ZoomView]</c>）。 null または空白を設定すると既定値へ戻す。</value>
    /// <remarks>本アセンブリのログ定義（<see cref="ZoomViewLogMessage"/>）の接頭辞を設定する。</remarks>
    public string? LogPrefix
    {
        get => _logPrefix;
        set
        {
            _logPrefix = value;
            Session.LogPrefix = value;
        }
    }

    /// <summary>ログの接頭辞（未設定は null。 既定値は定義クラスが持つ）。</summary>
    private string? _logPrefix;

    /// <summary>ズーム率が変更されたときに発火する（実効ズーム率・Fit 状態・ズーム可否を通知する）。</summary>
    public event EventHandler<ZoomChangedEventArgs>? ZoomChanged;

    /// <summary>ビューポート（パン・ズーム・表示サイズ）が変化したときに発火する。</summary>
    /// <remarks>
    /// ホストが重ねたオーバーレイ（選択枠・ルーペ等）を追従させるために使用する。<br/>
    /// ズーム率の変更・パン・ビューポートのサイズ変更で発火する。
    /// </remarks>
    public event EventHandler? ViewportChanged;
    /// <summary>表示する画像（ズーム対象）を取得または設定する。</summary>
    /// <value>ズーム対象の画像。 null の場合は何も表示しない。 設定すると Fit 表示へリセットする。</value>
    public EsReadOnlyBitmap? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    /// <summary>表示用の射影を取得または設定する（省略可能）。</summary>
    /// <value>拡大元と寸法が一致するときだけ使われる表示用の射影。</value>
    /// <remarks>一致しない場合と破棄済みの場合は拡大元の画素から描く。</remarks>
    public IImage? DisplaySource
    {
        get => GetValue(DisplaySourceProperty);
        set => SetValue(DisplaySourceProperty, value);
    }

    /// <summary>画像の中央寄せ / 左上寄せを取得または設定する（画像がビューポートより小さい軸にのみ作用する）。</summary>
    /// <value>true の場合は中央寄せ、false の場合は左上寄せ。</value>
    public bool IsCenterAlign
    {
        get => GetValue(CenterAlignProperty);
        set => SetValue(CenterAlignProperty, value);
    }

    /// <summary>表示 DIP を物理ピクセルへ変換するスケーリング係数を取得または設定する。</summary>
    /// <value>スケーリング係数。 DPI 変更時に自動更新される。</value>
    public double ClientToPixelScaling
    {
        get => GetValue(ClientToPixelScalingProperty);
        set => SetValue(ClientToPixelScalingProperty, value);
    }

    /// <summary>ズームビューの外観（下地・スクロールバー）を取得または設定する。</summary>
    /// <value>外観の単一値。 既定は暗色の下地・スクロールバー表示。</value>
    /// <remarks>
    /// 外観はコア（<see cref="ZoomViewAppearance"/>）が単一所有する。<br/>
    /// 本プロパティはコアへ渡す窓口であり、本コントロールは外観値を保持しない（同値の再設定では再描画しない）。
    /// </remarks>
    public ZoomViewAppearance Appearance
    {
        get => _session.Appearance;
        set => Apply(_session.SetAppearance(value));
    }

    /// <summary>現在の実効ズーム率（%）を取得または設定する。</summary>
    /// <value>Fit 中は実効倍率（ビューポートと元画像サイズから算出）、固定倍率中はズーム率。 0 にはならない。</value>
    /// <remarks>
    /// <b>setter</b> は 0 より大きい値のみ受け付ける（Fit へは <see cref="ZoomFit"/> を使用する）。<br/>
    /// 設定値は <see cref="ZoomOptions"/> の範囲へクランプされ、ズーム中心を維持したまま倍率を変更する。
    /// </remarks>
    public double ZoomPercent
    {
        get => _session.ZoomPercent;
        set => Apply(_session.SetFixedZoom(value));
    }

    /// <summary>現在 Fit 表示中かどうかを取得する。</summary>
    /// <value>Fit 表示中なら true。</value>
    /// <remarks><see cref="ZoomPercent"/> は実効値のため 0 にならない。 Fit 判定には本プロパティを使用する。</remarks>
    public bool IsFit => _session.IsFit;

    /// <summary>ズームイン可能かどうかを取得する。</summary>
    /// <value>ズームイン可能なら true。 画像未設定時は false。</value>
    public bool CanZoomIn => _session.CanZoomIn;

    /// <summary>ズームアウト可能かどうかを取得する。</summary>
    /// <value>ズームアウト可能なら true。 画像未設定時は false。</value>
    public bool CanZoomOut => _session.CanZoomOut;

    /// <summary>画像の表示サイズ（ビューポート座標・DIP）を取得する。</summary>
    /// <returns>表示サイズ。 画像未設定時は default。</returns>
    public EsSize DisplaySize
    {
        get
        {
            try
            {
                return _session.DisplaySize;
            }
            catch (Exception ex) when (EsErrors.IsRecoverable(ex))
            {
                // 公開ファサードとして内部の例外を集約して記録し、呼び出し側へ伝搬する（例外処理規約 §4）
                Logger.LogOperationError(ex, nameof(DisplaySize), prefix: _logPrefix);
                throw;
            }
        }
    }

    /// <summary>画像の表示矩形（ビューポート座標・DIP）を取得する。</summary>
    /// <returns>画像の表示矩形。 画像未設定時は default。</returns>
    public EsRect ResolveImageRectViewport()
    {
        try
        {
            return _session.ImageRect;
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 公開ファサードとして内部の例外を集約して記録し、呼び出し側へ伝搬する（例外処理規約 §4）
            Logger.LogOperationError(ex, nameof(ResolveImageRectViewport), prefix: _logPrefix);
            throw;
        }
    }

    /// <summary>ビューポート座標をコンテンツ座標（元画像ピクセル）へ変換する（画像表示矩形の原点基準）。</summary>
    /// <param name="viewportPos">ビューポート座標（DIP）。</param>
    /// <returns>コンテンツ座標（元画像ピクセル）。</returns>
    /// <remarks>Fit 中央寄せの原点補正を含む。 変換はコアのセッションへ委譲する。</remarks>
    public EsPoint ClientToDisplayedSource(EsPoint viewportPos)
    {
        try
        {
            return _session.ClientToDisplayedSource(viewportPos);
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 公開ファサードとして内部の例外を集約して記録し、呼び出し側へ伝搬する（例外処理規約 §4）
            Logger.LogOperationError(ex, nameof(ClientToDisplayedSource), prefix: _logPrefix);
            throw;
        }
    }

    /// <summary>コンテンツ座標（元画像ピクセル）をビューポート座標へ変換する（画像表示矩形の原点基準）。</summary>
    /// <param name="contentPos">コンテンツ座標（元画像ピクセル）。</param>
    /// <returns>ビューポート座標（DIP）。</returns>
    /// <remarks>Fit 中央寄せの原点補正を含む。 変換はコアのセッションへ委譲する。</remarks>
    public EsPoint DisplayedSourceToClient(EsPoint contentPos)
    {
        try
        {
            return _session.DisplayedSourceToClient(contentPos);
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 公開ファサードとして内部の例外を集約して記録し、呼び出し側へ伝搬する（例外処理規約 §4）
            Logger.LogOperationError(ex, nameof(DisplayedSourceToClient), prefix: _logPrefix);
            throw;
        }
    }

    /// <summary>ホイールの回転量でパンする（回転量から移動量への換算を単一所有する）。</summary>
    /// <param name="delta">ホイールの回転量（X = 横 / Y = 縦。 1 ノッチ = 1.0）。</param>
    /// <param name="axis">パンする軸（X なら縦回転を横パンとして扱う）。</param>
    /// <remarks>ホストが他のコントロール（選択オーバーレイ等）で受けたホイールを転送する場合にも使用する。</remarks>
    public void PanByWheel(EsVector delta, EsAxis axis)
    {
        try
        {
            Apply(_session.PanByWheel(delta, axis));
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 公開ファサードとして内部の例外を集約して記録し、呼び出し側へ伝搬する（例外処理規約 §4）
            Logger.LogOperationError(ex, nameof(PanByWheel), prefix: _logPrefix);
            throw;
        }
    }

    /// <summary>Ctrl+ホイールのズームを適用する（ホイール操作の公開 API）。</summary>
    /// <param name="direction">ズームインまたはズームアウトの方向。</param>
    /// <param name="pointerPosition">ズーム中心とする位置（DIP）。 null の場合はビューポート中心。</param>
    /// <remarks>ホストが他のコントロールで受けたホイールを転送する場合にも使用する。</remarks>
    public void ZoomByWheel(ZoomDirection direction, EsPoint? pointerPosition = null)
        => Apply(_session.ZoomByWheel(direction, pointerPosition));

    /// <summary>ズームインする（⊖⊕ ボタン。 次のレベルへ移動する）。</summary>
    /// <remarks>移動先がなければ何もしない（現在のズーム率を維持する）。</remarks>
    public void ZoomIn()
    {
        try
        {
            Apply(_session.ZoomIn());
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 公開ファサードとして内部の例外を集約して記録し、呼び出し側へ伝搬する（例外処理規約 §4）
            Logger.LogOperationError(ex, nameof(ZoomIn), prefix: _logPrefix);
            throw;
        }
    }

    /// <summary>ズームアウトする（⊖⊕ ボタン。 前のレベルへ移動する）。</summary>
    /// <remarks>移動先がなければ何もしない（現在のズーム率を維持する）。</remarks>
    public void ZoomOut()
    {
        try
        {
            Apply(_session.ZoomOut());
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 公開ファサードとして内部の例外を集約して記録し、呼び出し側へ伝搬する（例外処理規約 §4）
            Logger.LogOperationError(ex, nameof(ZoomOut), prefix: _logPrefix);
            throw;
        }
    }

    /// <summary>Fit 表示（ビューポートに収まる自動倍率）へ戻す。</summary>
    /// <remarks>Fit へ移行する唯一の経路（<see cref="ZoomPercent"/> の setter は 0 を受け付けない）。</remarks>
    public void ZoomFit()
    {
        try
        {
            Apply(_session.ZoomFit());
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 公開ファサードとして内部の例外を集約して記録し、呼び出し側へ伝搬する（例外処理規約 §4）
            Logger.LogOperationError(ex, nameof(ZoomFit), prefix: _logPrefix);
            throw;
        }
    }

    /// <summary>画像の周囲（外側）へ影などを描く描画フックを取得または設定する。</summary>
    /// <value>描画フック。 null の場合は何も描かない（既定）。</value>
    /// <remarks>
    /// <b>同じ描画面へ描くための入口</b>である: 画像の外側へ別のコントロールを重ねると、画像の端の<br/>
    /// 画素（画像と背景の混色）の下地が背景になり、画像と影の間に白い線として見える（実測）。<br/>
    /// 本フックは<b>下地の塗りつぶし後・画像の描画前</b>に呼ばれるため、混色の下地を影にできる。<br/>
    /// 引数は画像の表示矩形（DIP）と DIP → 物理ピクセルの倍率。 拡大は適用しない<br/>
    /// （画素の格子に一致させるため。 画素への変換は描画計画が担う）。
    /// </remarks>
    public Action<IGraphicsContext, EsRect, double>? SurroundRenderer { get; set; }
    /// <summary>要求サイズを返す。</summary>
    /// <param name="availableSize">親から提示された利用可能サイズ（使用しない）。</param>
    /// <returns>常に <c>Size.Empty</c>（親の残余を埋める）。</returns>
    /// <remarks>ズームビューは親が割り当てた領域全体をビューポートとして使うため、自身の要求サイズを持たない。</remarks>
    protected override Size MeasureContent(Size availableSize) => Size.Empty;

    /// <summary>DPI の変更時に表示スケーリング係数を追従させる。</summary>
    /// <param name="oldDpi">変更前の DPI。</param>
    /// <param name="newDpi">変更後の DPI。</param>
    /// <remarks>モニター間の移動で DPI が変わっても物理ピクセル基準の見た目を保つ。</remarks>
    protected override void OnDpiChanged(uint oldDpi, uint newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        ClientToPixelScaling = DpiScaler.ToScaling(newDpi);
    }

    /// <summary>ビューポートのサイズ変更をセッションへ通知する。</summary>
    /// <param name="e">サイズ変更の情報。</param>
    /// <remarks>Fit 実効倍率・実効ズーム率はビューポートに依存するため、セッションがキャッシュを破棄して再通知する。</remarks>
    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        Apply(_session.SetViewport(CurrentViewport()));
    }

    /// <summary>左ボタン押下でパンまたはスクロールバーのドラッグを開始する。</summary>
    /// <param name="e">マウスの情報。</param>
    /// <remarks>
    /// スクロールバーのサム・トラック上ならドラッグを開始する（パンより優先する。 判断はコア）。<br/>
    /// それ以外は grab 方式のパンを開始する（掴んだ位置のコンテンツ座標をセッションが保存する）。
    /// </remarks>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);

        if (!e.LeftButton)
        {
            return;
        }

        BeginPan(e.GetPosition(this).ToEsPoint());
        e.Handled = true;
    }

    /// <summary>重ねた要素から転送されたドラッグのパンを開始する。</summary>
    /// <param name="position">ポインタ位置（このコントロールの座標）。</param>
    /// <remarks>注釈レイヤーがプレビュー領域の入力を受け取るため、パンの開始をここへ転送する。</remarks>
    public void BeginPan(EsPoint position)
        => Apply(_session.TryBeginScrollBarDrag(position)
            ? new ZoomFeedback { ShouldCapturePointer = true }
            : _session.Press(position));

    /// <summary>重ねた要素から転送されたドラッグ中のポインタ位置を反映する。</summary>
    /// <param name="position">ポインタ位置（このコントロールの座標）。</param>
    public void PanTo(EsPoint position)
    {
        var feedback = _session.IsDraggingScrollBar
            ? _session.UpdateScrollBarDrag(position)
            : _session.Move(position);
        if (feedback != default)
        {
            Apply(feedback);
        }
    }

    /// <summary>重ねた要素から転送されたドラッグのパンを終了する。</summary>
    public void EndPan()
    {
        var feedback = _session.IsDraggingScrollBar ? _session.ReleaseScrollBarDrag() : _session.Release();
        if (feedback != default)
        {
            Apply(feedback);
        }
    }

    /// <summary>ドラッグ中は掴んだ位置がポインタに追従するようパンする（スクロールバーのドラッグも処理する）。</summary>
    /// <param name="e">マウスの情報。</param>
    /// <remarks>ドラッグ中でない場合（単なる移動）は何もしない（セッションが空の効果を返す）。</remarks>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        var position = e.GetPosition(this).ToEsPoint();
        var feedback = _session.IsDraggingScrollBar
            ? _session.UpdateScrollBarDrag(position)
            : _session.Move(position);

        if (feedback != default)
        {
            Apply(feedback);
            e.Handled = true;
        }
    }

    /// <summary>ボタン解放でパンまたはスクロールバーのドラッグを終了する。</summary>
    /// <param name="e">マウスの情報。</param>
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);

        var feedback = _session.IsDraggingScrollBar ? _session.ReleaseScrollBarDrag() : _session.Release();
        if (feedback != default)
        {
            Apply(feedback);
            e.Handled = true;
        }
    }

    /// <summary>ホイールでパンまたはズームする。</summary>
    /// <param name="e">ホイールの情報。</param>
    /// <remarks>
    /// Ctrl+ホイールはポインタ位置をズーム中心としたズーム、それ以外はパン（Shift 併用で横パン）とする（判断はコア）。
    /// </remarks>
    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);

        var modifiers = ZoomWheelModifiers.None
            | (e.ControlKey ? ZoomWheelModifiers.Control : ZoomWheelModifiers.None)
            | (e.ShiftKey ? ZoomWheelModifiers.Shift : ZoomWheelModifiers.None);
        var intent = ZoomWheelIntent.Resolve(modifiers, e.Delta.Y);
        if (intent.Action == ZoomWheelAction.Zoom)
        {
            ZoomByWheel(intent.Direction, e.GetPosition(this).ToEsPoint());
        }
        else
        {
            PanByWheel(new EsVector(e.Delta.X, e.Delta.Y), intent.PanAxis);
        }

        e.Handled = true;
    }

    /// <summary>ズーム率の変更をホストへ通知する。</summary>
    /// <param name="state">通知時点のズーム状態。</param>
    private void RaiseZoomChanged(ZoomState state)
    {
        if (ZoomChanged is { } handler)
        {
            handler(this, new ZoomChangedEventArgs(state));
        }
    }

    /// <summary>ビューポートの変化をホストへ通知する。</summary>
    private void RaiseViewportChanged()
    {
        if (ViewportChanged is { } handler)
        {
            handler(this, EventArgs.Empty);
        }
    }
    /// <summary>セッションの通知を自 UI の公開イベントへ転送する。</summary>
    /// <param name="notice">通知（種別と通知時点の値）。</param>
    /// <remarks>判断を含まない種別 → イベントの対応表とする（通知値はコアが確定済み）。</remarks>
    private void OnSessionNotified(ZoomNotice notice)
    {
        switch (notice.Kind)
        {
            case ZoomNoticeKind.ZoomChanged:
                RaiseZoomChanged(notice.State);
                break;
            case ZoomNoticeKind.ViewportChanged:
                RaiseViewportChanged();
                break;
        }
    }

    /// <summary>画像が変更されたときにセッションへ通知する。</summary>
    private void OnSourceChanged() => Apply(_session.SetSource(SourceSize));

    /// <summary>中央寄せの変更をセッションへ通知する。</summary>
    private void OnCenterAlignChanged() => Apply(_session.SetCenterAlign(
        IsCenterAlign ? ZoomAlignment.Center : ZoomAlignment.Start));

    /// <summary>元画像のサイズ（コンテンツ座標）を取得する。</summary>
    /// <returns>元画像のサイズ。 画像未設定時は default。</returns>
    /// <remarks><c>EsReadOnlyBitmap.Size</c> は <c>System.Drawing.Size</c> のため、コア幾何型へ変換する。</remarks>
    private EsSize SourceSize
    {
        get
        {
            if (Source is not { } source)
            {
                return default;
            }

            var size = source.Size;
            return new EsSize(size.Width, size.Height);
        }
    }

    /// <summary>ビューポートのサイズ（DIP）を取得する。</summary>
    /// <returns>ビューポートのサイズ。 未レイアウト時は default。</returns>
    private EsSize CurrentViewport()
    {
        var bounds = Bounds;
        return bounds.Width > 0 && bounds.Height > 0 ? new EsSize(bounds.Width, bounds.Height) : default;
    }

    /// <summary>セッションが返した効果を適用する。</summary>
    /// <param name="feedback">セッションが返した効果（再描画・ポインタキャプチャ）。</param>
    /// <remarks>適用順（再描画 → キャプチャ／解放）は効果の型が単一所有する（UI 層で判断しない）。</remarks>
    private void Apply(ZoomFeedback feedback)
    {
        feedback.ApplyVisual(InvalidateVisual);
        feedback.ApplyPointer(() => CaptureMouse(true), () => CaptureMouse(false));
    }

    /// <summary>マウスキャプチャを取得または解放する。</summary>
    /// <param name="capture">true = 取得 / false = 解放。</param>
    /// <remarks>
    /// ドラッグ中にポインタがコントロール外へ出てもイベントを受け取れるようにする。<br/>
    /// ウィンドウを特定できない場合（未表示）は何もしない（パンはコントロール内でのみ成立する）。
    /// </remarks>
    private void CaptureMouse(bool capture)
    {
        if (FindVisualRoot() is not Window window)
        {
            return;
        }

        if (capture)
        {
            window.CaptureMouse(this);
        }
        else
        {
            window.ReleaseMouseCapture();
        }
    }

    /// <summary>画像・スクロールバーを描画する。</summary>
    /// <param name="context">描画先のコンテキスト（DIP 座標で描画する）。</param>
    /// <remarks>
    /// 描画順（下地 → 周囲 → 画像 → スクロールバー）は本メソッドが単一所有し、各描画内容はコアの値に従う。<br/>
    /// <b>座標はすべて DIP である</b>: 描画先が DPI の換算を行うため、本メソッドは倍率を掛けない
    /// （掛けると二重に拡大され、画像が領域からはみ出す）。 倍率は周囲（影）の描画フックへ渡すだけである。
    /// </remarks>
    protected override void OnRender(IGraphicsContext context)
    {
        var appearance = _session.Appearance;


        // 描画コンテキストはウィンドウ絶対座標である（要素の左上は (0, 0) ではない）。
        // 以降の計算を自領域の座標で行えるよう、自領域の左上へ原点を移す（兄弟の描画へ漏らさない）。
        context.Save();
        context.Translate(Bounds.X, Bounds.Y);
        try
        {
            // 画像が無い部分は下地色の単色（市松模様は描かない）。
            // 描画面全体を消す Clear は使わない（ウィンドウの他の要素まで消える。 自領域だけを塗る）
            context.FillRectangle(
                new Rect(0, 0, RenderSize.Width, RenderSize.Height), appearance.BackgroundColor.ToMewUIColor());

            var scaling = DpiScaler.NormalizeScaling(context.DpiScale);

            // 画像の外側（影など）を先に描く（画像の端の混色の下地を影にする。 拡大は適用しない）
            if (SurroundRenderer is { } surround)
            {
                surround(context, _session.ImageRect, scaling);
            }

            // 描画コンテキストは DIP 座標である（DPI の換算はコンテキストが行う）。
            // ここで DpiScale を掛けると二重に拡大され、画像が領域からはみ出して位置もずれる
            _imageRenderer.Render(context, Source, DisplaySource, _session);
            DrawScrollBars(context, appearance);
        }
        finally
        {
            context.Restore();
        }
    }

    /// <summary>オーバーレイスクロールバーを描画する。</summary>
    /// <param name="context">描画先のコンテキスト（DIP 座標で描画できる状態であること）。</param>
    /// <param name="appearance">外観（スクロールバーの太さ・余白・色）。</param>
    /// <remarks>
    /// スクロール不要な軸（画像がビューポートに収まる軸）には描画しない（セッションが null を返す）。<br/>
    /// トラックの表示可否はコア（<see cref="ZoomViewAppearance.HasScrollBarTrack"/>）が単一所有する。
    /// </remarks>
    private void DrawScrollBars(IGraphicsContext context, ZoomViewAppearance appearance)
    {
        var (horizontal, vertical) = _session.CurrentScrollBars();
        if (horizontal is null && vertical is null)
        {
            return;
        }

        var trackColor = appearance.ScrollBarTrackColor.ToMewUIColor();
        var thumbColor = appearance.ScrollBarColor.ToMewUIColor();
        var borderColor = appearance.ScrollBarBorderColor.ToMewUIColor();
        var drawTrack = appearance.HasScrollBarTrack;
        var hasBorder = appearance.HasScrollBarBorder;

        DrawScrollBar(context, horizontal, trackColor, thumbColor, borderColor, hasBorder, drawTrack, appearance.ScrollBarBorderThickness);
        DrawScrollBar(context, vertical, trackColor, thumbColor, borderColor, hasBorder, drawTrack, appearance.ScrollBarBorderThickness);
    }

    /// <summary>スクロールバー 1 本を描画する。</summary>
    /// <param name="context">描画先のコンテキスト。</param>
    /// <param name="bar">描画するスクロールバー。 null の場合は何もしない。</param>
    /// <param name="trackColor">トラックの色。</param>
    /// <param name="thumbColor">サムの色。</param>
    /// <param name="borderColor">枠の色（描かない場合も渡す）。</param>
    /// <param name="hasBorder">枠を描くかどうか（<see cref="ZoomViewAppearance.HasScrollBarBorder"/> の値）。</param>
    /// <param name="drawTrack">トラックを描くかどうか（<see cref="ZoomViewAppearance.HasScrollBarTrack"/> の値）。</param>
    /// <param name="borderThickness">枠の太さ（DIP）。 枠を描かない場合も渡す。</param>
    /// <remarks>トラック → 枠 → サムの順に描く（枠はトラックの縁、サムはトラックの上に載る）。</remarks>
    private static void DrawScrollBar(
        IGraphicsContext context,
        ZoomScrollBar? bar,
        Color trackColor,
        Color thumbColor,
        Color borderColor,
        bool hasBorder,
        bool drawTrack,
        double borderThickness)
    {
        if (bar is not { } value)
        {
            return;
        }

        if (drawTrack)
        {
            context.FillRectangle(value.Track.ToMewUIRect(), trackColor);
        }

        if (hasBorder)
        {
            foreach (var rect in value.ResolveBorderRects(borderThickness))
            {
                context.FillRectangle(rect.ToMewUIRect(), borderColor);
            }
        }

        context.FillRectangle(value.Thumb.ToMewUIRect(), thumbColor);
    }
}