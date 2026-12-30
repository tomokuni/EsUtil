using DrawingColor = System.Drawing.Color;
using EsUtil.Platform.Core.Coord;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core;
using EsUtil.Feature.ZoomView.WinUI3.Logging;
using EsUtil.Platform.WinUI3;
using EsUtil.Platform.WinUI3.Drawing;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.System;
namespace EsUtil.Feature.ZoomView.WinUI3;

/// <summary>ズーム・パン可能な画像表示コントロール（WinUI 3 実装）。</summary>
/// <remarks>
/// <b>UI 層の責務は 3 つだけ</b>である（判断・値・計算はコアの <see cref="ZoomViewCore"/> が単一所有する）。<br/>
/// 1. <b>入力ブリッジ</b>: ポインターとホイールのイベントをコア型へ変換してセッションへ渡し、返された効果（再描画・ポインター キャプチャ）を適用する。<br/>
/// 2. <b>表示の反映</b>: セッションの値（画像表示矩形・スクロールバー・外観）を Composition と XAML の要素へ写す（外観値・判断を持たない）。<br/>
/// 3. <b>ホスト結線</b>: プロパティ・DPI 追従・ポインター キャプチャ・レイアウト。<br/>
/// <br/>
/// <b>プロパティは CLR プロパティである</b>: WinUI 3 の依存関係プロパティは WinRT へ投影できる型だけを受け付けるため、<br/>
/// コアと描画層の型（<see cref="EsReadOnlyBitmap"/> / <see cref="ZoomViewAppearance"/>）は登録できない。<br/>
/// したがって本コントロールは CLR プロパティで公開し、ホストはコードビハインドから設定する（XAML のバインディング対象にはしない）。<br/>
/// <br/>
/// <b>描画ライブラリを持たない</b>: 画像は <see cref="CompositionImageView"/>（Composition のサーフェス）へ、<br/>
/// スクロールバーは <see cref="RectShapeLayer"/>（XAML の矩形）へ写す。 拡大・縮小とクリップは GPU が行うため、<br/>
/// 画素処理のコードを持たない（Skia のキャンバスは使わない）。<br/>
/// 見た目（スクロールバーの太さ・余白・下地色）は <see cref="ZoomViewAppearance"/> が単一所有し、ホストが設定する。
/// </remarks>
public sealed partial class ZoomViewControl : Grid
{
    /// <summary>マウス ホイール 1 ノッチあたりの回転量（WinUI 3 は 120 単位で報告する）。</summary>
    /// <remarks>コアの回転量の単位（1 ノッチ = 1.0）へ換算するために使う。</remarks>
    private const double WheelDeltaPerNotch = 120.0;

    /// <summary>ヒットテストを成立させるための透明ブラシ（共有する）。</summary>
    private static readonly SolidColorBrush s_hitTestBrush = new(Microsoft.UI.Colors.Transparent);

    /// <summary>ズームの状態・判断・計算を単一所有するセッション。</summary>
    private readonly ZoomViewCore _session;

    /// <summary>拡大元の画像（<see cref="Source"/> の保持値）。</summary>
    private EsReadOnlyBitmap? _source;

    /// <summary>ホストが表示に使う画像の射影（<see cref="DisplaySource"/> の保持値）。</summary>
    private WriteableBitmap? _displaySource;

    /// <summary>画像の中央寄せ（<see cref="IsCenterAlign"/> の保持値）。</summary>
    private bool _centerAlign = true;

    /// <summary>表示 DIP → 物理ピクセルのスケーリング係数（<see cref="ClientToPixelScaling"/> の保持値）。</summary>
    private double _clientToPixelScaling = DpiScaler.StandardScaling;

    /// <summary>ログの接頭辞（未設定は null。 既定値は定義クラスが持つ）。</summary>
    private string? _logPrefix;

    /// <summary>ドラッグの追跡に使うポインター（未押下時は null）。</summary>
    private Pointer? _pressedPointer;

    /// <summary>画像を表示する面（Composition のサーフェス）。</summary>
    private readonly CompositionImageView _image;

    /// <summary>スクロールバーを表す図形の層（XAML の矩形）。</summary>
    private readonly RectShapeLayer _shapes = new() { IsHitTestVisible = false };

    /// <summary>スクロールバーの描画内容（毎回の更新で詰め直して使い回す）。</summary>
    private readonly DrawList _drawList = new();

    /// <summary>最後に画像ビューへ渡した画像（同じ画像を渡し直さないための保持値）。</summary>
    private EsReadOnlyBitmap? _appliedSource;

    /// <summary>最後に画像ビューへ渡した表示用射影（同じ射影を渡し直さないための保持値）。</summary>
    private WriteableBitmap? _appliedDisplaySource;

    /// <summary>最後に下地へ設定した色（同じ色でブラシを作り直さないための保持値）。</summary>
    private DrawingColor? _appliedBackground;

    /// <summary>ズームビューコントロールを既定の設定で初期化する。</summary>
    public ZoomViewControl() : this(ZoomOptions.Default) { }

    /// <summary>ズームビューコントロールを指定の設定で初期化する。</summary>
    /// <param name="config">ズーム遷移の設定。 null の場合は既定値。</param>
    /// <remarks>
    /// 画像は静止画として扱い、ズーム・パンの変更時のみ表示を更新する。<br/>
    /// セッションの通知（ズーム状態・ビューポートの変化）を購読し、自 UI の公開イベントへ転送する。<br/>
    /// 透明のブラシを背景に設定してヒットテストを成立させる（背景を持たない要素はポインター イベントを受け取れない）。<br/>
    /// 子要素の順序は「画像 → スクロールバー」であり、後から加えた要素が前面に合成される。
    /// </remarks>
    public ZoomViewControl(ZoomOptions? config)
    {
        _session = new ZoomViewCore(config);
        _session.Subscribe(OnSessionNotified);

        _image = new CompositionImageView { IsHitTestVisible = false };
        Children.Add(_image);
        Children.Add(_shapes);

        Background = s_hitTestBrush;
        SizeChanged += OnViewSizeChanged;
        Loaded += OnLoaded;
    }

    /// <summary>ズームの状態・判断・計算を単一所有するセッションを取得する（テスト用アクセサ）。</summary>
    /// <value>セッション。 ホストは本プロパティを使わず、コントロールの公開 API を使用する。</value>
    internal ZoomViewCore Session => _session;

    /// <summary>ズーム遷移の設定を適用する（複合コントロールから設定を分配するための内部入口）。</summary>
    /// <param name="config">新しいズーム遷移の設定。</param>
    /// <remarks>設定は生成時に渡す。 複合コントロールの設定変更からも反映できるよう内部入口だけを持つ。</remarks>
    internal void ApplyConfig(ZoomOptions config) => Apply(_session.ApplyConfig(config));

    /// <summary>画像の周囲へ付ける影を設定する。</summary>
    /// <param name="blurRadius">ぼかしの半径（DIP）。</param>
    /// <param name="argb">影の色（<c>0xAARRGGBB</c>）。</param>
    /// <remarks>
    /// Composition の <c>DropShadow</c> を使うため、画像の輪郭へ実際のぼかしが付く<br/>
    /// （要素を増やさず、画像の端の混色と影の間に線が出ない）。
    /// </remarks>
    public void SetShadow(double blurRadius, uint argb) => _image.SetShadow(blurRadius, argb);

    /// <summary>画像の周囲の影を外す。</summary>
    public void ClearShadow() => _image.ClearShadow();

    /// <summary>ズーム率が変更されたときに発火する（実効ズーム率・Fit 状態・ズーム可否を通知する）。</summary>
    public event EventHandler<ZoomChangedEventArgs>? ZoomChanged;

    /// <summary>ビューポート（パン・ズーム・表示サイズ）が変化したときに発火する。</summary>
    /// <remarks>
    /// ホストが重ねたオーバーレイ（選択枠・ルーペ等）を追従させるために使用する。<br/>
    /// ズーム率の変更・パン・ビューポートのサイズ変更で発火する。
    /// </remarks>
    public event EventHandler? ViewportChanged;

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

    /// <summary>表示する画像（ズーム対象）を取得または設定する。</summary>
    /// <value>ズーム対象の画像。 null の場合は何も表示しない。 設定すると Fit 表示へリセットする。</value>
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
            Apply(_session.SetSource(SourceSize));
        }
    }

    /// <summary>表示用の射影を取得または設定する（省略可能）。</summary>
    /// <value>拡大元と寸法が一致するときだけ使われる表示用の射影。</value>
    /// <remarks>一致しない場合と未設定の場合は拡大元の画素から描く。</remarks>
    public WriteableBitmap? DisplaySource
    {
        get => _displaySource;
        set
        {
            if (ReferenceEquals(_displaySource, value))
            {
                return;
            }

            _displaySource = value;
            Refresh();
        }
    }

    /// <summary>画像の中央寄せ / 左上寄せを取得または設定する（画像がビューポートより小さい軸にのみ作用する）。</summary>
    /// <value>true の場合は中央寄せ、false の場合は左上寄せ。</value>
    public bool IsCenterAlign
    {
        get => _centerAlign;
        set
        {
            if (_centerAlign == value)
            {
                return;
            }

            _centerAlign = value;
            Apply(_session.SetCenterAlign(value ? ZoomAlignment.Center : ZoomAlignment.Start));
        }
    }

    /// <summary>表示 DIP を物理ピクセルへ変換するスケーリング係数を取得または設定する。</summary>
    /// <value>スケーリング係数。 DPI 変更時に自動更新される。</value>
    public double ClientToPixelScaling
    {
        get => _clientToPixelScaling;
        set
        {
            if (_clientToPixelScaling == value)
            {
                return;
            }

            _clientToPixelScaling = value;
            Refresh();
        }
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

    /// <summary>要求サイズを返す（親の残余を埋める）。</summary>
    /// <param name="availableSize">親から提示された利用可能サイズ（使用しない）。</param>
    /// <returns>常に 0 サイズ（親の残余を埋める）。</returns>
    /// <remarks>ズームビューは親が割り当てた領域全体をビューポートとして使うため、自身の要求サイズを持たない。</remarks>
    protected override Windows.Foundation.Size MeasureOverride(Windows.Foundation.Size availableSize)
        => default;

    /// <summary>左ボタン押下でパンまたはスクロールバーのドラッグを開始する。</summary>
    /// <param name="sender">イベントの送信元（本コントロール）。</param>
    /// <param name="e">ポインターの情報。</param>
    /// <remarks>
    /// スクロールバーのサム・トラック上ならドラッグを開始する（パンより優先する。 判断はコア）。<br/>
    /// それ以外は grab 方式のパンを開始する（掴んだ位置のコンテンツ座標をセッションが保存する）。
    /// </remarks>
    private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(this);
        if (!point.Properties.IsLeftButtonPressed)
        {
            return;
        }

        _pressedPointer = e.Pointer;

        var position = point.Position.ToEsPoint();
        Apply(_session.TryBeginScrollBarDrag(position)
            ? new ZoomFeedback { ShouldCapturePointer = true }
            : _session.Press(position));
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

    /// <summary>ドラッグ中は掴んだ位置がポインターに追従するようパンする（スクロールバーのドラッグも処理する）。</summary>
    /// <param name="sender">イベントの送信元（本コントロール）。</param>
    /// <param name="e">ポインターの情報。</param>
    /// <remarks>ドラッグ中でない場合（単なる移動）は何もしない（セッションが空の効果を返す）。</remarks>
    private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        var position = e.GetCurrentPoint(this).Position.ToEsPoint();
        var feedback = _session.IsDraggingScrollBar
            ? _session.UpdateScrollBarDrag(position)
            : _session.Move(position);

        if (feedback != default)
        {
            Apply(feedback);
            e.Handled = true;
        }
    }

    /// <summary>左ボタン解放でパンまたはスクロールバーのドラッグを終了する。</summary>
    /// <param name="sender">イベントの送信元（本コントロール）。</param>
    /// <param name="e">ポインターの情報。</param>
    private void OnPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        _pressedPointer = null;

        var feedback = _session.IsDraggingScrollBar ? _session.ReleaseScrollBarDrag() : _session.Release();
        if (feedback != default)
        {
            Apply(feedback);
            e.Handled = true;
        }
    }

    /// <summary>ポインターのキャプチャが失われたときにドラッグを終了する。</summary>
    /// <param name="sender">イベントの送信元（本コントロール）。</param>
    /// <param name="e">ポインターの情報。</param>
    /// <remarks>
    /// ウィンドウが非アクティブ化した場合などに解放が届かないため、キャプチャの喪失でも終了させる<br/>
    /// （ドラッグ中の状態が残ると、次の移動で表示が動き続ける）。
    /// </remarks>
    private void OnPointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        _pressedPointer = null;
        Apply(_session.IsDraggingScrollBar ? _session.ReleaseScrollBarDrag() : _session.Release());
    }

    /// <summary>ホイールでパンまたはズームする。</summary>
    /// <param name="sender">イベントの送信元（本コントロール）。</param>
    /// <param name="e">ポインターの情報（ホイールの回転量を含む）。</param>
    /// <remarks>
    /// Ctrl+ホイールはポインタ位置をズーム中心としたズーム、それ以外はパン（Shift 併用で横パン）とする（判断はコア）。<br/>
    /// WinUI 3 は回転量を 120 単位で報告するため、コアの単位（1 ノッチ = 1.0）へ換算する。
    /// </remarks>
    private void OnPointerWheelChanged(object sender, PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(this);
        var delta = point.Properties.MouseWheelDelta / WheelDeltaPerNotch;
        var isHorizontal = point.Properties.IsHorizontalMouseWheel;
        var modifiers = e.KeyModifiers;

        var intentModifiers = ZoomWheelModifiers.None
            | ((modifiers & VirtualKeyModifiers.Control) != 0 ? ZoomWheelModifiers.Control : ZoomWheelModifiers.None)
            | ((modifiers & VirtualKeyModifiers.Shift) != 0 ? ZoomWheelModifiers.Shift : ZoomWheelModifiers.None);
        var intent = ZoomWheelIntent.Resolve(intentModifiers, delta);
        if (intent.Action == ZoomWheelAction.Zoom)
        {
            ZoomByWheel(intent.Direction, point.Position.ToEsPoint());
        }
        else if (isHorizontal)
        {
            PanByWheel(new EsVector(delta, 0), intent.PanAxis);
        }
        else
        {
            PanByWheel(new EsVector(0, delta), intent.PanAxis);
        }

        e.Handled = true;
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

    /// <summary>ズーム率変更イベントを発火する。</summary>
    /// <param name="state">通知時点のズーム状態。</param>
    /// <remarks>購読の有無を先に判定してから発火する（<c>?.Invoke</c> をインラインで書かない）。</remarks>
    private void RaiseZoomChanged(ZoomState state)
    {
        if (ZoomChanged is { } handler)
        {
            handler(this, new ZoomChangedEventArgs(state));
        }
    }

    /// <summary>ビューポート変更イベントを発火する。</summary>
    private void RaiseViewportChanged()
    {
        if (ViewportChanged is { } handler)
        {
            handler(this, EventArgs.Empty);
        }
    }

    /// <summary>コントロールの読み込み時に透明の背景と入力の配線を確立する。</summary>
    /// <param name="sender">イベントの送信元（本コントロール）。</param>
    /// <param name="e">イベント引数。</param>
    /// <remarks>
    /// 背景を持たない要素はポインター ヒットテストの対象にならないため、読み込みのたびに背景を戻す<br/>
    /// （背景が無い要素はポインター ヒットテストの対象にならず、パン・ズームの入力を受け取れない）。<br/>
    /// 入力の配線は解除してから登録する（再読み込みによる二重購読を防ぐ）。
    /// </remarks>
    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Background ??= s_hitTestBrush;

        PointerPressed -= OnPointerPressed;
        PointerPressed += OnPointerPressed;
        PointerMoved -= OnPointerMoved;
        PointerMoved += OnPointerMoved;
        PointerReleased -= OnPointerReleased;
        PointerReleased += OnPointerReleased;
        PointerCaptureLost -= OnPointerCaptureLost;
        PointerCaptureLost += OnPointerCaptureLost;
        PointerWheelChanged -= OnPointerWheelChanged;
        PointerWheelChanged += OnPointerWheelChanged;

        Refresh();
    }

    /// <summary>ビューポートのサイズ変更をセッションへ通知する。</summary>
    /// <param name="sender">イベントの送信元（本コントロール）。</param>
    /// <param name="e">サイズ変更の情報。</param>
    /// <remarks>Fit 実効倍率・実効ズーム率はビューポートに依存するため、セッションがキャッシュを破棄して再通知する。</remarks>
    private void OnViewSizeChanged(object sender, SizeChangedEventArgs e)
        => Apply(_session.SetViewport(CurrentViewport()));

    /// <summary>元画像のサイズ（コンテンツ座標）を取得する。</summary>
    /// <returns>元画像のサイズ。 画像未設定時は default。</returns>
    /// <remarks><c>EsReadOnlyBitmap.Size</c> は <c>System.Drawing.Size</c> のため、コア幾何型へ変換する。</remarks>
    private EsSize SourceSize
    {
        get
        {
            if (_source is not { } source)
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
        var width = ActualWidth;
        var height = ActualHeight;
        return width > 0 && height > 0 ? new EsSize(width, height) : default;
    }

    /// <summary>セッションが返した効果を適用する。</summary>
    /// <param name="feedback">セッションが返した効果（再描画・ポインター キャプチャ）。</param>
    /// <remarks>適用順（再描画 → キャプチャ／解放）は効果の型が単一所有する（UI 層で判断しない）。</remarks>
    private void Apply(ZoomFeedback feedback)
    {
        feedback.ApplyVisual(Refresh);
        feedback.ApplyPointer(BeginPointerCapture, EndPointerCapture);
    }

    /// <summary>ポインターをキャプチャする（ドラッグ中の追跡）。</summary>
    /// <remarks>
    /// 押下で保持したポインターを捕捉する（コントロール外へ出てもイベントを受け取れるようにする）。<br/>
    /// 押下を伴わない要求（未押下）では何もしない。
    /// </remarks>
    private void BeginPointerCapture()
    {
        if (_pressedPointer is not { } pointer)
        {
            return;
        }

        CapturePointer(pointer);
    }

    /// <summary>ポインターのキャプチャを解放する。</summary>
    private void EndPointerCapture()
    {
        if (_pressedPointer is not { } pointer)
        {
            return;
        }

        ReleasePointerCapture(pointer);
        _pressedPointer = null;
    }

    /// <summary>画像とスクロールバーの表示をセッションの値へ合わせる。</summary>
    /// <remarks>
    /// <b>画像は差し替わったときだけ渡す</b>: セッションは画像の差し替えを通知しないため、保持値で判定する。<br/>
    /// 表示の順序（下地 → 画像 → スクロールバー）は子要素の順序と背景が単一所有する。
    /// </remarks>
    private void Refresh()
    {
        var appearance = _session.Appearance;
        ApplyBackground(appearance.BackgroundColor);

        if (!ReferenceEquals(_appliedSource, _source)
            || !ReferenceEquals(_appliedDisplaySource, _displaySource))
        {
            _appliedSource = _source;
            _appliedDisplaySource = _displaySource;
            _image.Source = _source;
            _image.DisplaySource = _displaySource;
        }

        var area = _session.ImageRect;
        _image.SetBounds(new Windows.Foundation.Rect(area.X, area.Y, area.Width, area.Height));

        _drawList.Clear();
        AddScrollBars(appearance);
        _shapes.Apply(_drawList);
    }

    /// <summary>下地の色を反映する。</summary>
    /// <param name="color">下地の色。</param>
    private void ApplyBackground(DrawingColor color)
    {
        if (_appliedBackground == color)
        {
            return;
        }

        _appliedBackground = color;
        Background = SolidColorBrushCache.GetOrCreate(color);
    }

    /// <summary>オーバーレイ スクロールバーを描画リストへ追加する。</summary>
    /// <param name="appearance">外観（スクロールバーの太さ・余白・色）。</param>
    /// <remarks>
    /// 矩形の計算はコアが単一所有し、描画順と色は <see cref="ZoomScrollBarShapes"/> が単一所有する<br/>
    /// （本メソッドは両者を結ぶだけである）。
    /// </remarks>
    private void AddScrollBars(ZoomViewAppearance appearance)
        => ZoomScrollBarShapes.AddScrollBars(_drawList, _session.CurrentScrollBars(), appearance);
}