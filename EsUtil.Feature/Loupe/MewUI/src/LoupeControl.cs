using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using static EsUtil.Feature.Loupe.LoupeCore.Limits;
using EsUtil.Feature.Loupe.Core.Internal;
using EsUtil.Platform.Core.Coord;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core;
using EsUtil.Platform.MewUI;
using EsUtil.Platform.MewUI.Imaging;
using EsUtil.Feature.Loupe.MewUI.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;



namespace EsUtil.Feature.Loupe.MewUI;

/// <summary>拡大鏡（ルーペ）コントロール（MewUI 版）。</summary>
/// <remarks>
/// Avalonia 版 <c>LoupeControl</c> と同一の UI 非依存コア（<c>EsUtil.Feature.Loupe.Core</c>）を使い、<br/>
/// 描画層のみを MewUI の標準描画（<see cref="IGraphicsContext"/>）で実装する（同じ設定・同じ見た目になる）。<br/>
/// <br/>
/// <b>入力</b>: <see cref="Source"/>（拡大元の 100% 画像）と <see cref="CenterPoint"/>（元画像ピクセル座標）。<br/>
/// <b>設定</b>: <see cref="Options"/>（コアの <see cref="LoupeOptions"/> が単一所有する表示サイズ・拡大率）。<br/>
/// <b>環境</b>: <see cref="ClientToPixelScaling"/>（DPI 追従）。<br/>
/// <b>描画</b>: 中間ビットマップを生成せず、子の図形の層（<see cref="ShapeLayer"/>）が描画コンテキストへ直接描画する（Avalonia 版との差）。<br/>
/// 数値の安全域への補正は <see cref="LoupeOptions"/>（コア）が、描画サイズの決定は<br/>
/// <see cref="LoupePresenter.ResolveDrawPlan"/>（描画層）が、寸法値（枠線の太さ）と<br/>
/// ラベル表示の可否は <see cref="LoupeAppearance"/>（描画層）が単一所有する。<br/>
/// <br/>
/// <b>基底クラス</b>: 図形キャンバスとラベル要素を子として重ねるため <see cref="Panel"/> を採用する。<br/>
/// 図形キャンバスを先に、ラベル要素を後に子へ加えるため、<b>ラベルは常に最上位</b>の契約が構造で成立する。<br/>
/// <br/>
/// <b>ホスト側の操作</b>: <see cref="Source"/> を設定して <see cref="CenterPoint"/> を現在位置へ更新すると、<br/>
/// ルーペがその位置を拡大表示する（描画はプロパティ変更で自動的に無効化される）。<br/>
/// <b>座標ラベル</b>: 表示可否は <see cref="LoupeAppearance.ShouldShowCoordLabel"/>（描画層）が判断し、<br/>
/// 文言・基準点・配置は描画層（<see cref="LoupePresenter"/>）が実寸（<see cref="TextMeasure"/>）から<br/>
/// 単一所有する（本コントロールは要素を置くだけである）。<br/>
/// <br/>
/// <b>見た目のカスタマイズ</b>: 色・太さ・表示可否は <see cref="Appearance"/> で、<br/>
/// 矩形の並びで表せる装飾とラベルの文言・位置は <see cref="DrawPlanResolver"/> で差し替えられる。<br/>
/// 矩形で表せない描画（円・斜線等）は <see cref="DrawPlan"/> を呼んで自前で描く（装飾は外観の <c>Show*</c> で止める）<br/>
/// （描画の直後に呼ばれる <see cref="Rendered"/> のキャンバスへ描き、必要なら <see cref="DrawPlan"/> で既定の描画を行う）。
/// </remarks>
public sealed class LoupeControl : Panel
{
    /// <summary><see cref="Source"/> プロパティ（拡大元の 100% 画像）。</summary>
    /// <remarks>変更ログはコアのログ定義が単一所有する（本コントロールは変更通知で呼ぶだけ）。</remarks>
    public static readonly MewProperty<EsReadOnlyBitmap?> SourceProperty =
        MewProperty<EsReadOnlyBitmap?>.Register<LoupeControl>(
            nameof(Source), null, MewPropertyOptions.AffectsRender,
            changed: static (o, oldValue, newValue) =>
                o.Logger.LogSourceChanged(oldValue, newValue, prefix: o.LogPrefix));

    /// <summary><see cref="DisplaySource"/> プロパティ（表示用の射影。 省略可）。</summary>
    public static readonly MewProperty<IImage?> DisplaySourceProperty =
        MewProperty<IImage?>.Register<LoupeControl>(
            nameof(DisplaySource), null, MewPropertyOptions.AffectsRender);

    /// <summary><see cref="CenterPoint"/> プロパティ（拡大中心の元画像ピクセル座標）。</summary>
    /// <remarks>変更ログはコアのログ定義が単一所有する（本コントロールは変更通知で呼ぶだけ）。</remarks>
    public static readonly MewProperty<EsPoint?> CenterPointProperty =
        MewProperty<EsPoint?>.Register<LoupeControl>(
            nameof(CenterPoint), null, MewPropertyOptions.AffectsRender,
            changed: static (o, oldValue, newValue) =>
            {
                // 拡大中心はコア（ファサード）が単一所有する（表示位置・描画入力の計算元）
                o._presenter.CenterPoint = newValue;
                // 中心座標ラベルの文言は中心に依存するため、ラベル要素を配置し直す
                o.InvalidatePlan();
                o.InvalidateArrange();
            });

    /// <summary><see cref="Options"/> プロパティ（表示サイズ・拡大率。 コアの <see cref="LoupeOptions"/> が単一所有）。</summary>
    /// <remarks>
    /// 個別に公開していた設定（表示サイズ・拡大率）を 1 つの不変オブジェクトへ統合し、公開プロパティを 1 つに縮小する。<br/>
    /// <see cref="MeasureContent"/> が要求サイズを返すため、変更はレイアウトにも影響する（<c>AffectsLayout</c>）。<br/>
    /// 変更ログはコアのログ定義が単一所有する（変化した項目の判定（差分検出）もコアが行う）。<br/>
    /// 設定値の既定値と数値項目の安全域への補正はコアの <see cref="LoupeOptions"/> が単一所有するため、<br/>
    /// 本コントロールは既定値を持たず、補正の登録も行わない（どの設定経路でも範囲内の値だけが保持される）。
    /// </remarks>
    public static readonly MewProperty<LoupeOptions> OptionsProperty =
        MewProperty<LoupeOptions>.Register<LoupeControl>(
            nameof(Options), LoupeOptions.Default,
            MewPropertyOptions.AffectsRender | MewPropertyOptions.AffectsLayout,
            changed: static (o, oldValue, newValue) =>
            {
                // 表示サイズ（要求サイズ）と拡大率・外観はコア（ファサード）が単一所有する（表示レイアウトと描画入力の計算元）
                o._presenter.Options = newValue;
                // ラベルの大きさ・外観・表示可否が変わるため、ラベル要素を配置し直す（表示サイズが同じでも必要）
                o.InvalidatePlan();
                o.InvalidateArrange();
            });

    /// <summary><see cref="ClientToPixelScaling"/> プロパティ（表示 DIP → 物理ピクセルのスケーリング係数）。</summary>
    /// <remarks>
    /// 環境値（DPI）のため設定（<see cref="LoupeOptions"/>）には含めず、補正と変更ログは本プロパティへ登録する<br/>
    /// （setter を経由しない設定でも安全域が保たれ、変更が記録される）。
    /// </remarks>
    public static readonly MewProperty<double> ClientToPixelScalingProperty =
        MewProperty<double>.Register<LoupeControl>(
            nameof(ClientToPixelScaling), ClientToPixelScalingDefault, MewPropertyOptions.AffectsRender,
            changed: static (o, oldValue, newValue) =>
            {
                // 描画入力（物理ピクセル）の計算元はコア（ファサード）が単一所有する
                o._presenter.ClientToPixelScaling = newValue;
                // ラベルの配置の基準（表示サイズ）が物理ピクセル換算で変わるため、配置し直す
                o.InvalidateArrange();
            },
            coerce: static (_, value) => CoerceClientToPixelScaling(value));

    /// <summary><see cref="Appearance"/> プロパティ（外観。 描画にだけ必要な設定）。</summary>
    /// <remarks>
    /// 外観はコアの計算に入らない（描画にだけ必要）ため、コアの設定（<see cref="LoupeOptions"/>）には含めず、<br/>
    /// 描画の設定（<see cref="LoupeAppearance"/>）として本コントロールが公開する（描画層が単一所有する）。
    /// </remarks>
    public static readonly MewProperty<LoupeAppearance> AppearanceProperty =
        MewProperty<LoupeAppearance>.Register<LoupeControl>(
            nameof(Appearance), LoupeAppearance.Default,
            MewPropertyOptions.AffectsRender | MewPropertyOptions.AffectsLayout,
            changed: static (o, oldValue, newValue) =>
            {
                o._presenter.Appearance = newValue;
                // 中心座標ラベルの色・体裁も外観が与えるため、ラベル要素を配置し直す
                o.InvalidatePlan();
                o.InvalidateArrange();
            });

    /// <summary>提示層のファサード（設定・表示レイアウト・描画計画の窓口）。</summary>
    /// <remarks>
    /// 表示サイズ・伸長入力・座標ラベル・表示位置の計算はすべて <see cref="LoupePresenter"/> が単一所有する<br/>
    /// （本コントロールは公開プロパティで受け取った値を転送し、返された描画計画を描画・配置へ使うだけ）。
    /// </remarks>
    private readonly LoupePresenter _presenter;

    /// <summary>選択矩形の破線更新要求をフレームへ集約する内部状態。</summary>
    private readonly LoupeSelectionRefreshCoalescer _selectionRefresh = new();

    // ====================================================================
    // 見た目のカスタマイズ（描画計画の差し替えと既定描画の可否）
    // ====================================================================

    /// <summary>描画計画を差し替える関数を取得または設定する。</summary>
    /// <value>計画（幾何・外観・層の順序・ラベル配置）を受け取り、差し替えた計画を返す関数。 null の場合は既定の計画をそのまま使う。</value>
    /// <remarks>
    /// <b>矩形の並びで表せる装飾と、ラベルの文言・位置を差し替える入口</b>である（色・太さ・表示可否は <see cref="Appearance"/>）。<br/>
    /// 受け取る計画は提示層が解決済みであるため、本関数は値の置き換えだけで完結する<br/>
    /// （<c>plan with { CrosshairPixelRects = …, Labels = … }</c>）。<br/>
    /// <b>配置と描画の両方に適用される</b>ため、<see cref="LoupeDrawPlan.Label"/> を差し替えるとラベル要素も追随する。<br/>
    /// <b>純粋関数（同じ入力に同じ出力）にすること</b>（同じ入力では 1 フレーム 1 回だけ解決されるため、<br/>
    /// 呼び出しの時点に依存する関数を渡すと差し替えが反映されない）。 設定すると保持中の計画を破棄して配置と描画をやり直す。
    /// </remarks>
    public Func<LoupeDrawPlan, LoupeDrawPlan>? DrawPlanResolver
    {
        get;
        set
        {
            field = value;
            InvalidatePlan();
            InvalidateArrange();
            InvalidateVisual();
        }
    }

    /// <summary>描画計画を指定の描画面へ描く（計画どおりに描く）。</summary>
    /// <param name="context">描画先のコンテキスト（物理ピクセル・拡大画像と同じ座標系）。 null 不可。</param>
    /// <param name="source">拡大元の 100% 画像。 null の場合は拡大画像を描かない。</param>
    /// <param name="plan">描く描画計画。 null 不可。</param>
    /// <param name="display">表示用の射影（ホストが表示に使っている画像。 省略可）。 拡大元と寸法が一致する場合だけ使う。</param>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> が null の場合。</exception>
    /// <remarks>
    /// <b>既定の描画をホストへ提供する入口</b>である（ホストが任意のタイミングと順序で既定の描画を行える）。<br/>
    /// 描画実装（<c>LoupePainter</c>）は本プロジェクトの内部であるため、外部へは本メソッドが窓口になる。<br/>
    /// 計画を必要とする場合は <see cref="Rendered"/> の <c>Content</c> を使う。
    /// </remarks>
    public static void DrawPlan(IGraphicsContext context, EsReadOnlyBitmap? source, in LoupeDrawPlan plan, IImage? display = null)
        => LoupePainter.Paint(context, source, in plan, display: display);

    /// <summary>図形（背景・拡大画像・十字線・枠線）を描画する内部の層。</summary>
    /// <remarks>
    /// <b>描画順を構造で保証する</b>: 本パネルが図形の層を先に、ラベル要素を後に子として持つため、<br/>
    /// ラベルは常に図形より後に描かれる（コアの「ラベルは最上位」契約が構造で成立する）。<br/>
    /// 入力は本パネルが受ける（本層はヒットテスト対象外）。
    /// </remarks>
    private readonly ShapeLayer _shapes;

    /// <summary>配置中のラベル要素（背景 + テキスト）。 子の末尾側へ置くため常に最上位になる。</summary>
    private readonly List<Border> _labels = [];

    /// <summary>拡大元の画像の変換結果（本コントロールが所有する）。</summary>
    /// <remarks>
    /// <b>ルーペ 1 つにつき 1 つ持つ</b>: 描画側で共有すると、ソースの異なるルーペを同じフレームで描くたびに
    /// 画像（画素数分）を作り直す。 変換はソースが変わったときだけになる。
    /// </remarks>
    private readonly ImageBinding _images = new();

    /// <summary>拡大元の 100% 画像を取得または設定する。</summary>
    /// <value>拡大元の画像。 null の場合は下地のみを表示する。</value>
    public EsReadOnlyBitmap? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    /// <summary>表示用の射影（ホストが表示に使っている画像）を取得または設定する。</summary>
    /// <value>拡大元と寸法（画素）が一致する画像。 null（既定）の場合は拡大元の画素から描く。</value>
    /// <remarks>
    /// <b>省略可能なヒントである</b>: 渡すと切り出しの複製を作らずに描ける（拡大元の画素から描くより速い）。<br/>
    /// <b>寸法が一致するときだけ使う</b>: 拡大元の画素と寸法が違う場合と破棄済みの場合は無視し、拡大元から描く。<br/>
    /// <b>画像の所有権はホストにある</b>（本コントロールは破棄しない）。 設定すると再描画される。
    /// </remarks>
    public IImage? DisplaySource
    {
        get => GetValue(DisplaySourceProperty);
        set => SetValue(DisplaySourceProperty, value);
    }

    /// <summary>拡大表示する中心座標（元画像ピクセル座標）を取得または設定する。</summary>
    /// <value>拡大中心。 null の場合は下地のみを表示する。</value>
    public EsPoint? CenterPoint
    {
        get => GetValue(CenterPointProperty);
        set => SetValue(CenterPointProperty, value);
    }

    /// <summary>更新の直前に拡大中心を取り直す関数を取得または設定する。</summary>
    /// <value>拡大中心（<see cref="CenterPoint"/> と同じ対象座標）を返す関数。 null を返すと現在の中心を使う。 null（既定）の場合は取り直さない。</value>
    /// <remarks>
    /// <b>ポインター移動イベントの座標は入力へ積まれた分だけ古い</b>ため、ホストは本関数で実カーソルから中心を取り直せる。<br/>
    /// 返された中心は <see cref="CenterPoint"/> へ反映する（中心座標ラベル・表示位置・拡大画像を同じ中心で揃えるため）。<br/>
    /// 取り直しの可否（ポインターを追従している最中かどうか）はホストが判断する。<br/>
    /// 実カーソルの取得と対象座標への変換もホストの責務である。
    /// </remarks>
    public Func<EsPoint?>? CenterPointProvider { get; set; }

    /// <summary>表示位置と表示サイズを最新のレイアウトから再計算する（外部からの更新要求）。</summary>
    /// <remarks>パン・ズーム等のレイアウト非変更なビューポート変化時に、ホストが呼び出す。</remarks>
    public void RefreshPosition()
    {
        ApplyCenterPointProvider();
        InvalidateRender();
    }

    /// <summary>保持している拡大中心を <see cref="CenterPointProvider"/> から取り直す。</summary>
    private void ApplyCenterPointProvider()
    {
        if (CenterPointProvider?.Invoke() is { } center)
        {
            CenterPoint = center;
        }
    }

    /// <summary>ルーペの設定（表示サイズ・拡大率）を取得または設定する。</summary>
    /// <value>設定の単一値。 既定はコアの既定値（<see cref="LoupeOptions.Default"/>）。</value>
    /// <remarks>
    /// 一部の項目だけを変える場合は <c>LoupeOptions.Default with { ZoomLevel = 8 }</c> の形で指定する（指定しない項目は既定値を保つ）。<br/>
    /// 設定の値・既定値・数値項目の安全域への補正はコアの <see cref="LoupeOptions"/> が単一所有する。<br/>
    /// 変更すると再描画される（本プロパティは <c>AffectsRender</c> / <c>AffectsLayout</c> で登録されている）。
    /// </remarks>
    public LoupeOptions Options
    {
        get => GetValue(OptionsProperty);
        set => SetValue(OptionsProperty, value);
    }

    /// <summary>外観（色・フォント・角丸・枠線の太さ・表示可否）を取得または設定する。</summary>
    /// <value>外観の単一値。 既定は <see cref="LoupeAppearance.Default"/>。</value>
    /// <remarks>
    /// 外観はコアの計算に入らない（描画にだけ必要）ため、コアの設定（<see cref="LoupeOptions"/>）ではなく本プロパティが単一所有する。<br/>
    /// 変更すると再描画され、ラベル要素の再配置が行われる。
    /// </remarks>
    public LoupeAppearance Appearance
    {
        get => GetValue(AppearanceProperty);
        set => SetValue(AppearanceProperty, value);
    }

    /// <summary>表示 DIP を物理ピクセルへ変換するスケーリング係数を取得または設定する。</summary>
    /// <value>スケーリング係数。 範囲外・非有限は 0.1〜8.0 または既定値へ補正される。</value>
    public double ClientToPixelScaling
    {
        get => GetValue(ClientToPixelScalingProperty);
        set => SetValue(ClientToPixelScalingProperty, value);
    }

    /// <summary>ルーペ中心からの右下オフセット（DIP）を取得または設定する。</summary>
    /// <value>カーソル位置（拡大中心）からの右下方向へのオフセット量（DIP）。 既定は 0。</value>
    /// <remarks>
    /// 保持と位置の補正はコア（ファサード）が単一所有する。<br/>
    /// 本コントロールは位置を持たない（ホストが <see cref="ResolveLayout"/> の結果で配置する）ため、設定時は再配置を要求する。
    /// </remarks>
    public double PositionOffset
    {
        get => _presenter.PositionOffset;
        set
        {
            _presenter.PositionOffset = value;
            InvalidateArrange();
        }
    }

    /// <summary>対象 ↔ 親領域 DIP の座標変換ポートを設定する。</summary>
    /// <param name="port">座標変換ポート（ToDip = 対象 → 親領域 DIP）。 null の場合は等価変換。</param>
    /// <remarks>
    /// 保持と、未設定（null）を等価変換として扱う規則はコア（ファサード）が単一所有する。<br/>
    /// 変換関数は呼び出し毎に評価されるため、ズーム・スクロール等の動的変化に追従する（設定時は再配置を要求する）。
    /// </remarks>
    public void SetCoordTransform(ICoordTransform? port)
    {
        try
        {
            _presenter.SetCoordTransform(port);
            InvalidateArrange();
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 公開ファサードとして内部の例外を集約して記録し、呼び出し側へ伝搬する（例外処理規約 §4）
            Logger.LogOperationError(ex, nameof(SetCoordTransform), prefix: LogPrefix);
            throw;
        }
    }

    /// <summary>親領域のサイズから表示レイアウト（表示サイズ・表示位置）を解決する。</summary>
    /// <param name="parentSize">親領域のサイズ（DIP）。 未確定（幅または高さが 0 以下）の場合は位置を補正しない。</param>
    /// <returns>表示レイアウト（表示サイズと表示位置。 拡大中心未設定時と、親領域が表示サイズを収められない場合は位置が null）。</returns>
    /// <remarks>
    /// 本コントロールは位置を持たないため、ホストが本メソッドの結果で配置する（オフセット・位置の補正の規則はコアが単一所有する）。<br/>
    /// 描画サイズも同じ値から決まる（描画ビットマップと配置サイズを一致させる）。
    /// </remarks>
    public LoupeLayout ResolveLayout(EsSize parentSize) => _presenter.ResolveLayout(parentSize);

    /// <summary>今の状態で再描画する（プロパティの変更を伴わない再表示の要求）。</summary>
    /// <remarks>
    /// <b>プロパティを変えずに状態が変わったとき</b>（DPI の変更・親の再配置など）にホストが呼ぶ。
    /// 4 つの UI 版で同じ名前の入口である（Marquee・Annotation のコントロールも同じ）。
    /// </remarks>
    public void InvalidateRender() => InvalidateVisual();

    /// <summary>選択破線の再描画要求回数（テスト用）。</summary>
    internal int SelectionRefreshRequestCount => _selectionRefresh.RequestCount;

    /// <summary>選択破線の再描画実行回数（テスト用）。</summary>
    internal int SelectionRefreshExecutionCount => _selectionRefresh.ExecutionCount;

    /// <summary>選択矩形の破線だけが変わったことをフレームへ集約して再描画する。</summary>
    internal void RequestSelectionRefresh()
    {
        if (!_selectionRefresh.Request())
        {
            return;
        }

        if (Application.IsRunning && Application.Current is { } app && app.Dispatcher is { } dispatcher)
        {
            dispatcher.BeginInvoke(DispatcherPriority.Input, ExecuteSelectionRefresh);
            return;
        }

        ExecuteSelectionRefresh();
    }

    /// <summary>集約した選択破線の再描画を実行する。</summary>
    private void ExecuteSelectionRefresh()
    {
        if (!IsVisible)
        {
            _selectionRefresh.Cancel();
            return;
        }

        _selectionRefresh.Complete();
        InvalidateVisual();
    }

    /// <summary>ルーペコントロールを初期化する。</summary>
    /// <remarks>
    /// 図形の層（<see cref="ShapeLayer"/>）を子として加える（ラベル要素より先に加えるため常に最下になる）。<br/>
    /// キャンバスは連続再描画を無効化し、親からの要求（入力・設定の変更）があるときだけ描き直す。
    /// </remarks>
    public LoupeControl()
    {
        // 提示層（描画計画の窓口）を先に生成する（以降のプロパティ設定で参照されるため）
        // ロガーは Logger プロパティの setter が提示層へ伝搬する（生成時点では未設定のため引き継がない）
        _presenter = new LoupePresenter();

        // 図形は専用の子キャンバスが描く（ラベル要素より先に子として加えるため、常にラベルの下になる）
        _shapes = new ShapeLayer(this) { IsHitTestVisible = false };
        Add(_shapes);

        // 図形・拡大画像・ホストの付加情報をルーペの矩形の外へ描かない
        // （描画 API は切り取りを行わないため、はみ出しは要素の切り取りで止める）
        this.ClipToBounds(true);
    }

    /// <summary>図形（背景・拡大画像・十字線・枠線）だけを描画する内部の層。</summary>
    /// <remarks>
    /// 親（<see cref="LoupeControl"/>）の描画入力を組み立てて描画層へ渡すだけであり、判断を持たない。<br/>
    /// 中心座標ラベルの文字は本層が描かない（親パネルのラベル要素が描く）。<br/>
    /// <b>フレームワーク標準の描画</b>（<see cref="Control.OnRender"/>）を使うため、描画先の確保は不要である。
    /// </remarks>
    /// <param name="owner">描画入力の取得元（親コントロール）。</param>
    private sealed class ShapeLayer(LoupeControl owner) : Control
    {
        /// <summary>親の描画手順へ委譲する。</summary>
        /// <param name="context">描画先のコンテキスト。</param>
        /// <remarks>
        /// <b>描画コンテキストはウィンドウ絶対座標である</b>（要素の左上は (0, 0) ではない）。 親の描画手順は
        /// 自領域の座標で描くため、ここで自領域の左上へ原点を移してから委譲する（兄弟の描画へ漏らさない）。
        /// </remarks>
        protected override void OnRender(IGraphicsContext context)
        {
            context.Save();
            context.Translate(Bounds.X, Bounds.Y);
            try
            {
                owner.Paint(context);
            }
            finally
            {
                context.Restore();
            }
        }
    }

    /// <summary>ルーペの描画完了を通知するイベント（描画先キャンバスと描画計画を渡す）。</summary>
    /// <remarks>
    /// 拡大画像の描画結果（<see cref="LoupeRenderedEventArgs.Context"/>）と描画計画を通知する。<br/>
    /// イベントは本コントロールの描画直後（同一フレーム内）に発火するため、ホスト側は<br/>
    /// イベントハンドラ内でキャンバスへオーバーレイ（選択矩形の破線等）を追加描画できる。<br/>
    /// 描画位置の計算は <see cref="LoupeDrawPlan.CaptureTopLeft"/> と <see cref="LoupeDrawPlan.ZoomLevel"/> から求める。
    /// </remarks>
    public event EventHandler<LoupeRenderedEventArgs>? Rendered;

    /// <summary>設定変更ログの出力先を取得または設定する。</summary>
    /// <value>ロガー。 null を設定した場合は <see cref="NullLogger"/> へフォールバックする（出力なし）。</value>
    /// <remarks>
    /// C#14 の <c>field</c> キーワードでバッキングフィールドを暗黙定義する。<br/>
    /// getter / setter とも null を <see cref="NullLogger"/> へ安全に変換する。<br/>
    /// 設定・環境値・拡大中心の変更ログはコアが出力するため、同じロガーをコアへも渡す。
    /// </remarks>
    public ILogger Logger
    {
        get => field ?? NullLogger.Instance;
        set
        {
            field = value ?? NullLogger.Instance;
            _presenter.Logger = field;
        }
    }

    /// <summary>ログの接頭辞を取得または設定する（ロガーと一緒に設定する）。</summary>
    /// <value>接頭辞（例: <c>[Loupe]</c>）。 null または空白を設定すると既定値へ戻す。</value>
    /// <remarks>
    /// 本コントロールのログ定義（<see cref="LoupeLogMessage"/>）の接頭辞を設定し、<br/>
    /// 機能アセンブリのログ定義（コアと提示層で共有）へ適用する（全層のログが同じ接頭辞になる）。
    /// </remarks>
    public string? LogPrefix
    {
        get;
        set
        {
            field = value;
            _presenter.LogPrefix = value;
        }
    }

    /// <summary>ルーペの要求サイズ（DIP）と子要素の計測を行う。</summary>
    /// <param name="availableSize">親から提示された利用可能サイズ。</param>
    /// <returns>一辺が <see cref="LoupeOptions.RequestedSize"/> の正方形。</returns>
    /// <remarks>
    /// ルーペは一辺が <see cref="LoupeOptions.RequestedSize"/> の正方形であるため、自身の要求サイズを返す。<br/>
    /// 表示位置はホストが <see cref="ResolveLayout"/>（コアの計算）の結果で配置する（本コントロールは位置を持たない）。<br/>
    /// 子（図形キャンバス・ラベル要素）へは利用可能サイズを伝搬する。
    /// </remarks>
    protected override Size MeasureContent(Size availableSize)
    {
        var size = new Size(Options.RequestedSize, Options.RequestedSize);

        _shapes.Measure(size);

        foreach (var label in _labels)
        {
            label.Measure(size);
        }

        return size;
    }

    /// <summary>子（図形キャンバス・ラベル要素）を配置する。</summary>
    /// <param name="bounds">本コントロールへ割り当てられた矩形（ウィンドウ絶対座標・DIP）。</param>
    /// <remarks>
    /// <b>位置はコアが決める</b>: ラベルの配置は <c>LoupePresenter</c>（描画層）が<br/>
    /// 実寸から求めた矩形をそのまま使い、本クラスは要素を <c>Arrange</c> するだけである。<br/>
    /// 子の座標はウィンドウ絶対座標のため、親の絶対座標（<paramref name="bounds"/> の左上）を加算する。
    /// </remarks>
    protected override void ArrangeContent(Rect bounds)
    {
        // 図形のキャンバスは親領域全体を埋める
        _shapes.Arrange(bounds);

        // テキストは描画層が文言と基準点を渡し、要素として置くか画像として描くかは本層が決める
        // （表示サイズは要素の大きさ（ホストが描画層のレイアウト結果で配置したサイズ）である）
        // 実寸は配置（本ルート）と描画（OnPaintSurface）の両方で同じ値を使う必要があるため、同じ測定関数を渡す
        var plan = ResolvePlan(bounds.Size.Width);
        Logger.LogGeometry(
            bounds.Size.Width,
            bounds.Size.Height,
            plan.ClientPixelSize,
            plan.ClientToPixelScaling,
            prefix: LogPrefix);
        SyncLabels(plan.Label, bounds);
    }

    // ====================================================================
    // 1 フレーム分の描画計画（1 フレーム = 1 回だけ解決する）
    // ====================================================================

    /// <summary>描画計画を解決し、<see cref="DrawPlanResolver"/> を適用する（同じ入力では再解決しない）。</summary>
    /// <param name="displaySize">ルーペの一辺の表示サイズ（DIP）。</param>
    /// <returns>差し替え後の描画計画。</returns>
    /// <remarks>
    /// <b>配置と描画の両経路が本メソッドを通る</b>（配置は <see cref="ArrangeContent"/>、描画は <see cref="Paint"/>）。<br/>
    /// <b>1 フレーム 1 回の解決に留める</b>（キャッシュのキーと破棄は提示層の <see cref="LoupePresenter.GetDrawPlan"/> が単一所有する）。<br/>
    /// それ以外の入力（拡大中心・設定・外観・<see cref="DrawPlanResolver"/>）の変更は <see cref="InvalidatePlan"/> で破棄する。
    /// </remarks>
    private LoupeDrawPlan ResolvePlan(double displaySize)
    {
        ApplyCenterPointProvider();
        return _presenter.GetDrawPlan(displaySize, TextMeasure.Measure, DrawPlanResolver);
    }

    /// <summary>保持している描画計画を破棄する（次の解決で最新の状態を反映する）。</summary>
    private void InvalidatePlan() => _presenter.InvalidateDrawPlan();

    /// <summary>ラベル要素（背景 + テキスト）を配置指示へ同期し、親の絶対座標を基準に配置する。</summary>
    /// <param name="placement">配置するラベル（無い場合は null）。</param>
    /// <param name="bounds">本コントロールへ割り当てられた矩形（ウィンドウ絶対座標・DIP）。</param>
    /// <remarks>
    /// 余分な要素は親から外し、不足分は生成して子の末尾へ追加する（配置のたびに呼ばれる）。<br/>
    /// 子の座標はウィンドウ絶対座標のため、親の絶対座標（<paramref name="bounds"/> の左上）を加算する。
    /// </remarks>
    private void SyncLabels(LoupeLabelPlacement? placement, Rect bounds)
    {
        if (placement is not { } label)
        {
            while (_labels.Count > 0)
            {
                var last = _labels[^1];
                _labels.RemoveAt(_labels.Count - 1);
                Remove(last);
            }

            return;
        }

        while (_labels.Count > 1)
        {
            var last = _labels[^1];
            _labels.RemoveAt(_labels.Count - 1);
            Remove(last);
        }

        if (_labels.Count == 0)
        {
            var border = new Border().Child(new TextBlock());
            _labels.Add(border);
            Add(border);
        }

        Apply(_labels[0], label);
        _labels[0].Arrange(new Rect(
            bounds.X + label.DipRect.X, bounds.Y + label.DipRect.Y,
            label.DipRect.Width, label.DipRect.Height));
    }

    /// <summary>1 つのラベル要素の内容と体裁を配置指示に合わせる。</summary>
    /// <param name="border">更新する要素（背景）。</param>
    /// <param name="placement">配置指示（寸法は実寸を反映済み）。</param>
    /// <remarks>
    /// 本体は配置でサイズを確定するため、要素には内側余白と角丸だけを与える。<br/>
    /// <b>表示可否は本層が反映する</b>: 計画は表示可否（外観の <c>ShowCoordLabel</c>）でも指示を消さないため、<br/>
    /// 要素として置くかどうかを要素の <c>IsVisible</c> で表す。
    /// </remarks>
    private static void Apply(Border border, in LoupeLabelPlacement placement)
    {
        border.IsVisible = placement.IsVisible;
        border.Padding(placement.PaddingX, placement.PaddingY);
        border.CornerRadius(placement.CornerRadius);
        border.Background = placement.BackgroundColor.ToMewUIColor();

        if (border.Child is TextBlock text)
        {
            text.Text = placement.Text;
            text.FontSize = placement.FontSize;
            text.Foreground = placement.TextColor.ToMewUIColor();
        }
    }

    /// <summary>DPI の変更時に表示スケーリング係数を追従させる。</summary>
    /// <param name="oldDpi">変更前の DPI。</param>
    /// <param name="newDpi">変更後の DPI。</param>
    /// <remarks>
    /// モニター間の移動で DPI が変わっても物理ピクセル基準の見た目を保つため、<see cref="ClientToPixelScaling"/> を<br/>
    /// DPI から換算した値へ更新する（ホストが明示設定した値も DPI 変更時は上書きされる）。<br/>
    /// 換算規則は <see cref="DpiScaler.ToScaling"/>（コア）が単一所有する。<br/>
    /// ホストがスケーリングを明示する必要はない（DPI はコントロールが自動取得する）。
    /// </remarks>
    protected override void OnDpiChanged(uint oldDpi, uint newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        ClientToPixelScaling = DpiScaler.ToScaling(newDpi);
    }

    /// <summary>描画に使う実効倍率を解決し、保持値へも反映する。</summary>
    /// <param name="context">描画先のコンテキスト（DPI の取得元）。</param>
    /// <returns>描画に使うスケーリング係数（保持値へ反映済みの値）。</returns>
    /// <remarks>
    /// <b>描画先の DPI を正とする</b>: DPI の変更通知（<see cref="OnDpiChanged"/>）は<b>追加直後のコントロールへ届かない</b><br/>
    /// ことがあるが、描画先の DPI は描くたびに渡されるため古くならない。<br/>
    /// 解決した値は保持値へ書き戻す（拡大画像の物理ピクセルサイズの算出元を 1 つに保つ）。
    /// </remarks>
    internal double ApplyClientPixelScaling(IGraphicsContext context)
    {
        var resolved = DpiScaler.NormalizeScaling(context.DpiScale);

        if (resolved != ClientToPixelScaling)
        {
            ClientToPixelScaling = resolved;
        }

        return ClientToPixelScaling;
    }

    /// <summary>ルーペを描画する。</summary>
    /// <param name="context">描画先のコンテキスト（DIP 座標）。</param>
    /// <remarks>
    /// 描画計画（描画層が解決した幾何・外観・層の順序）を自 UI の公開プロパティから組み立てて描画層へ渡す<br/>
    /// （DIP → 物理ピクセルの換算は描画層が単一所有する）。<br/>
    /// <b>描く層とその順序は描画層が単一所有する</b>（<see cref="LoupeDrawPlan.Layers"/> の順に処理する）。<br/>
    /// <b>計画の座標は物理ピクセルである</b>: コンテキストの座標は DIP のため、計画をそのまま描くと<br/>
    /// 125% の環境では 1.25 倍の大きさになり、ルーペの矩形からはみ出す。<br/>
    /// そのため <c>1 / ClientToPixelScaling</c> の倍率を掛けてから描く（Avalonia 版の <c>PushTransform</c> と同じ規則）。<br/>
    /// 中心座標ラベルはテキストの実寸測定が必要なため本手順では描かず、<br/>
    /// 親パネルのラベル要素（<c>Border</c> + <c>TextBlock</c>）が表示する（要素は DIP で配置する）。
    /// </remarks>
    private void Paint(IGraphicsContext context)
    {
        ApplyClientPixelScaling(context);

        // 割り当て領域（DIP）を描画計画の基準にする（計画は DIP と物理ピクセルの両方を持つ）
        var displaySize = Bounds.Width > 0 ? Bounds.Width : RenderSize.Width;
        var plan = ResolvePlan(displaySize);

        // 物理ピクセル → DIP の倍率（計画の座標をそのまま描かない）
        var pixelToDip = 1.0 / DpiScaler.NormalizeScaling(plan.ClientToPixelScaling);

        try
        {
            context.Save();
            context.Scale(pixelToDip, pixelToDip);
            try
            {
                // 描画の手順（層の順序と描画 API への写し）は LoupePainter が単一所有する
                // （画像の結び付けは本コントロールが所有するものを渡す＝変換はソースが変わったときだけ）
                LoupePainter.Paint(context, Source, in plan, _images, DisplaySource, logger: Logger, logPrefix: LogPrefix);

                // ホストが付加情報（選択矩形の破線等）を描く入口（同じ座標系で描けるよう内側で通知する）
                Rendered?.Invoke(this, new LoupeRenderedEventArgs(context, plan));
            }
            finally
            {
                context.Restore();
            }
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 描画の例外はアプリを落とさずログへ記録する（描画面は中途半端な状態になりうるが、次の描画で復帰する）
            Logger.LogUpdateError(ex, prefix: LogPrefix);
        }
    }
}
