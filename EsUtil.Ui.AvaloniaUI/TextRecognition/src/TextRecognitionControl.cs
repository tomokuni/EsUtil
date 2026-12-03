using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Avalonia.Threading;
using EsUtil.Feature.TextRecognition.RapidOcr;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Ocr;
using EsUtil.Ui.AvaloniaUI.Interop;
using AvPen = Avalonia.Media.Pen;

namespace EsUtil.Ui.AvaloniaUI.TextRecognition;

/// <summary>画像を文字認識し、その結果を画像の上へ重ねて表示するコントロール（Avalonia UI 版）。</summary>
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
    private TextRecognitionSession _session;
    private TextRecognitionDrawPlan _plan = TextRecognitionDrawPlan.Empty;
    private EsReadOnlyBitmap? _source;
    private IBrush? _lineBrush;
    private IBrush? _selectionBrush;
    private IBrush? _textBrush;
    private IBrush? _borderBrush;

    /// <summary>文字認識のコントロールを初期化する。</summary>
    public TextRecognitionControl()
    {
        IsHitTestVisible = false;
        _session = CreateSession();
        RebuildBrushes();
    }

    /// <summary>結果・選択・計画が変わったときに発生する。</summary>
    public event EventHandler? Changed;

    /// <summary>認識と表示の状態を取得または設定する（ホストが共有する場合に差し替える）。</summary>
    /// <value>既定は本コントロール専用の状態。</value>
    /// <remarks><b>差し替えると購読を付け替える</b>（前の状態からの通知は受け取らない）。</remarks>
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
            ApplyAppearance();
            RefreshPlan();
        }
    }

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
            _session.Clear();
        }
    }

    /// <summary>画像の表示矩形（プレビューの座標・DIP）を取得または設定する。</summary>
    /// <value>既定は空（計画も空になる）。</value>
    public EsRect ImageDisplayRect
    {
        get => _session.ImageDisplayRect;
        set => _session.ImageDisplayRect = value;
    }

    /// <summary>指定するエンジンを取得または設定する。</summary>
    /// <value>既定は <see cref="TextRecognitionEngine.Auto"/>（OneOCR → RapidOCR → Windows の OCR の順に試す）。</value>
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
    /// <value>未認識の場合は null。</value>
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
    /// <value>既定は <see cref="TextRecognitionAppearance.Default"/>。</value>
    public TextRecognitionAppearance Appearance
    {
        get => _session.Appearance;
        set
        {
            _session.Appearance = value;
            ApplyAppearance();
        }
    }

    /// <summary>表示する計画を取得または設定する。</summary>
    /// <value>状態が変わると自動で更新される（明示的に差し替えることもできる）。</value>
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
    /// <exception cref="IOException">ファイルへ書けない場合。</exception>
    public void SaveForImage(string imagePath) => _session.SaveForImage(imagePath);

    /// <summary>コピーする文字列を求める（選択があればその範囲、無ければ全体）。</summary>
    /// <returns>コピーする文字列。 結果が無い場合は空文字。</returns>
    public string GetText() => _session.GetText();

    /// <summary>指定した取り出し方で文字列を求める。</summary>
    /// <param name="mode">取り出し方（行・1 行・表・語）。</param>
    /// <param name="clickPoint">語モードのときに対象の語を指す位置（元画像ピクセル）。</param>
    /// <returns>取り出した文字列。</returns>
    public string GetText(TextRecognitionMode mode, EsPointInt? clickPoint = null)
        => _session.GetText(mode, clickPoint);

    /// <summary>すべてを選択する。</summary>
    public void SelectAll() => _session.SelectAll();

    /// <summary>選択を解除する。</summary>
    public void ClearSelection() => _session.ClearSelection();

    /// <summary>押した位置から文字の選択を始める。</summary>
    /// <param name="displayPoint">表示座標（DIP）の位置。</param>
    /// <returns>文字の上だった場合は <see langword="true"/>（ホストはパンを行わない）。</returns>
    public bool BeginSelection(EsPoint displayPoint) => _session.BeginSelection(displayPoint);

    /// <summary>ドラッグ中の位置まで選択を広げる。</summary>
    /// <param name="displayPoint">表示座標（DIP）の位置。</param>
    public void ExtendSelection(EsPoint displayPoint) => _session.ExtendSelection(displayPoint);

    /// <summary>押した位置の語を選ぶ（ダブルクリック相当）。</summary>
    /// <param name="displayPoint">表示座標（DIP）の位置。</param>
    /// <returns>語を選べた場合は <see langword="true"/>。</returns>
    public bool SelectWordAt(EsPoint displayPoint) => _session.SelectWordAt(displayPoint);

    /// <summary>RapidOCR のモデルと DLL が揃っているかを取得する。</summary>
    /// <returns>揃っているかと、置き場所。</returns>
    public RapidOcrAssetStatus GetRapidOcrStatus() => _session.GetRapidOcrStatus();

    /// <summary>RapidOCR のモデルと DLL を取得する。</summary>
    /// <param name="progress">取得の進み具合（不要な場合は null）。</param>
    /// <param name="cancellationToken">処理の取り消し。</param>
    /// <returns>取得後の状態。</returns>
    public Task<RapidOcrAssetStatus> DownloadRapidOcrAsync(
        IProgress<RapidOcrDownloadProgress>? progress = null,
        CancellationToken cancellationToken = default)
        => _session.DownloadRapidOcrAsync(progress, cancellationToken);

    /// <summary>可用性を測り直す。</summary>
    /// <returns>測り直した可用性。</returns>
    public TextRecognitionAvailability RefreshAvailability() => _session.RefreshAvailability();

    /// <inheritdoc />
    public TextRecognitionTextMetrics Measure(string text, double fontSize)
        => TextRecognitionTextMeasurer.Instance.Measure(text, fontSize);

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        base.Render(context);

        if (_plan.Lines.IsDefaultOrEmpty)
        {
            return;
        }

        // 行の下地 → 選択 → 枠線 → 文字（順序は TextRecognitionDrawPlan が定める外部仕様）
        if (_lineBrush is { } line)
        {
            foreach (var text in _plan.Lines)
            {
                context.FillRectangle(line, text.Bounds.ToAvaloniaRect());
            }
        }

        if (_selectionBrush is { } selection)
        {
            foreach (var rect in _plan.SelectionRects)
            {
                context.FillRectangle(selection, rect.ToAvaloniaRect());
            }
        }

        if (_borderBrush is { } border && _plan.BorderThickness > 0)
        {
            var pen = new AvPen(border, _plan.BorderThickness);
            foreach (var text in _plan.Lines)
            {
                context.DrawRectangle(null, pen, text.Bounds.ToAvaloniaRect());
            }
        }

        if (_textBrush is not { } foreground)
        {
            return;
        }

        foreach (var text in _plan.Lines)
        {
            if (string.IsNullOrEmpty(text.Text))
            {
                continue;
            }

            // 実測（Measurer）と同じレイアウトで描く（測った位置と描いた位置を一致させる）
            using var layout = new TextLayout(
                text.Text,
                TextRecognitionTextMeasurer.Typeface,
                text.FontSize,
                foreground,
                TextAlignment.Left,
                TextWrapping.NoWrap,
                TextTrimming.CharacterEllipsis,
                maxWidth: Math.Max(1, text.Bounds.Width),
                maxHeight: Math.Max(1, text.Bounds.Height));

            using (context.PushClip(text.Bounds.ToAvaloniaRect()))
            {
                layout.Draw(context, new Avalonia.Point(text.TextX, text.TextY));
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
    /// <param name="sender">送信元。</param>
    /// <param name="e">イベントの引数。</param>
    /// <remarks>
    /// <b>認識は背景で終わる</b>: 結果の通知は認識したスレッドから来るため、UI の要素へ触る前に
    /// UI スレッドへ移す（移さないと「別のスレッドが所有している」例外になる。 実測 2026-12-03）。
    /// </remarks>
    private void OnSessionChanged(object? sender, EventArgs e)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            RefreshPlan();
            return;
        }

        Dispatcher.UIThread.Post(RefreshPlan);
    }

    /// <summary>計画を作り直して再描画を予約する。</summary>
    private void RefreshPlan()
    {
        _plan = _session.ResolvePlan();
        InvalidateVisual();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>外観からブラシを作り直す。</summary>
    private void ApplyAppearance()
    {
        var appearance = _session.Appearance;
        _lineBrush = new SolidColorBrush(appearance.LineBackgroundColor.ToAvaloniaColor());
        _selectionBrush = new SolidColorBrush(appearance.SelectionColor.ToAvaloniaColor());
        _textBrush = new SolidColorBrush(appearance.TextColor.ToAvaloniaColor());
        _borderBrush = new SolidColorBrush(appearance.BorderColor.ToAvaloniaColor());
        InvalidateVisual();
    }

    /// <summary>外観からブラシを作り直す。</summary>
    private void RebuildBrushes() => ApplyAppearance();
}
