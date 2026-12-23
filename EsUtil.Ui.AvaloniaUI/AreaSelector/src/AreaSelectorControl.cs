using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Layout;
using EsUtil.Feature.Loupe;
using EsUtil.Feature.Marquee;
using EsUtil.Platform.Core.Coord;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core;
using EsUtil.Feature.AreaSelector.Logging;
using EsUtil.Platform.Core.Native;
using EsUtil.Feature.AreaSelector.Core.Internal;
using EsUtil.Ui.AvaloniaUI.Interop;
using EsUtil.Ui.AvaloniaUI.Interop.Imaging;
using EsUtil.Ui.AvaloniaUI.Loupe;
using EsUtil.Ui.AvaloniaUI.Marquee;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using EsUtil.Ui.AvaloniaUI.AreaSelector.Logging;
using CoreLogMessage = EsUtil.Feature.AreaSelector.Logging.AreaSelectorLogMessage;
using UiLogMessage = EsUtil.Ui.AvaloniaUI.AreaSelector.Logging.AreaSelectorLogMessage;
namespace EsUtil.Ui.AvaloniaUI.AreaSelector;

/// <summary>領域選択の複合コントロール（選択矩形 + 暗転マスク + ルーペの組み立て・配線・状態同期を 1 箇所に集約）。</summary>
/// <remarks>
/// <b>適用パターン</b>: Facade / Composite（内包コントロールの公開 API を統合し、ホストへ統一インターフェースを提供）。<br/>
/// <br/>
/// 内包コントロールの生成・座標変換注入・イベント購読・状態同期・後片付けの配線を本クラスに集約し、<br/>
/// ホストはライフサイクル（生成・配置・後片付け）とモード固有処理（キャプチャ・確定フロー）に専念できる（SRP）。<br/>
/// <br/>
/// <b>UI 層の責務（本クラス）</b>: 設定（<see cref="Options"/>）とモード（<see cref="Mode"/>）を内包コントロールへ分配し、<br/>
/// 入力の受付（内包コントロールが担う）・効果の適用・通知の転送・描画先の選択のみを行う。<br/>
/// モードごとの可否（選択矩形・ルーペ・全面暗転・破線）はコアの <c>AreaSelectorState</c> が、<br/>
/// 選択矩形の可否はコアの <c>AreaSelectorUsability</c> が単一所有する（UI 層は判断を持たず、コアの結果を割り当てるだけになる）。<br/>
/// <br/>
/// <b>公開型のカプセル化</b>: 公開 API は内包コントロール（MarqueeControl / LoupeControl）の型を<br/>
/// 参照しない（イベント引数は本クラス独自の <see cref="SelectionConfirmedEventArgs"/> / <see cref="LoupePositionEventArgs"/>、<br/>
/// 状態は <see cref="HasSelection"/> / <see cref="SelectionSourceRect"/> / ハイライトプロパティで提供）。<br/>
/// 内包コントロールへの直接アクセスは internal（テスト用）であり、ホストは本クラスの公開 API のみを使う。<br/>
/// <br/>
/// <b>選択状態の単一のソース</b>: 選択矩形は選択矩形コントロールのセッションが単一所有する。 本クラスは選択状態を複製せず、<br/>
/// 読み取り（<see cref="HasSelection"/> / <see cref="SelectionSourceRect"/>）と設定（<see cref="SetSelection"/> / <see cref="ClearSelection"/>）を委譲するだけとする。<br/>
/// <br/>
/// <b>内部構造</b>:<br/>
/// - MarqueeControl: ドラッグ選択の本体（対象座標 + 座標変換ポート）。<br/>
///   選択矩形の<b>外側に描く装飾</b>（暗転マスク・外枠・サイズラベル・ハイライト）も本コントロールが描画する。<br/>
/// - LoupeControl: 拡大鏡（中心 = 対象座標、表示位置 = 座標変換ポートから自己計算）。<br/>
/// <br/>
/// <b>配線（本クラス内で完結）</b>:<br/>
/// - SelectionChanged → ルーペの再生成（選択矩形の破線を描き直すため）。<br/>
/// - LoupePositionMoved → Loupe の CenterPoint を更新 + 表示開始。<br/>
/// - ConfirmRequested / CancelRequested → ホストへ中継（独自イベント引数形式）。<br/>
/// <br/>
/// <b>モード（<see cref="Mode"/>）</b>:<br/>
/// - <see cref="AreaSelectorMode.Select"/>: 選択矩形（Marquee）とルーペ（`ShowLoupe` が true のとき）を有効化する。<br/>
/// - <see cref="AreaSelectorMode.Highlight"/>: ハイライトのみを描画し、<br/>
///   入力を受けない（Loupe も無効。 クリック確定フローはホストが担う）。<br/>
/// <br/>
/// <b>描画先の選択（フレームワーク差）</b>: ルーペ画像上の選択矩形の破線は、描画完了イベント（<see cref="LoupeRendered"/>）の<br/>
/// 引数で受け取った Bitmap へ本クラスが直接描く（MewUI 版は描画完了イベントで渡されるキャンバスへ直接描く）。<br/>
/// 破線の幾何はコアが単一所有するため両 UI の見た目は一致する。<br/>
/// <br/>
/// <b>UI 層に残す例外（UI 固有のホスト結線）</b>: 子コントロールの生成・重なり順（ZIndex）・ヒットテストの有無・クランプ・<br/>
/// フレームワーク固有の描画先（Bitmap / キャンバス / レイアウト要素）は UI 層が担う。
/// </remarks>
public sealed class AreaSelectorControl : Panel
{

    /// <summary>ドラッグ選択コントロール（選択矩形・ハンドル・nudge と、外側の装飾（暗転マスク・枠・ラベル）の描画）。</summary>
    private readonly MarqueeControl _marquee = new(new NeverHideCursorService()) { IsHitTestVisible = true, ZIndex = 60, ClipToBounds = true };

    /// <summary>ルーペコントロール（外観・表示状態の真のソース）。</summary>
    private readonly LoupeControl _loupe = new() { ZIndex = 70, IsHitTestVisible = false };

    /// <summary>ルーペへ描く選択矩形破線の再利用キャッシュ。</summary>
    private readonly AreaSelectorOutlineCache _outlineCache = new();

    /// <summary>設定（選択矩形・暗転マスク・ルーペ・選択矩形破線の外観）。</summary>
    private AreaSelectorOptions _options = AreaSelectorOptions.Default;

    /// <summary>動作モード。</summary>
    private AreaSelectorMode _mode = AreaSelectorMode.Select;

    /// <summary>ホストが与えた外観（モードから導出する表示可否を上書きする前の値）。</summary>
    /// <remarks>
    /// 子コントロールの外観はモードの判断を合成した値になるため、そこから素材を取り直すと<br/>
    /// モードを往復したときに表示可否が戻らない（暗転を止めた状態が素材として残る）。 素材は本値が保持する。
    /// </remarks>
    private MarqueeAppearance _hostAppearance = MarqueeAppearance.Default;

    /// <summary>操作ラベル（アプリ固有の付加情報）の文言を描画時に生成するデリゲート。</summary>
    /// <value>描画のたびに評価される関数。 null または空文字を返す場合は描かない。</value>
    /// <remarks>
    /// 文言はアプリ固有（選択コントロールの概念ではない）ため、コアは関知しない<br/>
    /// （本クラスが文言の取得と描画を行い、<c>CaptureLabelTexts</c> 等が文言を単一所有する）。
    /// </remarks>
    public Func<string?>? OperationTextProvider { get; set; }

    /// <summary>情報ラベル（ウィンドウタイトル）の文言を描画時に生成するデリゲート。</summary>
    /// <value>描画のたびに評価される関数。 null または空文字を返す場合は描かない。</value>
    /// <remarks>文言はアプリ固有のため、コアは関知しない（本クラスが取得と描画を行う）。</remarks>
    public Func<string?>? InfoTextProvider { get; set; }

    /// <summary>AreaSelectorControl を初期化する（子コントロールの生成・配置・配線を実施）。</summary>
    /// <remarks>
    /// コンストラクタで内包コントロール（Marquee / Loupe）を生成して子として配置し、<br/>
    /// イベント配線（状態同期・ホストへのイベント中継）を実施する。<br/>
    /// ルーペは Left/Top アラインメントで配置し、表示位置は座標変換ポートから自己計算する（LoupeControl.UpdatePosition）。
    /// </remarks>
    public AreaSelectorControl()
    {
        _loupe.HorizontalAlignment = HorizontalAlignment.Left;
        _loupe.VerticalAlignment = VerticalAlignment.Top;
        Children.Add(_marquee);
        Children.Add(_loupe);

        // ── 配線 ──
        // 選択矩形の変更は、ルーペ画像上の破線を描き直すためにルーペの再描画をフレームへ集約する
        // （選択矩形の描画自体と外側の装飾は選択矩形コントロールがセッションから直接読んで描画する）。
        _marquee.SelectionChanged += OnSelectionChanged;
        _marquee.LoupePositionMoved += OnLoupePositionMoved;
        _marquee.ConfirmRequested += (_, e) => RaiseConfirmRequested(e.Rect);
        _marquee.CancelRequested += (_, _) => RaiseCancelRequested();

        // サイズラベルとカーソル座標ラベルは選択矩形コントロールがテキスト要素として配置する。
        // 操作ラベル・情報ラベルはアプリ固有の付加情報のため、本クラス（ホスト）が描画完了時に描く。
        _marquee.Rendered += OnMarqueeRendered;

        // ルーペ描画完了時に選択矩形の破線オーバーレイを描画する（LoupeControl の選択矩形 API は削除済み）
        _loupe.Rendered += OnLoupeRendered;

        // ルーペの中心は、描画の直前に実カーソルからも取り直す（1 フレームに 1 回の再描画の中で取り直すため、
        // 表示位置と拡大画像が同じ中心で揃う。 取り直しの可否はコアが単一所有する）
        _loupe.CenterPointProvider = () => _marquee.TryGetCurrentLoupePosition(out var current) ? current : null;

        // 設定の既定値を子コントロールへ分配する（モードの状態適用は ApplyOptions の内部で行われる）
        ApplyOptions();
    }

    // ====================================================================
    // 公開 API: 設定・モード
    // ====================================================================

    /// <summary>設定（選択矩形・暗転マスク・ルーペ・選択矩形破線の外観）を取得または設定する。</summary>
    /// <value>設定の単一値。 既定は <see cref="AreaSelectorOptions.Default"/>（内包コントロールの既定値）。</value>
    /// <remarks>
    /// 一部の項目だけを変える場合は <c>AreaSelectorOptions.Default with { ... }</c> の形で指定する（指定しない項目は既定値を保つ）。<br/>
    /// 設定を 1 つの値にまとめているため、内包コントロールへ分配する規則（枠線の共用等）はコアが単一所有する。<br/>
    /// 同じ値の再設定では更新をスキップする（無駄な再適用を防ぐ）。<br/>
    /// ホストの設定型（CaptureSettings 等）からの変換は <c>AreaSelectorOptionsMapper.ToAreaSelectorOptions</c> が単一所有する。
    /// </remarks>
    public AreaSelectorOptions Options
    {
        get => _options;
        set
        {
            if (_options == value) return;
            _options = value;
            ApplyOptions();
        }
    }

    /// <summary>動作モードを取得または設定する（内包コントロールの有効・無効と全面暗転を自動切替）。</summary>
    /// <value><see cref="AreaSelectorMode"/>（Select / Highlight）。 既定値は Select。</value>
    /// <remarks>
    /// 設定時は <see cref="MarqueeControl"/> の可視性・全面暗転・ルーペの表示可否を一括で適用する<br/>
    /// （判断はコアの <c>AreaSelectorState</c> が単一所有する）。 ラベル文言はモードに依存しない<br/>
    /// （ホストがプロバイダで与える）。<br/>
    /// - Select: 選択矩形とルーペ（Options.ShowLoupe が true のとき）を表示し、選択矩形が入力を受け取る。<br/>
    /// - Highlight: 選択矩形 / ルーペを無効にし、入力を受け取らない（ハイライト表示のみ）。
    /// Highlight へ切り替えたときは既存の選択矩形をクリアする。
    /// </remarks>
    public AreaSelectorMode Mode
    {
        get => _mode;
        set
        {
            if (_mode == value) return;
            _mode = value;
            ApplyOptions();
            if (!AreaSelectorState.Resolve(_mode, _options).UsesSelection)
            {
                ClearSelection();
            }
            Logger.LogModeChanged(value.ToString());
        }
    }

    // ====================================================================
    // 公開 API: 状態・イベント・操作
    // ====================================================================

    /// <summary>現在の選択状態（選択矩形の有無）。</summary>
    /// <remarks>選択状態の真のソースは選択矩形コントロールのセッションであり、本プロパティはその読み取りを委譲するだけである。</remarks>
    public bool HasSelection => _marquee.HasSelection;

    /// <summary>現在の選択矩形（対象座標）。 未選択時は 0x0 の空矩形。</summary>
    /// <remarks>選択状態の真のソースは選択矩形コントロールのセッションであり、本プロパティはその読み取りを委譲するだけである。</remarks>
    public EsRect SelectionSourceRect => _marquee.SelectionSourceRect;

    /// <summary>Enter キーまたは RequestConfirm による確定要求イベント（選択確定後のみ発火）。</summary>
    public event EventHandler<SelectionConfirmedEventArgs>? ConfirmRequested;

    /// <summary>Escape キーまたは RequestCancel によるキャンセル要求イベント。</summary>
    public event EventHandler? CancelRequested;

    /// <summary>ルーペ中心の更新イベント（対象座標。 ホストの追加制御用フック）。</summary>
    public event EventHandler<LoupePositionEventArgs>? LoupePositionMoved;

    /// <summary>ルーペ描画完了イベント（描画先の描画コンテキストと実際の描画計画。 ホストが付加情報を描画できる）。</summary>
    /// <remarks>
    /// <see cref="LoupeControl.Rendered"/> を中継する。<br/>
    /// ホスト（上位 AP）は <see cref="LoupeRenderedEventArgs.Context"/> へ<br/>
    /// 外部提供矩形（破線等）を<b>描画 API で</b>描ける（描いた内容はルーペの内容の上に重なる）。<br/>
    /// 描画コンテキストは描画中のみ有効である（ハンドラ内で描画を完了させること）。
    /// </remarks>
    public event EventHandler<LoupeRenderedEventArgs>? LoupeRendered;

    /// <summary>選択矩形（暗転マスクを含む）の描画が完了したことを通知するイベント。</summary>
    public event EventHandler? MarqueeRendered;

    /// <summary>選択確定要求を Marquee へ委譲する（Enter キー相当）。</summary>
    public void RequestConfirm()
    {
        try
        {
            _marquee.RequestConfirm();
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 公開ファサードとして内部の例外を集約して記録し、呼び出し側へ伝搬する（例外処理規約 §4）
            Logger.LogOperationError(ex, nameof(RequestConfirm));
            throw;
        }
    }

    /// <summary>選択キャンセル要求を Marquee へ委譲する（Escape キー相当）。</summary>
    public void RequestCancel()
    {
        try
        {
            _marquee.RequestCancel();
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 公開ファサードとして内部の例外を集約して記録し、呼び出し側へ伝搬する（例外処理規約 §4）
            Logger.LogOperationError(ex, nameof(RequestCancel));
            throw;
        }
    }

    /// <summary>選択矩形をプログラム的に設定する（外部復元・テスト用）。</summary>
    /// <param name="rect">選択矩形（対象座標）。</param>
    /// <remarks>
    /// MarqueeControl.SetSelection へ委譲する。 SelectionChanged が発火し、ルーペ画像上の破線も追従する。<br/>
    /// マウス操作による選択（Marquee 自身が状態を管理）とは独立した、外部からの復元用 API。<br/>
    /// 選択として成立するかどうかの判定はコアの <c>AreaSelectorUsability</c> が単一所有する。<br/>
    /// Highlight モードでは選択を設定せず、現在の選択状態をクリアする。
    /// </remarks>
    public void SetSelection(EsRect rect)
    {
        var state = AreaSelectorState.Resolve(_mode, _options);
        if (state.UsesSelection && AreaSelectorUsability.IsUsable(rect.Width, rect.Height))
        {
            _marquee.SetSelection(rect);
        }
        else
        {
            ClearSelection();
        }
    }

    /// <summary>選択状態をクリアして全面暗転（注目なし）に戻す。</summary>
    /// <remarks>セッションの選択状態と nudge をまとめて初期化し、選択矩形とルーペの破線を再描画する（空矩形の通知も行う）。</remarks>
    public void ClearSelection()
    {
        try
        {
            _marquee.ClearSelection();
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 公開ファサードとして内部の例外を集約して記録し、呼び出し側へ伝搬する（例外処理規約 §4）
            Logger.LogOperationError(ex, nameof(ClearSelection));
            throw;
        }
    }

    /// <summary>Marquee へフォーカスを設定する（矢印キー nudge の受付開始）。</summary>
    /// <remarks>Marquee はフォーカス時に自身の OnKeyDown で矢印キーを処理するため、セッション開始時に呼び出す。</remarks>
    public void FocusMarquee()
    {
        try
        {
            _marquee.Focus();
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 公開ファサードとして内部の例外を集約して記録し、呼び出し側へ伝搬する（例外処理規約 §4）
            Logger.LogOperationError(ex, nameof(FocusMarquee));
            throw;
        }
    }

    /// <summary>表示の変化（パン・ズーム・表示サイズ）へ内包コントロールを追従させる。</summary>
    /// <remarks>
    /// ビューポート実装（ScrollViewer / RenderTransform ベース等）に依存せず、ホスト（上位 AP）が<br/>
    /// 表示の変化を検知した際に本メソッドで中継する。<br/>
    /// 選択矩形（対象座標）は表示の変化で不変のため、再描画とルーペ表示位置の再計算のみを要求する<br/>
    /// （座標変換ポートは呼び出し毎に最新の表示状態を評価するため、再描画だけで追従する）。
    /// </remarks>
    public void NotifyViewportChanged()
    {
        _marquee.InvalidateRender();
        _loupe.RefreshPosition();
    }

    // ====================================================================
    // 公開 API: 環境値・座標変換・ログ
    // ====================================================================

    /// <summary>対象 ↔ コントロールローカル DIP の座標変換ポートを全内包コントロールへ一括設定する。</summary>
    /// <param name="port">座標変換ポート（ToSource = DIP→対象 / ToDip = 対象→DIP / SourceArea = 対象の境界）。 null の場合は倍率（<see cref="ClientToSourceScaling"/>）からコアが解決する。</param>
    /// <remarks>
    /// Marquee / Loupe の 2 コントロールへ同一ポートを分配する（1 回の呼び出しで設定完了）。<br/>
    /// 変換関数は呼び出し毎に評価されるため、ズーム・スクロール・ウィンドウサイズ変更等のレイアウト変化に追従する。
    /// </remarks>
    public void SetCoordTransform(ICoordTransform? port)
    {
        _marquee.SetCoordTransform(port);
        _loupe.SetCoordTransform(port);
    }

    /// <summary>サイズラベルを描画時に評価するプロバイダを取得または設定する。</summary>
    /// <value>描画時に呼び出される関数。 null の場合は自動生成（コアの既定）を使う。</value>
    /// <remarks>
    /// ホストは最新の選択状態（<see cref="SelectionSourceRect"/> / <see cref="HasSelection"/> 等）からサイズラベル文字列を生成するクロージャを設定する。<br/>
    /// - 例: 論理座標（元画像ピクセル）+ 実表示ズーム率で生成する（レイアウト変化に追従）。<br/>
    /// - 設定しない場合（null）は提示層の自動生成の文言を使う。<br/>
    /// 設定時は選択矩形コントロールへ伝搬し、再描画を要求する。
    /// </remarks>
    public Func<string?>? SizeLabelOverrideProvider
    {
        get => _marquee.SizeLabelOverrideProvider;
        set => _marquee.SizeLabelOverrideProvider = value;
    }

    /// <summary>サイズラベルの表示スケーリングを矩形ごとに解決するプロバイダを取得または設定する。</summary>
    /// <value>描画時に呼び出される関数（引数は対象座標の矩形）。 null の場合は <see cref="DisplayScaleScaling"/> を使う。</value>
    /// <remarks>
    /// ホストは最新の選択状態からモニタの実表示スケールを解決するクロージャを設定する（例: 矩形を含むモニタのスケール）。<br/>
    /// 文言（書式）はコアが単一所有するため、ホストは数値だけを与える。 設定時は選択矩形コントロールへ伝搬し、再描画を要求する。
    /// </remarks>
    public Func<EsRect, double>? SizeLabelDisplayScalingProvider
    {
        get => _marquee.SizeLabelDisplayScalingProvider;
        set => _marquee.SizeLabelDisplayScalingProvider = value;
    }

    /// <summary>DPI スケーリング係数（対象座標 / ローカル DIP の倍率）を取得または設定する。</summary>
    /// <value>スケーリング係数。 対象座標がローカル DIP と一致する場合は 1.0。</value>
    /// <remarks>
    /// 環境値（ユーザー設定ではない）のため設定（<see cref="Options"/>）には含めず、ホスト（セッション）が与える。<br/>
    /// 座標変換ポート（<see cref="SetCoordTransform"/>）が設定されている場合はそちらが優先される。
    /// </remarks>
    public double ClientToSourceScaling
    {
        get => _marquee.ClientToSourceScaling;
        set => _marquee.ClientToSourceScaling = value;
    }

    /// <summary>サイズラベル表示用の DPI スケーリング係数（マルチスクリーン補正。 0 以下は <see cref="ClientToSourceScaling"/> と同値）を取得または設定する。</summary>
    /// <value>サイズラベルの DisplayScale に使う倍率。 0 以下は <see cref="ClientToSourceScaling"/> から解決される。</value>
    /// <remarks>環境値のため設定（<see cref="Options"/>）には含めず、ホスト（セッション）が与える。</remarks>
    public double DisplayScaleScaling
    {
        get => _marquee.DisplayScaleScaling;
        set => _marquee.DisplayScaleScaling = value;
    }

    /// <summary>ルーペの DIP → 物理ピクセル倍率を取得または設定する。</summary>
    /// <value>スケーリング係数（0.1〜8.0）。 既定は 1.0。</value>
    /// <remarks>
    /// 環境値（DPI）のため設定（<see cref="Options"/>）には含めず、ホスト（<c>MainWindow.DesktopScaling</c> 等）が与える。
    /// </remarks>
    public double LoupeClientToPixelScaling
    {
        get => _loupe.ClientToPixelScaling;
        set => _loupe.ClientToPixelScaling = value;
    }

    /// <summary>内部ロガー（内包コントロール（Marquee / Loupe）へ伝搬）。 null の場合は出力なし。</summary>
    /// <value>null を設定した場合は <see cref="Microsoft.Extensions.Logging.Abstractions.NullLogger"/> へフォールバックする。 設定時に内包コントロールへ伝搬する。</value>
    /// <remarks>
    /// 内包コントロールの詳細ログ（ルーペの生成・更新・エラー、ドラッグ操作）をホストのログ基盤へ出力するために使用する。
    /// </remarks>
    public ILogger Logger
    {
        get => _marquee.Logger;
        set
        {
            var logger = value ?? NullLogger.Instance;
            _loupe.Logger = logger;
            _marquee.Logger = logger;
        }
    }

    /// <summary>ログの接頭辞を取得または設定する（ロガーと一緒に設定する）。</summary>
    /// <value>接頭辞（例: <c>[AreaSelector]</c>）。 null または空白を設定すると既定値へ戻す。</value>
    /// <remarks>
    /// 本アセンブリのログ定義（<c>AreaSelectorLogMessage</c>）の接頭辞を設定する。<br/>
    /// 内包する Marquee / Loupe の接頭辞も別アセンブリの定義で受け取るため、本スタック全体で揃えられる。
    /// </remarks>
    public string? LogPrefix
    {
        get => _logPrefix;
        set
        {
            _logPrefix = value;
            CoreLogMessage.SetPrefix(value);
            UiLogMessage.SetPrefix(value);
        }
    }

    /// <summary>ログの接頭辞（未設定は null。 既定値は定義クラスが持つ）。</summary>
    private string? _logPrefix;

    // ====================================================================
    // 公開 API: 状態設定・テスト用アクセサ
    // ====================================================================

    /// <summary>ルーペの中心位置（対象座標）を設定して表示を開始する。</summary>
    /// <param name="sourcePos">ルーペ中心（対象 = 元画像ピクセル / 仮想スクリーンピクセル）。</param>
    /// <remarks>
    /// 表示位置・サイズは LoupeControl が座標変換ポート（<see cref="SetCoordTransform"/>）から自己計算する<br/>
    /// （カーソル右下 + オフセット + 親領域内への補正）。 配置前（Parent 未接続）の呼び出しは無視される。<br/>
    /// <b>拡大元画像が未設定の間は表示しない</b>（未設定の下地（ペーストボード）を見せない。 Source 設定後に呼び出し直すことで表示される）。
    /// </remarks>
    public void SetLoupePosition(EsPoint sourcePos)
    {
        if (_loupe.Parent is null) return;
        UpdateLoupePosition(sourcePos);
    }

    /// <summary>ルーペの中心位置（対象座標）を設定して表示可否を更新する。</summary>
    /// <param name="sourcePos">ルーペ中心（対象座標）。</param>
    /// <remarks>
    /// <see cref="SetLoupePosition"/> と <see cref="OnLoupePositionMoved"/> で共用する（重複排除）。<br/>
    /// 表示位置・サイズは LoupeControl が座標変換ポート（<see cref="SetCoordTransform"/>）から自己計算する。<br/>
    /// 表示可否の判断（選択矩形を使うモードでのみ表示する・拡大元画像が未設定なら表示しない）は<br/>
    /// コアの <c>AreaSelectorState.IsLoupeVisible</c> が単一所有する。
    /// </remarks>
    private void UpdateLoupePosition(EsPoint sourcePos)
    {
        // LoupeControl.CenterPoint は StyledProperty（UI 境界）のため、境界で設定する。
        _loupe.CenterPoint = sourcePos;
        UpdateLoupeVisibility();
    }

    /// <summary>ルーペの表示可否をモード・設定・拡大元画像・中心から更新する。</summary>
    /// <remarks>
    /// 表示可否の判断はコアの <c>AreaSelectorState.IsLoupeVisible</c> が、
    /// カーソル位置の座標ラベルの可否は <c>AreaSelectorState.ShouldShowCursorCoordLabel</c> が単一所有する。
    /// </remarks>
    private void UpdateLoupeVisibility()
    {
        var state = AreaSelectorState.Resolve(_mode, _options);
        var isVisible = state.IsLoupeVisible(
            _loupe.Source is not null, _loupe.CenterPoint is not null);
        _loupe.IsVisible = isVisible;

        // ルーペは中心座標を自分の左上へ出すため、カーソル横の座標ラベルを出すと同じ座標が 2 か所で重なる
        var showCoordLabel = AreaSelectorState.ShouldShowCursorCoordLabel(
            _hostAppearance.ShowCoordLabel, isVisible);
        if (_marquee.Appearance.ShowCoordLabel != showCoordLabel)
        {
            _marquee.Appearance = _marquee.Appearance with { ShowCoordLabel = showCoordLabel };
            _marquee.InvalidateRender();
        }
    }

    /// <summary>選択オーバーレイ（暗転マスク・ハイライト・選択矩形）の再描画を要求する。</summary>
    /// <remarks>ハイライト等の状態を変更した後に呼び出す。</remarks>
    public void InvalidateRender()
    {
        try
        {
            _marquee.InvalidateRender();
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 公開ファサードとして内部の例外を集約して記録し、呼び出し側へ伝搬する（例外処理規約 §4）
            Logger.LogOperationError(ex, nameof(InvalidateRender));
            throw;
        }
    }

    /// <summary>ルーペの拡大元画像（コアの画像）と表示用の射影を設定する。</summary>
    /// <param name="source">拡大元のコア画像（<see cref="EsReadOnlyBitmap"/>）。 null で解除。</param>
    /// <param name="display">表示用の射影（省略可）。 ホストが表示に使っている Avalonia の画像を渡すと、切り出しの複製を作らずに描ける（0 コピー）。</param>
    /// <remarks>
    /// LoupeControl.Source / LoupeControl.DisplaySource へ委譲する（Source 未設定の間はルーペを表示しない（下地だけが見えるのを避ける）ため、<br/>
    /// 表示開始は <see cref="SetLoupePosition"/> が担う）。 解除時は表示も解除する。<br/>
    /// <b>引数を 2 つ（第 2 引数は省略可）にした理由</b>: 拡大元はコアの画像（<see cref="EsReadOnlyBitmap"/>）、表示用の射影は表示境界の画像（<see cref="IImage"/>）で<br/>
    /// <b>型が異なる</b>ため、1 引数にまとめると呼び出し側でどちらかを選ぶ判断が要る。 ホストは表示に使っている画像を既に持っていることが多く、<br/>
    /// それをそのまま第 2 引数へ渡せる形にすると「渡し忘れて 0 コピーの経路を失う」事故が起きにくい（省略しても正しく描ける）。<br/>
    /// <b>寸法が一致しない射影はルーペが無視する</b>（表示用に縮小された画像を渡しても拡大元から描かれる）。
    /// </remarks>
    public void SetLoupeSource(EsReadOnlyBitmap? source, IImage? display = null)
    {
        _loupe.Source = source;
        // 表示用の射影は拡大元と対で設定する（片方だけ残ると、差し替え前の画像を指したままになる）
        _loupe.DisplaySource = display;

        // 拡大元画像とルーペ中心がそろったときに表示する（表示可否の判断はコアが単一所有する）。
        UpdateLoupeVisibility();
    }

    /// <summary>ルーペを非表示にして後片付けする（拡大元画像・表示用の射影・中心・Bitmap を解放する）。</summary>
    /// <remarks>セッション終了時の後片付けに使用する（表示状態・中心・拡大元画像・表示用の射影をまとめて破棄する）。</remarks>
    public void ClearLoupe()
    {
        _loupe.Source = null;
        // 表示用の射影も解除する（拡大元と対で保持するため、片方だけ残さない）
        _loupe.DisplaySource = null;
        _loupe.CenterPoint = null;
        _loupe.IsVisible = false;
    }

    /// <summary>ルーペ中心（対象座標）。 未設定時は null。</summary>
    /// <remarks>ルーペの表示状態の確認（テスト・座標検証）に使用する。</remarks>
    public EsPoint? LoupeCenterPoint => _loupe.CenterPoint;

    /// <summary>ルーペの拡大元画像を取得する。</summary>
    public EsReadOnlyBitmap? LoupeSource => _loupe.Source;

    /// <summary>ルーペの表示用射影を取得する。</summary>
    public IImage? LoupeDisplaySource => _loupe.DisplaySource;

    /// <summary>ルーペを表示中かどうかを取得する。</summary>
    public bool IsLoupeVisible => _loupe.IsVisible;

    /// <summary>内包するルーペコントロールを取得する。</summary>
    /// <value>拡大鏡を描画するコントロール。 Source 設定・テスト用の入口にもなる。</value>
    internal LoupeControl Loupe => _loupe;

    /// <summary>ルーペ選択破線の再描画要求回数（テスト用）。</summary>
    internal int LoupeSelectionRefreshRequestCount => _loupe.SelectionRefreshRequestCount;

    /// <summary>ルーペ選択破線の再描画実行回数（テスト用）。</summary>
    internal int LoupeSelectionRefreshExecutionCount => _loupe.SelectionRefreshExecutionCount;

    /// <summary>内包する選択矩形コントロールを取得する。</summary>
    /// <value>選択矩形・ハンドル・暗転マスク・ラベルを描画するコントロール。</value>
    internal MarqueeControl Marquee => _marquee;

    // ====================================================================
    // 公開 API: ハイライト状態（Highlight 用）
    // ====================================================================

    /// <summary>ハイライト矩形（対象座標）。 未検出時は null。</summary>
    /// <remarks>
    /// 選択矩形コントロールのハイライト矩形（実行時状態）へ委譲する（変更は自動で再描画される）。<br/>
    /// <b>null が「ハイライトしない」を意味する</b>（有効フラグは持たない。 ハイライトをやめる場合は null にする）。
    /// </remarks>
    public EsRect? HighlightSourceRect
    {
        get => _marquee.HighlightSourceRect;
        set => _marquee.HighlightSourceRect = value;
    }

    /// <summary>暗転マスク（注目矩形の外側・注目なしの全面）を描くかどうかを取得する。</summary>
    /// <remarks>
    /// 表示の可否は外観（暗転色が見えるか）が単一所有する。 全面暗転と注目矩形の外側の暗転の切り替えは
    /// 描画計画が注目矩形の有無で行う。<br/>
    /// 設定が変わったときに、暗転が描かれるかを読み取るための読み取り専用プロパティである。
    /// </remarks>
    public bool ShowOuterMask => _marquee.Appearance.ShowOuterMask;

    // ====================================================================
    // 公開 API: 描画に使う色
    // ====================================================================

    /// <summary>選択矩形コントロールの外観（描画にだけ必要な設定）を取得または設定する。</summary>
    /// <value>外観の単一値。 既定は <see cref="MarqueeAppearance.Default"/>。</value>
    /// <remarks>
    /// 色・ラベル体裁・表示可否・枠線の太さはコアの計算に入らない（描画にだけ必要）ため、<br/>
    /// 設定（<see cref="Options"/>）には含めず本プロパティが与える。<br/>
    /// 内包する選択矩形コントロールへそのまま転送し、<b>モードから導出する表示可否（ハンドル・全面暗転）を上書きし直す</b><br/>
    /// （外観は評価値ではなくホストが与える素材であり、代入の順序でモードの判断が失われないようにする）。
    /// </remarks>
    public MarqueeAppearance MarqueeAppearance
    {
        get => _marquee.Appearance;
        set
        {
            _hostAppearance = value;
            ApplyOptions();
        }
    }

    /// <summary>ルーペの描画に使う色（描画にだけ必要な設定）を取得または設定する。</summary>
    /// <value>色の単一値。 既定は <see cref="LoupeAppearance.Default"/>。</value>
    /// <remarks>
    /// 色はコアの計算に入らない（描画にだけ必要）ため、設定（<see cref="Options"/>）には含めず本プロパティが与える。<br/>
    /// 内包するルーペコントロールへそのまま転送する（下地色もここで与える。 ホストが背後の要素を透かすかを決める）。
    /// </remarks>
    public LoupeAppearance LoupeAppearance
    {
        get => _loupe.Appearance;
        set => _loupe.Appearance = value;
    }

    // ====================================================================
    // 内部実装（設定の分配・配線）
    // ====================================================================

    /// <summary>設定とモードを内包コントロールへ分配する。</summary>
    /// <remarks>
    /// 値の決定（設定の写しとモードから導出する項目の上書き）は <see cref="AreaSelectorChildValues"/>（本層）が<br/>
    /// 単一所有する（モードの解釈はコアが単一所有する）。<br/>
    /// ハイライト（ホストが与える実行時状態）は設定値に含まれないため、現在値を渡して引き継ぐ。<br/>
    /// 適用後は選択矩形の再描画、ルーペの再配置・再描画を要求する（選択状態・ルーペ中心は維持される）。<br/>
    /// ルーペの再生成は、選択矩形破線の色がルーペの設定（<c>LoupeOptions</c>）に含まれず、<br/>
    /// プロパティ通知では再生成されないため。
    /// </remarks>
    private void ApplyOptions()
    {
        // ハイライト矩形は実行時状態のため子コントロールが保持する（設定の差し替えで失わない）
        var values = AreaSelectorChildValues.Resolve(_options, _mode, _hostAppearance);

        _marquee.Options = values.Marquee;
        _marquee.Appearance = values.MarqueeAppearance;
        _loupe.Options = values.Loupe;
        // 表示位置のオフセットはフレームワーク差（Avalonia 版のルーペは自己配置する）のため、
        // 設定に含まれる値からルーペのプロパティへ個別に渡す
        _loupe.PositionOffset = values.LoupeOffset;

        // 選択矩形を使わないモードでも暗転マスク（ハイライト）は描画するため、描画は止めず入力だけを止める
        _marquee.IsHitTestVisible = values.IsHitTestVisible;

        UpdateLoupeVisibility();

        _marquee.InvalidateRender();
        // 破線の表示可否はルーペのプロパティに現れないため、既存の Bitmap から破線を消す（または描く）ために再描画を要求する
        _loupe.InvalidateRender();
    }

    /// <summary>選択矩形の変更時に、ルーペ画像上の破線を描き直すために再描画をフレームへ集約する（SelectionChanged）。</summary>
    /// <param name="sender">イベント送信元（MarqueeControl）。</param>
    /// <param name="e">選択矩形イベント（Rect は対象座標）。</param>
    /// <remarks>
    /// 選択矩形の描画そのものは選択矩形コントロールがセッションから直接読んで行うため、本クラスでの同期は不要である。<br/>
    /// 破線はルーペの Bitmap へ焼き込まれるため、連続する選択変更はフレーム単位へ集約して再描画する。
    /// </remarks>
    private void OnSelectionChanged(object? sender, SelectionRectEventArgs e)
        => _loupe.RequestSelectionRefresh();

    /// <summary>描画完了時にホスト固有の付加情報（操作ラベル・情報ラベル）を描画する。</summary>
    /// <param name="sender">イベント送信元（選択矩形コントロール）。</param>
    /// <param name="e">描画コンテキストと描画内容。</param>
    /// <remarks>
    /// サイズラベルとカーソル座標ラベルは選択矩形コントロールがテキスト要素として配置する。<br/>
    /// <b>操作ラベル・情報ラベルは選択コントロールの概念ではない</b>（アプリ固有の付加情報）ため、<br/>
    /// 本クラス（ホスト）が文言の生成を行い、<see cref="AreaSelectorLabelRenderer"/>（本層）が配置指示（積み上げの位置と表示可否）を単一所有する。<br/>
    /// <b>描画は本クラスが行う</b>（描画 API は UI フレームワーク固有のため、提示層は配置指示までを返す）。<br/>
    /// 本ハンドラは図形（コントロールの子の描画キャンバス）の描画中に呼ばれるため、付加情報は<br/>
    /// <b>図形の上・ラベル要素（子の末尾側）の下</b>に置かれる（付加情報はラベルと重ならない位置に置くことが前提）。
    /// </remarks>
    private void OnMarqueeRendered(object? sender, MarqueeRenderedEventArgs e)
    {
        var placements = AreaSelectorLabelRenderer.Resolve(
            e.Content,
            _options.Labels,
            MarqueeAppearance,
            OperationTextProvider?.Invoke(),
            InfoTextProvider?.Invoke(),
            MeasureText);

        foreach (var placement in placements)
        {
            // 付加情報のラベルは背景（矩形）と文字で表す（描画の手段はコントロールが提供する）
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

        MarqueeRendered?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>テキストの実寸を測定する（描画 API でしか測れない値）。</summary>
    /// <param name="text">測定するテキスト。</param>
    /// <param name="fontSize">フォントサイズ（DIP）。</param>
    /// <returns>テキストの実寸（DIP）。</returns>
    /// <remarks>測定の実装は <see cref="TextMeasure"/> が単一所有する（UI ごとの実寸の食い違いを防ぐ）。</remarks>
    private static EsSize MeasureText(string text, double fontSize) => TextMeasure.Measure(text, fontSize);

    /// <summary>ルーペの描画完了時に、選択矩形の破線オーバーレイをルーペの描画面へ描く。</summary>
    /// <param name="sender">イベント送信元（LoupeControl）。</param>
    /// <param name="e">描画先の描画コンテキストと実際の描画計画。</param>
    /// <remarks>
    /// 選択矩形の破線は <see cref="LoupeControl"/> 内部では描画せず、本クラス（ホスト側）が<br/>
    /// <see cref="LoupeControl.Rendered"/> イベントで通知された描画コンテキストへ描く（ルーペの内容の上に重なる）。<br/>
    /// 選択矩形（<see cref="SelectionSourceRect"/> = 対象座標）は <c>(対象座標 − CaptureTopLeft) × Scale</c> で<br/>
    /// ルーペ画像ピクセル座標へ変換する（変換と破線の幾何はコアが単一所有する）。<br/>
    /// <b>中心座標ラベルはルーペコントロールがテキスト要素として表示する</b>（本クラスは破線だけを描く）。<br/>
    /// 描画しない場合（選択矩形を使わないモード・選択なし・切り出し領域の左上が未設定）でも、<br/>
    /// ホストへルーペ描画完了を中継する（外部提供矩形の描画用）。
    /// </remarks>
    private void OnLoupeRendered(object? sender, LoupeRenderedEventArgs e)
    {
        // 破線を描くかどうかはモードと選択矩形の有無（コアが単一所有する判断）と、切り出し領域の左上の有無で決まる
        if (AreaSelectorState.Resolve(_mode, _options).ShouldDrawSelectionOverlay(_marquee.HasSelection)
            && e.Content.CaptureTopLeft is { } topLeft)
        {
            AreaSelectorOutlineContextRenderer.DrawSelectionRect(
                e.Context,
                _marquee.SelectionSourceRect,
                topLeft,
                e.Content.ZoomLevel,
                e.Content.ClientPixelSize,
                _options.SelectionRectColorA,
                _options.SelectionRectColorB,
                _outlineCache.Resolve(
                    _marquee.SelectionSourceRect,
                    topLeft,
                    e.Content.ZoomLevel,
                    e.Content.ClientPixelSize));
        }

        // ホスト（上位 AP）へルーペ描画完了を中継する（外部提供矩形の描画用）
        RaiseLoupeRendered(e);
    }

    /// <summary><see cref="LoupeRendered"/> イベントを発火する。</summary>
    /// <param name="e">ルーペ描画完了イベント引数。</param>
    private void RaiseLoupeRendered(LoupeRenderedEventArgs e)
    {
        if (LoupeRendered is { } handler)
        {
            handler(this, e);
        }
    }

    /// <summary>ルーペ更新（LoupePositionMoved）。 中心は対象座標のまま LoupeControl に設定する。</summary>
    /// <param name="sender">イベント送信元（MarqueeControl）。</param>
    /// <param name="e">ルーペ中心（対象座標）。</param>
    /// <remarks>
    /// 表示位置・サイズは LoupeControl が座標変換ポートから自己計算する（カーソル右下 + オフセット + 親領域内への補正）。<br/>
    /// <b>拡大元画像が未設定の間は表示しない</b>（背景キャプチャ完了前は Source が null のため、<br/>
    /// 表示すると下地が見える。 Source 設定後の表示開始はホスト（<see cref="SetLoupePosition"/> 経由）が行う）。<br/>
    /// ホストへの通知（<see cref="LoupePositionMoved"/>）は追加制御（Source 設定等）のフックとして発行する。<br/>
    /// <b>中心はイベントの座標ではなく実カーソルから取り直す</b>（ポインター移動イベントの座標は入力へ積まれた分だけ古く、<br/>
    /// そのまま使うとルーペがカーソルより遅れて見える。 取り直しの可否はコアが単一所有する）。<br/>
    /// 取り直しは拡大元画像が設定された後も描画の直前に行われる（ルーペの拡大中心の取り直し）。
    /// </remarks>
    private void OnLoupePositionMoved(object? sender, MarqueePointEventArgs e)
    {
        var sourcePos = _marquee.TryGetCurrentLoupePosition(out var current) ? current : e.Point;
        UpdateLoupePosition(sourcePos);
        RaiseLoupePositionMoved(sourcePos);
    }

    // ====================================================================
    // イベント発火（ホストへの通知。 発火形式を一貫させるため private ヘルパーに集約）
    // ====================================================================

    /// <summary>確定要求イベントを発火する。</summary>
    /// <param name="rect">確定した選択矩形（対象座標）。</param>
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
    /// <param name="sourcePos">ルーペ中心（対象座標）。</param>
    private void RaiseLoupePositionMoved(EsPoint sourcePos)
    {
        if (LoupePositionMoved is { } handler)
        {
            handler(this, new LoupePositionEventArgs(sourcePos));
        }
    }

    // ====================================================================
    // レイアウト
    // ====================================================================

    /// <summary>子コントロール（Marquee / Loupe）をパネル全面へ配置する。</summary>
    /// <param name="finalSize">パネルの最終サイズ。</param>
    /// <returns>パネルの最終サイズ。</returns>
    /// <remarks>
    /// 全子コントロールを同一矩形（パネル全面）に Arrange する。<br/>
    /// Marquee は Stretch で全面に広がり、Loupe は Left/Top アラインメントで<br/>
    /// 自身の Width/Height（座標変換ポートから算出）に配置される（重なり順は ZIndex で制御）。
    /// </remarks>
    protected override Size ArrangeOverride(Size finalSize)
    {
        // 全子コントロールを同一矩形（パネル全面）に Arrange する（矩形は一度だけ生成して共有）
        var fullRect = new Rect(finalSize);
        foreach (var child in Children)
        {
            child.Arrange(fullRect);
        }
        return finalSize;
    }
}
