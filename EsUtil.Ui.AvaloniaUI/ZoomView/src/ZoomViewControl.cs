using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core;
using EsUtil.Ui.AvaloniaUI.ZoomView.Logging;
using EsUtil.Ui.AvaloniaUI.Interop;
using Microsoft.Extensions.Logging;

namespace EsUtil.Ui.AvaloniaUI.ZoomView;

/// <summary>ズーム・パン可能な画像表示コントロール（Avalonia 実装。 自己完結型の複合コントロール）。</summary>
/// <remarks>
/// <b>UI 層の責務は 3 つだけ</b>である（判断・値・計算はコアの <see cref="ZoomViewSession"/> が単一所有する）。<br/>
/// 1. <b>入力ブリッジ</b>: ポインター・ホイールのイベントをコア型へ変換してセッションへ渡す（判定と効果は内部ビューポートが担う）。<br/>
/// 2. <b>描画</b>: 内部ビューポートがセッションの値を <see cref="Image"/> と標準 <c>ScrollBar</c> へ写す。<br/>
/// 3. <b>ホスト結線</b>: 内部ビューポートの生成と公開 API への委譲・通知の転送。<br/>
/// <br/>
/// <b>公開 API</b> はセッションへの委譲であり、内部ビューポート（<see cref="ZoomableView"/>）へホストが到達する必要はない。<br/>
/// ズーム率の遷移・Fit 表示・可否・パンの換算・座標変換はコアが確定する。<br/>
/// 本コントロールは特定のコントロールに依存せず、<see cref="ZoomChanged"/> で実効ズーム率・Fit 状態・可否を通知する<br/>
/// （表示文字列の生成はホストの責務）。
/// </remarks>
public sealed class ZoomViewControl : Panel
{
    /// <summary>パン・ズーム表示を担う内部ビューポート（本コントロールが生成・保持する）。</summary>
    private readonly ZoomableView _zoomableView;

    /// <summary>既定の設定でズームビューコントロールを初期化する。</summary>
    /// <remarks>ズーム遷移の設定は <see cref="ZoomOptions.Default"/> を使用する。 カスタマイズは <see cref="ZoomViewControl(ZoomOptions)"/> を使用する。</remarks>
    public ZoomViewControl() : this(ZoomOptions.Default) { }

    /// <summary>指定の設定でズームビューコントロールを初期化する。</summary>
    /// <param name="config">ズーム遷移の設定（ズーム範囲・倍率・レベル集合）。</param>
    /// <remarks>
    /// 内部ビューポートを子として追加し、セッションの通知（ズーム状態・ビューポートの変化）を購読して自 UI の公開イベントへ転送する。<br/>
    /// ホストは内部ビューポートの配線を行う必要がない。
    /// </remarks>
    public ZoomViewControl(ZoomOptions config)
    {
        _zoomableView = new ZoomableView();
        _zoomableView.Session.ApplyConfig(config);
        Children.Add(_zoomableView);
        _zoomableView.Session.Subscribe(OnSessionNotified);
    }

    /// <summary>内部ロガー（横断的関心事）を取得または設定する。</summary>
    /// <value>ロガー。 null を設定した場合は出力なしとして扱う。</value>
    /// <remarks>null の吸収（<c>?? NullLogger.Instance</c>）は呼び出し側で行う（規則は .github/ログ規約.md が所有する）。</remarks>
    public ILogger Logger
    {
        get => Session.Logger;
        set => Session.Logger = value;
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
            ZoomViewLogMessage.Prefix = string.IsNullOrWhiteSpace(value) ? ZoomViewLogMessage.DefaultPrefix : value;
            Session.LogPrefix = value;
        }
    }

    /// <summary>ログの接頭辞（未設定は null。 既定値は定義クラスが持つ）。</summary>
    private string? _logPrefix;

    /// <summary>ズーム率が変更されたときに発火する（実効ズーム率・Fit 状態・ズーム可否を通知する）。</summary>
    /// <remarks>
    /// ホスト側は本イベントを購読し、スライダ・⊖⊕ ボタンの Enable/Disable・表示テキスト等の任意の UI へ反映できる<br/>
    /// （本コントロールは特定コントロールに依存しない）。 通知値はコアが確定済みである。
    /// </remarks>
    public event EventHandler<ZoomChangedEventArgs>? ZoomChanged;

    /// <summary>ビューポート（パン・ズーム・表示状態）が変化したときに発火する（オーバーレイ追従用）。</summary>
    /// <remarks>
    /// パン・ズーム・スクロールバー・画像配置の変更後に発火し、<br/>
    /// 画像プレビュー上のオーバーレイ（Crop の暗転マスク・選択枠・ルーペ等）の追従に使用する。
    /// </remarks>
    public event EventHandler? ViewportChanged;

    /// <summary>表示する画像（ズーム対象）を取得または設定する。</summary>
    /// <value>ズーム対象の画像。 null の場合は何も表示しない。 設定すると Fit 表示へリセットする。</value>
    public IImage? Source
    {
        get => _zoomableView.Source;
        set => _zoomableView.Source = value;
    }

    /// <summary>外観（スクロールバーの色）を取得または設定する。</summary>
    /// <value>外観の単一値。 既定は <see cref="ZoomViewAppearance.Default"/>。</value>
    /// <remarks>
    /// 画像が無い部分は本コントロールの背景（テーマのブラシ）の単色になる（市松模様は描かない）。<br/>
    /// 変更すると再描画される。
    /// </remarks>
    public ZoomViewAppearance Appearance
    {
        get => Session.Appearance;
        set
        {
            _zoomableView.ApplyFeedback(Session.SetAppearance(value));
        }
    }

    /// <summary>画像の中央寄せ / 左上寄せを取得または設定する（画像がビューポートより小さい軸にのみ作用する）。</summary>
    /// <value>true の場合は中央寄せ、false の場合は左上寄せ。</value>
    public bool IsCenterAlign
    {
        get => Session.IsCenterAlign;
        set => _zoomableView.ApplyFeedback(Session.SetCenterAlign(value));
    }

    /// <summary>現在の実効ズーム率（%）を取得または設定する。</summary>
    /// <value>Fit 中は実効倍率（ビューポートと元画像サイズから算出）、固定倍率中はズーム率。 0 にはならない。</value>
    /// <remarks>
    /// <b>setter</b> は 0 より大きい値のみ受け付ける（Fit へは <see cref="ZoomFit"/> を使用する）。<br/>
    /// 設定値は <see cref="ZoomOptions"/> の範囲へクランプされ、ズーム中心を維持したまま倍率を変更する。
    /// </remarks>
    public double ZoomPercent
    {
        get => Session.ZoomPercent;
        set => _zoomableView.ApplyFeedback(Session.SetFixedZoom(value));
    }

    /// <summary>現在 Fit 表示中かどうかを取得する。</summary>
    /// <value>Fit 表示中なら true。</value>
    /// <remarks>
    /// 内部ズーム率が 0（Fit）かどうかを意味的に判定する。<br/>
    /// <see cref="ZoomPercent"/> は実効ズーム率のため 0 にならない（Fit 判定は本プロパティを使用する）。
    /// </remarks>
    public bool IsFit => Session.IsFit;

    /// <summary>現在のズーム状態でズームインが可能かどうかを取得する。</summary>
    /// <value>ズームイン可能なら true。 画像未設定時は false。</value>
    /// <remarks>イベント（<see cref="ZoomChanged"/>）を待たずに初期表示時のボタン状態を設定したい場合に参照する。</remarks>
    public bool CanZoomIn => Session.CanZoomIn;

    /// <summary>現在のズーム状態でズームアウトが可能かどうかを取得する。</summary>
    /// <value>ズームアウト可能なら true。 画像未設定時は false。</value>
    /// <remarks>イベント（<see cref="ZoomChanged"/>）を待たずに初期表示時のボタン状態を設定したい場合に参照する。</remarks>
    public bool CanZoomOut => Session.CanZoomOut;

    /// <summary>ズームインする（⊖⊕ ボタン。 設定されたレベル集合の次のレベルへ移動する）。</summary>
    /// <remarks>移動先がなければ何もしない（現在のズーム率を維持する）。 Fit は遷移に含めない。</remarks>
    public void ZoomIn()
    {
        try
        {
            _zoomableView.ApplyFeedback(Session.ZoomIn());
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 公開ファサードとして内部の例外を集約して記録し、呼び出し側へ伝搬する（例外処理規約 §4）
            Logger.LogOperationError(ex, nameof(ZoomIn));
            throw;
        }
    }

    /// <summary>ズームアウトする（⊖⊕ ボタン。 設定されたレベル集合の前のレベルへ移動する）。</summary>
    /// <remarks>移動先がなければ何もしない（現在のズーム率を維持する）。</remarks>
    public void ZoomOut()
    {
        try
        {
            _zoomableView.ApplyFeedback(Session.ZoomOut());
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 公開ファサードとして内部の例外を集約して記録し、呼び出し側へ伝搬する（例外処理規約 §4）
            Logger.LogOperationError(ex, nameof(ZoomOut));
            throw;
        }
    }

    /// <summary>Fit 表示（ビューポートに収まる自動倍率）へ戻す。</summary>
    /// <remarks>Fit へ移行する唯一の経路（<see cref="ZoomPercent"/> の setter は 0 を受け付けない）。</remarks>
    public void ZoomFit()
    {
        try
        {
            _zoomableView.ApplyFeedback(Session.ZoomFit());
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 公開ファサードとして内部の例外を集約して記録し、呼び出し側へ伝搬する（例外処理規約 §4）
            Logger.LogOperationError(ex, nameof(ZoomFit));
            throw;
        }
    }

    /// <summary>ホイールの回転量でパンする（回転量から移動量への換算を単一所有する）。</summary>
    /// <param name="delta">ホイールの回転量（X = 横 / Y = 縦。 1 ノッチ = 1.0）。</param>
    /// <param name="shift">Shift 併用かどうか（縦回転を横パンとして扱う）。</param>
    /// <remarks>
    /// 本コントロール上でホイールが発生した場合と、ホストが他のコントロール（選択オーバーレイ等）で<br/>
    /// 受けたホイールを転送する場合の双方が本メソッドを使用する（換算則の二重所有を作らない）。
    /// </remarks>
    public void PanByWheel(Vector delta, bool shift)
        => _zoomableView.ApplyFeedback(Session.PanByWheel(new EsVector(delta.X, delta.Y), shift));

    /// <summary>Ctrl+ホイールのズームを適用する（ホイール操作の公開 API）。</summary>
    /// <param name="zoomIn">true = ズームイン / false = ズームアウト。</param>
    /// <param name="pointerPosition">ズーム中心とする位置（ビューポート座標）。 null の場合はビューポート中心。</param>
    /// <remarks>
    /// 本コントロール上でホイールが発生した場合と、ホストが他のコントロールで受けたホイールを転送する場合の双方が使用する。
    /// </remarks>
    public void ZoomByWheel(bool zoomIn, Point? pointerPosition = null)
        => _zoomableView.ApplyFeedback(Session.ZoomByWheel(zoomIn, pointerPosition?.ToEsPoint()));

    /// <summary>重ねた要素から転送されたドラッグのパンを開始する。</summary>
    /// <param name="position">ポインタ位置（このコントロールの座標）。</param>
    /// <remarks>スクロールバーのサム・トラック上ならスクロールバーのドラッグを優先する（判断はコア）。</remarks>
    public void BeginPan(Point position)
    {
        var point = position.ToEsPoint();
        _zoomableView.ApplyFeedback(Session.TryBeginScrollBarDrag(point)
            ? new ZoomFeedback { ShouldCapturePointer = true }
            : Session.Press(point));
    }

    /// <summary>重ねた要素から転送されたドラッグ中のポインタ位置を反映する。</summary>
    /// <param name="position">ポインタ位置（このコントロールの座標）。</param>
    public void PanTo(Point position)
        => _zoomableView.ApplyFeedback(Session.IsDraggingScrollBar
            ? Session.UpdateScrollBarDrag(position.ToEsPoint())
            : Session.Move(position.ToEsPoint()));

    /// <summary>重ねた要素から転送されたドラッグのパンを終了する。</summary>
    public void EndPan()
        => _zoomableView.ApplyFeedback(Session.IsDraggingScrollBar ? Session.ReleaseScrollBarDrag() : Session.Release());

    /// <summary>重ねた要素から転送されたホイールの操作を反映する。</summary>
    /// <param name="delta">ホイールの移動量。</param>
    /// <param name="shift">Shift キーが押されているかどうか。</param>
    /// <param name="zoomIn">拡大するかどうか（Ctrl 併用時）。</param>
    /// <param name="position">ポインタ位置（このコントロールの座標）。</param>
    public void ForwardWheel(Vector delta, bool shift, bool zoomIn, Point position)
    {
        if (zoomIn)
        {
            ZoomByWheel(delta.Y > 0, position);
            return;
        }

        PanByWheel(delta, shift);
    }

    /// <summary>画像の表示矩形（ビューポート座標・DIP）を取得する。</summary>
    /// <returns>画像の表示矩形。 画像未設定時は空。</returns>
    /// <remarks>ホストが重ねるオーバーレイの位置決めに使用する（値はコアが確定する）。</remarks>
    public Rect ImageRectViewport()
    {
        var rect = Session.ImageRect;
        return rect.ToAvaloniaRect();
    }

    /// <summary>ビューポート座標をコンテンツ座標（元画像ピクセル）へ変換する（画像表示矩形の原点基準）。</summary>
    /// <param name="viewportPos">ビューポート座標（DIP）。</param>
    /// <returns>コンテンツ座標（元画像ピクセル）。</returns>
    /// <remarks>Fit 中央寄せの原点補正を含む。 変換はコアのセッションへ委譲する。</remarks>
    public Point ClientToDisplayedSource(Point viewportPos)
        => Session.ClientToDisplayedSource(viewportPos.ToEsPoint()).ToAvaloniaPoint();

    /// <summary>コンテンツ座標（元画像ピクセル）をビューポート座標へ変換する（画像表示矩形の原点基準）。</summary>
    /// <param name="contentPos">コンテンツ座標（元画像ピクセル）。</param>
    /// <returns>ビューポート座標（DIP）。</returns>
    /// <remarks>Fit 中央寄せの原点補正を含む。 変換はコアのセッションへ委譲する。</remarks>
    public Point DisplayedSourceToClient(Point contentPos)
        => Session.DisplayedSourceToClient(contentPos.ToEsPoint()).ToAvaloniaPoint();

    /// <summary>ズーム遷移の設定を適用する（複合コントロールから設定を分配するための内部入口）。</summary>
    /// <param name="config">新しいズーム遷移の設定。</param>
    /// <remarks>公開プロパティは持たない（設定は生成時に渡す。 複合コントロールの設定変更からも反映できるよう内部入口だけを持つ）。</remarks>
    internal void ApplyConfig(ZoomOptions config)
        => _zoomableView.ApplyFeedback(Session.ApplyConfig(config));

    /// <summary>内部ビューポートが所有するセッションを取得する。</summary>
    /// <value>ズームの状態・判断・計算を単一所有するセッション。</value>
    private ZoomViewSession Session => _zoomableView.Session;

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
}

