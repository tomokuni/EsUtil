using EsUtil.Feature.TextRecognition.RapidOcr;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Ocr;
using EsUtil.Ui.WinUI3.Interop;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;

namespace EsUtil.Ui.WinUI3.TextRecognition;

/// <summary>画像を文字認識し、その結果を画像の上へ重ねて表示するコントロール（WinUI 3 版）。</summary>
/// <remarks>
/// <b>認識も表示も本コントロールが行う</b>: ホストは画像（<see cref="Source"/>）と、画像の表示矩形
/// （<see cref="ImageDisplayRect"/>）を設定し、<see cref="RecognizeAsync"/> を呼ぶだけでよい。<br/>
/// <b>判断と計算はコアが持つ</b>: エンジンの選択・前処理・行の組み立て・選択の範囲・描画計画は
/// <see cref="TextRecognitionSession"/>（`EsUtil.Feature.TextRecognition.Core`）が単一所有する。 本クラスは
/// XAML の要素への写像と、入力の転送だけを行う。<br/>
/// <b>並べる順序は <see cref="TextRecognitionShapePlan"/> が単一所有する</b>（4 つの UI 版で重なり方を揃える）。
/// </remarks>
public sealed partial class TextRecognitionControl : Canvas, ITextRecognitionTextMeasurer
{
    private TextRecognitionSession _session;
    private TextRecognitionDrawPlan _plan = TextRecognitionDrawPlan.Empty;
    private EsReadOnlyBitmap? _source;
    private readonly SolidColorBrush _lineBrush = new(Colors.Transparent);
    private readonly SolidColorBrush _selectionBrush = new(Colors.Transparent);
    private readonly SolidColorBrush _textBrush = new(Colors.Transparent);
    private readonly SolidColorBrush _borderBrush = new(Colors.Transparent);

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
            RebuildBrushes();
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
        set
        {
            _session.Appearance = value;
            RebuildBrushes();
        }
    }

    /// <summary>表示する計画を取得または設定する。</summary>
    public TextRecognitionDrawPlan Plan
    {
        get => _plan;
        set
        {
            _plan = value ?? TextRecognitionDrawPlan.Empty;
            Rebuild();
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
    private void OnSessionChanged(object? sender, EventArgs e) => _ = DispatcherQueue.TryEnqueue(RefreshPlan);

    /// <summary>計画を作り直す。</summary>
    private void RefreshPlan()
    {
        _plan = _session.ResolvePlan();
        Rebuild();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>外観からブラシを作り直す。</summary>
    private void RebuildBrushes()
    {
        var appearance = _session.Appearance;
        _lineBrush.Color = appearance.LineBackgroundColor.ToWinUIColor();
        _selectionBrush.Color = appearance.SelectionColor.ToWinUIColor();
        _textBrush.Color = appearance.TextColor.ToWinUIColor();
        _borderBrush.Color = appearance.BorderColor.ToWinUIColor();
        Rebuild();
    }

    /// <summary>計画の要素を並べ直す。</summary>
    private void Rebuild()
    {
        Children.Clear();

        foreach (var shape in TextRecognitionShapePlan.Resolve(_plan))
        {
            Children.Add(shape.Kind switch
            {
                TextRecognitionShapeKind.LineBackground => CreateRect(shape.Bounds, _lineBrush, stroke: null, 0),
                TextRecognitionShapeKind.Selection => CreateRect(shape.Bounds, _selectionBrush, stroke: null, 0),
                TextRecognitionShapeKind.Border => CreateRect(shape.Bounds, fill: null, _borderBrush, _plan.BorderThickness),
                _ => CreateText(shape, _textBrush),
            });
        }
    }

    /// <summary>文字の要素を作る（コアが決めた位置から描く）。</summary>
    /// <param name="shape">文字の要素。</param>
    /// <param name="foreground">文字の色。</param>
    /// <returns>配置済みの文字。</returns>
    private static TextBlock CreateText(TextRecognitionShape shape, Brush foreground)
    {
        var text = new TextBlock
        {
            Text = shape.Text,
            FontSize = shape.FontSize,
            Foreground = foreground,
            TextWrapping = TextWrapping.NoWrap,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Width = Math.Max(0, shape.Bounds.Width),
        };

        SetLeft(text, shape.TextX);
        SetTop(text, shape.TextY);
        return text;
    }

    /// <summary>1 つの矩形の図形を作る。</summary>
    /// <param name="rect">配置する矩形（表示座標）。</param>
    /// <param name="fill">塗るブラシ（塗らない場合は null）。</param>
    /// <param name="stroke">枠線のブラシ（描かない場合は null）。</param>
    /// <param name="thickness">枠線の太さ（DIP）。</param>
    /// <returns>配置済みの矩形。</returns>
    private static Rectangle CreateRect(EsRect rect, Brush? fill, Brush? stroke, double thickness)
    {
        var shape = new Rectangle
        {
            Width = Math.Max(0, rect.Width),
            Height = Math.Max(0, rect.Height),
            Fill = fill,
            Stroke = stroke,
            StrokeThickness = thickness,
        };

        SetLeft(shape, rect.X);
        SetTop(shape, rect.Y);
        return shape;
    }
}
