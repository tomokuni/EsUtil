using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using Aprillz.MewUI.Text;
using EsUtil.Feature.TextRecognition.RapidOcr;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Ocr;
using EsUtil.Ui.MewUI.Interop;

namespace EsUtil.Ui.MewUI.TextRecognition;

/// <summary>画像を文字認識し、その結果を画像の上へ重ねて表示するコントロール（MewUI 版）。</summary>
/// <remarks>
/// <b>認識も表示も本コントロールが行う</b>: ホストは画像（<see cref="Source"/>）と、画像の表示矩形
/// （<see cref="ImageDisplayRect"/>）を設定し、<see cref="RecognizeAsync"/> を呼ぶだけでよい。<br/>
/// <b>判断と計算はコアが持つ</b>: エンジンの選択・前処理・行の組み立て・選択の範囲・描画計画は
/// <see cref="TextRecognitionSession"/>（`EsUtil.Feature.TextRecognition.Core`）が単一所有する。 本クラスは
/// 描画 API への写像と、入力の転送だけを行う。<br/>
/// <b>文字はコアが決めた位置（TextX / TextY）から描く</b>（UI 側で中央へ寄せると選択の矩形とずれる）。
/// </remarks>
public sealed class TextRecognitionControl : Control, ITextRecognitionTextMeasurer
{
    /// <summary>レイアウトのキャッシュ（文字列・大きさ・DPI ごとに 1 つ）。</summary>
    private static readonly Dictionary<(string Text, double FontSize, uint Dpi), ITextLayout> s_layouts = [];

    /// <summary>キャッシュに保持するレイアウトの上限。</summary>
    private const int CacheLimit = 128;

    private TextRecognitionSession _session;
    private TextRecognitionDrawPlan _plan = TextRecognitionDrawPlan.Empty;
    private EsReadOnlyBitmap? _source;

    /// <summary>文字認識のコントロールを初期化する。</summary>
    public TextRecognitionControl()
    {
        IsHitTestVisible = false;
        _session = CreateSession();
    }

    /// <summary>結果・選択・計画が変わったときに発生する。</summary>
    public event EventHandler? Changed;

    /// <summary>認識と表示の状態を取得または設定する（ホストが共有する場合に差し替える）。</summary>
    public TextRecognitionSession Session
    {
        get => _session;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (ReferenceEquals(_session, value))
            {
                return;
            }

            _session.Changed -= OnSessionChanged;
            _session = value;
            _session.Changed += OnSessionChanged;
            _session.Measurer ??= this;
            RefreshPlan();
        }
    }

    /// <summary>認識する画像を取得または設定する。</summary>
    /// <value>null の場合は認識しない。 破棄は設定した側が行う。</value>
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
            _session.Clear();
        }
    }

    /// <summary>画像の表示矩形（プレビューの座標・DIP）を取得または設定する。</summary>
    public EsRect ImageDisplayRect
    {
        get => _session.ImageDisplayRect;
        set => _session.ImageDisplayRect = value;
    }

    /// <summary>指定するエンジンを取得または設定する。</summary>
    public TextRecognitionEngine Engine
    {
        get => _session.Engine;
        set => _session.Engine = value;
    }

    /// <summary>実際に使うエンジンを取得する。</summary>
    public TextRecognitionEngine ActiveEngine => _session.ActiveEngine;

    /// <summary>実際に使うエンジンの表示名を取得する。</summary>
    public string ActiveEngineName => _session.ActiveEngineName;

    /// <summary>認識を実行できるかどうかを取得する。</summary>
    public bool IsAvailable => _session.IsAvailable;

    /// <summary>認識した結果を取得する。</summary>
    public TextRecognitionDocument? Document => _session.Document;

    /// <summary>認識した結果を持っているかどうかを取得する。</summary>
    public bool HasDocument => _session.HasDocument;

    /// <summary>選択の範囲を取得または設定する。</summary>
    public TextRecognitionTextRange? Selection
    {
        get => _session.Selection;
        set => _session.Selection = value;
    }

    /// <summary>重ね表示の外観を取得または設定する。</summary>
    public TextRecognitionAppearance Appearance
    {
        get => _session.Appearance;
        set => _session.Appearance = value;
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
    /// <exception cref="InvalidOperationException"><see cref="Source"/> が設定されていない場合。</exception>
    public Task<TextRecognitionDocument?> RecognizeAsync(CancellationToken cancellationToken = default)
    {
        if (_source is not { } image)
        {
            throw new InvalidOperationException("認識する画像（Source）が設定されていません。");
        }

        return _session.RecognizeAsync(image, TextRecognitionMode.Region, cancellationToken);
    }

    /// <summary>保存済みの結果を読み込む。</summary>
    /// <param name="imagePath">元画像のパス。</param>
    /// <returns>読み込めた場合は <see langword="true"/>。</returns>
    public bool TryLoadForImage(string imagePath) => _session.TryLoadForImage(imagePath);

    /// <summary>結果を保存する。</summary>
    /// <param name="imagePath">元画像のパス。</param>
    public void SaveForImage(string imagePath) => _session.SaveForImage(imagePath);

    /// <summary>コピーする文字列を求める（選択があればその範囲、無ければ全体）。</summary>
    public string GetText() => _session.GetText();

    /// <summary>指定した取り出し方で文字列を求める。</summary>
    public string GetText(TextRecognitionMode mode, EsPointInt? clickPoint = null)
        => _session.GetText(mode, clickPoint);

    /// <summary>すべてを選択する。</summary>
    public void SelectAll() => _session.SelectAll();

    /// <summary>選択を解除する。</summary>
    public void ClearSelection() => _session.ClearSelection();

    /// <summary>押した位置から文字の選択を始める。</summary>
    public bool BeginSelection(EsPoint displayPoint) => _session.BeginSelection(displayPoint);

    /// <summary>ドラッグ中の位置まで選択を広げる。</summary>
    public void ExtendSelection(EsPoint displayPoint) => _session.ExtendSelection(displayPoint);

    /// <summary>押した位置の語を選ぶ（ダブルクリック相当）。</summary>
    public bool SelectWordAt(EsPoint displayPoint) => _session.SelectWordAt(displayPoint);

    /// <summary>RapidOCR のモデルと DLL が揃っているかを取得する。</summary>
    public RapidOcrAssetStatus GetRapidOcrStatus() => _session.GetRapidOcrStatus();

    /// <summary>RapidOCR のモデルと DLL を取得する。</summary>
    public Task<RapidOcrAssetStatus> DownloadRapidOcrAsync(
        IProgress<RapidOcrDownloadProgress>? progress = null,
        CancellationToken cancellationToken = default)
        => _session.DownloadRapidOcrAsync(progress, cancellationToken);

    /// <summary>可用性を測り直す。</summary>
    public TextRecognitionAvailability RefreshAvailability() => _session.RefreshAvailability();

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
        var line = _session.Appearance.LineBackgroundColor.ToMewUIColor();
        var selection = _session.Appearance.SelectionColor.ToMewUIColor();
        var border = _session.Appearance.BorderColor.ToMewUIColor();
        var text = _session.Appearance.TextColor.ToMewUIColor();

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

    /// <summary>本コントロール専用の状態を作る。</summary>
    /// <returns>文字認識の状態。</returns>
    private TextRecognitionSession CreateSession()
    {
        var session = new TextRecognitionSession(new TextRecognitionCore(new TextRecognizerFactory()))
        {
            Measurer = this,
        };
        session.Changed += OnSessionChanged;
        return session;
    }

    /// <summary>状態の変化を計画へ反映する（UI スレッドへ移す）。</summary>
    /// <remarks>
    /// <b>認識は背景で終わる</b>: 結果の通知は認識したスレッドから来るため、UI の要素へ触る前に
    /// UI スレッドへ移す（移さないと「別のスレッドが所有している」例外になる。 実測 2026-12-03）。
    /// </remarks>
    private void OnSessionChanged(object? sender, EventArgs e)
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
        _plan = _session.ResolvePlan();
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
