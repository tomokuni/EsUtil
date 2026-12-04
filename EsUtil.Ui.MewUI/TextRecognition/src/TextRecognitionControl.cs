using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using Aprillz.MewUI.Text;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Ocr;
using EsUtil.Ui.MewUI.Interop;

namespace EsUtil.Ui.MewUI.TextRecognition;

/// <summary>画像を文字認識し、その結果を画像の上へ重ねて表示するコントロール（MewUI 版）。</summary>
/// <remarks>
/// <b>認識も表示も本コントロールが行う</b>: ホストは画像（<see cref="Source"/>）と、画像の表示矩形
/// （<see cref="ImageDisplayRect"/>）を設定し、<see cref="RecognizeAsync"/> を呼ぶだけでよい。<br/>
/// <b>判断と計算はコアが持つ</b>: エンジンの生成は <see cref="Factory"/>（<see cref="ITextRecognizerFactory"/>。
/// ホストが渡す）、前処理・行の組み立ては <see cref="TextRecognitionCore"/>、選択の範囲と描画計画は
/// <see cref="TextRecognitionPresenter"/>（`EsUtil.Feature.TextRecognition.Core`）が単一所有する。 本クラスは
/// 描画 API への写像と、入力の転送だけを行う。<br/>
/// <b>文字はコアが決めた位置（TextX / TextY）から描く</b>（UI 側で中央へ寄せると選択の矩形とずれる）。
/// </remarks>
public sealed class TextRecognitionControl : Control, ITextRecognitionTextMeasurer
{
    /// <summary>レイアウトのキャッシュ（文字列・大きさ・DPI ごとに 1 つ）。</summary>
    private static readonly Dictionary<(string Text, double FontSize, uint Dpi), ITextLayout> s_layouts = [];

    /// <summary>キャッシュに保持するレイアウトの上限。</summary>
    private const int CacheLimit = 128;

    private readonly TextRecognitionPresenter _presentation;
    private TextRecognitionCore? _core;
    private ITextRecognizerFactory? _factory;
    private TextRecognitionDrawPlan _plan = TextRecognitionDrawPlan.Empty;
    private EsReadOnlyBitmap? _source;

    /// <summary>文字認識のコントロールを初期化する（エンジンはホストが設定する）。</summary>
    public TextRecognitionControl()
        : this(null)
    {
    }

    /// <summary>文字認識のコントロールを初期化する。</summary>
    /// <param name="factory">エンジンを選ぶ仕組み（ホストが渡す）。 null の場合は認識できない。</param>
    public TextRecognitionControl(ITextRecognizerFactory? factory)
    {
        IsHitTestVisible = false;
        _presentation = new TextRecognitionPresenter { Measurer = this };
        _presentation.Changed += OnPresentationChanged;
        Factory = factory;
    }

    /// <summary>結果・選択・計画が変わったときに発生する。</summary>
    public event EventHandler? Changed;

    /// <summary>エンジンを選ぶ仕組みを取得または設定する（ホストが渡す）。</summary>
    /// <value>null の場合は認識できない（表示だけを行う）。</value>
    /// <remarks><b>本コントロールはエンジンの実装を作らない</b>（OneOCR / RapidOCR の実装は EsUtil の Engines が持つ）。</remarks>
    public ITextRecognizerFactory? Factory
    {
        get => _factory;
        set
        {
            if (ReferenceEquals(_factory, value))
            {
                return;
            }

            _factory = value;
            _core = value is null ? null : new TextRecognitionCore(value);
        }
    }

    /// <summary>表示の状態（結果・選択・表示矩形・実測・描画計画）を取得する。</summary>
    public TextRecognitionPresenter Presentation => _presentation;

    /// <summary>認識する画像を取得または設定する。</summary>
    /// <value>null の場合は認識しない。 破棄は設定した側が行う。</value>
    /// <remarks>差し替えると前の結果と選択を捨てる（結果は画像に属する）。</remarks>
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
            _presentation.Clear();
        }
    }

    /// <summary>画像の表示矩形（プレビューの座標・DIP）を取得または設定する。</summary>
    public EsRect ImageDisplayRect
    {
        get => _presentation.ImageDisplayRect;
        set => _presentation.ImageDisplayRect = value;
    }

    /// <summary>指定するエンジンを取得または設定する。</summary>
    public TextRecognitionEngine Engine
    {
        get => _core?.Engine ?? TextRecognitionEngine.Auto;
        set
        {
            if (_core is not null)
            {
                _core.Engine = value;
            }
        }
    }

    /// <summary>実際に使うエンジンを取得する。</summary>
    public TextRecognitionEngine ActiveEngine => _core?.ActiveEngine ?? TextRecognitionEngine.Auto;

    /// <summary>実際に使うエンジンの表示名を取得する。</summary>
    public string ActiveEngineName
        => _core?.ActiveEngineName ?? TextRecognitionEngines.GetDisplayName(TextRecognitionEngine.Auto);

    /// <summary>認識を実行できるかどうかを取得する。</summary>
    public bool IsAvailable => _core?.Availability.IsAvailable ?? false;

    /// <summary>認識した結果を取得する。</summary>
    public TextRecognitionDocument? Document => _presentation.Document;

    /// <summary>認識した結果を持っているかどうかを取得する。</summary>
    public bool HasDocument => _presentation.HasDocument;

    /// <summary>選択の範囲を取得または設定する。</summary>
    public TextRecognitionTextRange? Selection
    {
        get => _presentation.Selection;
        set => _presentation.Selection = value;
    }

    /// <summary>重ね表示の外観を取得または設定する。</summary>
    public TextRecognitionAppearance Appearance
    {
        get => _presentation.Appearance;
        set => _presentation.Appearance = value;
    }

    /// <summary>表示する計画を取得または設定する。</summary>
    public TextRecognitionDrawPlan Plan
    {
        get => _plan;
        set
        {
            _plan = value ?? TextRecognitionDrawPlan.Empty;
            InvalidateVisual();
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>画像を文字認識し、結果を重ねて表示する。</summary>
    /// <param name="cancellationToken">処理の取り消し。</param>
    /// <returns>認識結果。 実行できない・認識できなかった場合は null。</returns>
    /// <exception cref="InvalidOperationException"><see cref="Source"/> または <see cref="Factory"/> が設定されていない場合。</exception>
    public async Task<TextRecognitionDocument?> RecognizeAsync(CancellationToken cancellationToken = default)
    {
        if (_source is not { } image)
        {
            throw new InvalidOperationException("認識する画像（Source）が設定されていません。");
        }

        var core = _core ?? throw new InvalidOperationException(
            "エンジンを選ぶ仕組み（Factory）が設定されていません。");

        var document = await core.RecognizeAsync(image, TextRecognitionMode.Region, cancellationToken)
            .ConfigureAwait(true);
        _presentation.SetDocument(document);
        return document;
    }

    /// <summary>保存済みの結果を読み込む。</summary>
    /// <param name="imagePath">元画像のパス。</param>
    /// <returns>読み込めた場合は <see langword="true"/>。</returns>
    public bool TryLoadForImage(string imagePath)
    {
        if (_core is null || !_core.TryLoadForImage(imagePath, out var document))
        {
            return false;
        }

        _presentation.SetDocument(document);
        return true;
    }

    /// <summary>結果を保存する。</summary>
    /// <param name="imagePath">元画像のパス。</param>
    /// <exception cref="InvalidOperationException">結果またはエンジンが設定されていない場合。</exception>
    /// <exception cref="IOException">ファイルへ書けない場合。</exception>
    public void SaveForImage(string imagePath)
    {
        var core = _core ?? throw new InvalidOperationException(
            "エンジンを選ぶ仕組み（Factory）が設定されていません。");
        var document = _presentation.Document
            ?? throw new InvalidOperationException("保存する結果がありません。");
        core.SaveForImage(imagePath, document);
    }

    /// <summary>コピーする文字列を求める（選択があればその範囲、無ければ全体）。</summary>
    /// <returns>コピーする文字列。 結果が無い場合は空文字。</returns>
    public string GetText() => _presentation.GetText();

    /// <summary>指定した取り出し方で文字列を求める。</summary>
    /// <param name="mode">取り出し方（行・1 行・表・語）。</param>
    /// <param name="clickPoint">語モードのときに対象の語を指す位置（元画像ピクセル）。</param>
    /// <returns>取り出した文字列。</returns>
    public string GetText(TextRecognitionMode mode, EsPointInt? clickPoint = null)
        => _presentation.GetText(mode, clickPoint);

    /// <summary>すべてを選択する。</summary>
    public void SelectAll() => _presentation.SelectAll();

    /// <summary>選択を解除する。</summary>
    public void ClearSelection() => _presentation.ClearSelection();

    /// <summary>押した位置から文字の選択を始める。</summary>
    /// <param name="displayPoint">表示座標（DIP）の位置。</param>
    /// <returns>文字の上だった場合は <see langword="true"/>（ホストはパンを行わない）。</returns>
    public bool BeginSelection(EsPoint displayPoint) => _presentation.BeginSelection(displayPoint);

    /// <summary>ドラッグ中の位置まで選択を広げる。</summary>
    /// <param name="displayPoint">表示座標（DIP）の位置。</param>
    public void ExtendSelection(EsPoint displayPoint) => _presentation.ExtendSelection(displayPoint);

    /// <summary>押した位置の語を選ぶ（ダブルクリック相当）。</summary>
    /// <param name="displayPoint">表示座標（DIP）の位置。</param>
    /// <returns>語を選べた場合は <see langword="true"/>。</returns>
    public bool SelectWordAt(EsPoint displayPoint) => _presentation.SelectWordAt(displayPoint);

    /// <summary>可用性を測り直す。</summary>
    /// <returns>測り直した可用性。</returns>
    public TextRecognitionAvailability RefreshAvailability()
        => _core?.RefreshAvailability() ?? TextRecognitionAvailability.Unavailable();

    /// <inheritdoc />
    public TextRecognitionTextMetrics Measure(string text, double fontSize)
        => TextRecognitionTextMeasurer.Instance.Measure(text, fontSize);

    /// <inheritdoc />
    protected override Size MeasureContent(Size availableSize) => Size.Empty;

    /// <inheritdoc />
    protected override void OnRender(IGraphicsContext context)
    {
        if (_plan.Lines.IsDefaultOrEmpty)
        {
            return;
        }

        context.Save();
        // 描画コンテキストはウィンドウ絶対座標であるため、自領域の左上へ原点を移す
        context.Translate(Bounds.X, Bounds.Y);
        try
        {
            PaintTo(context);
        }
        finally
        {
            context.Restore();
        }
    }

    /// <summary>自領域の左上を原点として計画を描く。</summary>
    /// <param name="context">描画先。</param>
    /// <remarks>
    /// <b>描画だけを切り出す</b>: コントロールをウィンドウへ載せずに画素を検証できるようにするため、
    /// <see cref="OnRender"/> からもテストからも本メソッドを呼ぶ。
    /// </remarks>
    internal void PaintTo(IGraphicsContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (_plan.Lines.IsDefaultOrEmpty)
        {
            return;
        }

        // 実測と描画で同じ DPI を使う（文字の実寸は DPI で変わる）
        TextRecognitionTextMeasurer.Dpi = (uint)Math.Round(context.DpiScale * 96);

        // 行の下地 → 選択 → 枠線 → 文字（順序は TextRecognitionDrawPlan が定める外部仕様）
        var appearance = _presentation.Appearance;
        var line = appearance.LineBackgroundColor.ToMewUIColor();
        var selection = appearance.SelectionColor.ToMewUIColor();
        var border = appearance.BorderColor.ToMewUIColor();
        var text = appearance.TextColor.ToMewUIColor();

        foreach (var item in _plan.Lines)
        {
            context.FillRectangle(item.Bounds.ToMewUIRect(), line);
        }

        foreach (var rect in _plan.SelectionRects)
        {
            context.FillRectangle(rect.ToMewUIRect(), selection);
        }

        if (_plan.BorderThickness > 0)
        {
            foreach (var item in _plan.Lines)
            {
                context.DrawRectangle(item.Bounds.ToMewUIRect(), border, _plan.BorderThickness);
            }
        }

        foreach (var item in _plan.Lines)
        {
            if (string.IsNullOrEmpty(item.Text))
            {
                continue;
            }

            var layout = ResolveLayout(context, item.Text, item.FontSize);
            var options = new TextDrawOptions { Foreground = text };

            // コアが決めた位置（実測した文字の上端）から描く
            context.Save();
            context.IntersectClip(item.Bounds.ToMewUIRect());
            try
            {
                context.Text.Draw(layout, new Point(item.TextX, item.TextY), in options);
            }
            finally
            {
                context.Restore();
            }
        }
    }

    /// <summary>状態の変化を計画へ反映する（UI スレッドへ移す）。</summary>
    /// <remarks>
    /// <b>認識は背景で終わる</b>: 結果の通知は認識したスレッドから来るため、UI の要素へ触る前に
    /// UI スレッドへ移す（移さないと「別のスレッドが所有している」例外になる。 実測 2026-12-03）。
    /// </remarks>
    private void OnPresentationChanged(object? sender, EventArgs e)
    {
        if (!Application.IsRunning)
        {
            // アプリがまだ初期化されていない（ウィンドウを作る前・単体テスト）場合はその場で反映する
            RefreshPlan();
            return;
        }

        if (Application.Current is not { } application || application.Dispatcher is not { } dispatcher)
        {
            RefreshPlan();
            return;
        }

        if (dispatcher.IsOnUIThread)
        {
            RefreshPlan();
            return;
        }

        dispatcher.BeginInvoke(RefreshPlan);
    }

    /// <summary>計画を作り直して再描画を予約する。</summary>
    private void RefreshPlan()
    {
        _plan = _presentation.ResolveDrawPlan();
        InvalidateVisual();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>文字列と大きさに対応するレイアウトを取得する（初回だけ生成する）。</summary>
    /// <param name="context">描画先のコンテキスト（DPI の取得元）。</param>
    /// <param name="text">描画するテキスト。</param>
    /// <param name="fontSize">フォントサイズ（DIP）。</param>
    /// <returns>レイアウト。</returns>
    /// <remarks><b>実測と同じ組版を使う</b>（<see cref="TextRecognitionTextMeasurer.CreateLayout"/> が唯一の入口）。</remarks>
    private static ITextLayout ResolveLayout(IGraphicsContext context, string text, double fontSize)
    {
        var dpi = (uint)Math.Round(context.DpiScale * 96);
        var key = (text, fontSize, dpi);
        if (s_layouts.TryGetValue(key, out var cached))
        {
            return cached;
        }

        if (s_layouts.Count >= CacheLimit)
        {
            s_layouts.Clear();
        }

        var layout = TextRecognitionTextMeasurer.CreateLayout(text, fontSize, dpi);
        s_layouts[key] = layout;
        return layout;
    }
}
