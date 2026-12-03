using EsUtil.Feature.TextRecognition.RapidOcr;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Ocr;

namespace EsUtil.Feature.TextRecognition;

/// <summary>画像 1 枚の文字認識と、その結果の表示・選択・コピーをまとめて扱う（UI 非依存の窓口）。</summary>
/// <remarks>
/// <b>UI は本クラスを持つだけにする</b>: 認識の指示・結果の取得・選択の計算・表示する計画の解決は本クラスが行う。
/// UI コントロール（<c>EsUtil.Ui.&lt;UI&gt;.TextRecognition</c>）は、本クラスを包んで描画と入力の転送だけを行う。<br/>
/// <b>文字の実寸は UI が測る</b>（<see cref="Measurer"/>。 描画に使う文字の仕組みで測らないと、重ねた文字と
/// 選択の範囲がずれる）。<br/>
/// <b>結果は画像に属する</b>: 画像を差し替えたら <see cref="Clear"/> を呼び、結果と選択を捨てる。
/// </remarks>
public sealed class TextRecognitionSession
{
    private readonly TextRecognitionCore _core;
    private TextRecognitionAppearance _appearance = TextRecognitionAppearance.Default;
    private TextRecognitionTextRange? _selection;
    private TextRecognitionTextMap? _map;

    /// <summary>文字認識の窓口を初期化する。</summary>
    /// <param name="core">認識を実行する窓口。</param>
    /// <param name="appearance">重ね表示の外観。 null の場合は <see cref="TextRecognitionAppearance.Default"/>。</param>
    /// <exception cref="ArgumentNullException"><paramref name="core"/> が null の場合。</exception>
    public TextRecognitionSession(TextRecognitionCore core, TextRecognitionAppearance? appearance = null)
    {
        ArgumentNullException.ThrowIfNull(core);
        _core = core;
        _appearance = (appearance ?? TextRecognitionAppearance.Default).Normalize();
    }

    /// <summary>結果・選択・計画が変わったときに発生する。</summary>
    /// <remarks>UI は購読して再描画を予約する（本クラスは描画を知らない）。</remarks>
    public event EventHandler? Changed;

    /// <summary>認識を実行する窓口を取得する。</summary>
    public TextRecognitionCore Core => _core;

    /// <summary>指定するエンジンを取得または設定する。</summary>
    /// <value>既定は <see cref="TextRecognitionEngine.Auto"/>。</value>
    public TextRecognitionEngine Engine
    {
        get => _core.Engine;
        set
        {
            if (_core.Engine == value)
            {
                return;
            }

            _core.Engine = value;
            OnChanged();
        }
    }

    /// <summary>実際に使うエンジンを取得する。</summary>
    public TextRecognitionEngine ActiveEngine => _core.ActiveEngine;

    /// <summary>実際に使うエンジンの表示名を取得する。</summary>
    public string ActiveEngineName => _core.ActiveEngineName;

    /// <summary>使えるエンジンと、使える言語を取得する。</summary>
    public TextRecognitionAvailability Availability => _core.Availability;

    /// <summary>認識を実行できるかどうかを取得する。</summary>
    public bool IsAvailable => Availability.IsAvailable;

    /// <summary>重ね表示の外観を取得または設定する。</summary>
    /// <value>既定は <see cref="TextRecognitionAppearance.Default"/>。 設定した値は安全域へ補正する。</value>
    public TextRecognitionAppearance Appearance
    {
        get => _appearance;
        set
        {
            var normalized = (value ?? TextRecognitionAppearance.Default).Normalize();
            if (_appearance == normalized)
            {
                return;
            }

            _appearance = normalized;
            OnChanged();
        }
    }

    /// <summary>文字の実寸を測る仕組みを取得または設定する（UI が設定する）。</summary>
    /// <value>null の場合は文字数で按分した近似を使う（選択の枠が字幅とわずかにずれる）。</value>
    public ITextRecognitionTextMeasurer? Measurer
    {
        get;
        set
        {
            field = value;
            OnChanged();
        }
    }

    /// <summary>画像の表示矩形（プレビューの座標・DIP）を取得または設定する。</summary>
    /// <value>既定は空（幅・高さが 0）。 表示できない場合は計画も空になる。</value>
    public EsRect ImageDisplayRect
    {
        get;
        set
        {
            field = value;
            OnChanged();
        }
    }

    /// <summary>認識した結果を取得する。</summary>
    /// <value>未認識の場合は null。</value>
    public TextRecognitionDocument? Document { get; private set; }

    /// <summary>結果を持っているかどうかを取得する。</summary>
    public bool HasDocument => Document is not null;

    /// <summary>選択の範囲を取得または設定する。</summary>
    /// <value>選択が無い場合は null。</value>
    public TextRecognitionTextRange? Selection
    {
        get => _selection;
        set
        {
            _selection = value;
            OnChanged();
        }
    }

    /// <summary>画像を文字認識する。</summary>
    /// <param name="image">認識する画像（読み取り専用）。 破棄は呼び出し側が行う。</param>
    /// <param name="mode">取り出し方。 既定は <see cref="TextRecognitionMode.Region"/>。</param>
    /// <param name="cancellationToken">処理の取り消し。</param>
    /// <returns>認識結果。 実行できない・認識できなかった場合は null（結果は消える）。</returns>
    /// <remarks><b>結果は画像に属する</b>: 認識し直すと前の結果と選択は捨てる。</remarks>
    public async Task<TextRecognitionDocument?> RecognizeAsync(
        EsReadOnlyBitmap image,
        TextRecognitionMode mode = TextRecognitionMode.Region,
        CancellationToken cancellationToken = default)
    {
        var document = await _core.RecognizeAsync(image, mode, cancellationToken).ConfigureAwait(false);
        SetDocument(document);
        return document;
    }

    /// <summary>読み込み済みの結果を設定する（保存した結果の再現）。</summary>
    /// <param name="document">設定する結果。 null の場合は結果を消す。</param>
    public void SetDocument(TextRecognitionDocument? document)
    {
        Document = document;
        _map = null;
        _selection = null;
        OnChanged();
    }

    /// <summary>結果と選択を捨てる（画像を差し替えたとき）。</summary>
    public void Clear() => SetDocument(null);

    /// <summary>保存済みの結果を画像のパスから読み込む。</summary>
    /// <param name="imagePath">元画像のパス。</param>
    /// <returns>読み込めた場合は <see langword="true"/>（結果は <see cref="Document"/> に入る）。</returns>
    public bool TryLoadForImage(string imagePath)
    {
        if (!_core.TryLoadForImage(imagePath, out var document))
        {
            return false;
        }

        SetDocument(document);
        return true;
    }

    /// <summary>結果を画像のパスへ書き出す。</summary>
    /// <param name="imagePath">元画像のパス。</param>
    /// <param name="document">書き出す結果。 null の場合は <see cref="Document"/>。</param>
    /// <exception cref="IOException">ファイルへ書けない場合。</exception>
    public void SaveForImage(string imagePath, TextRecognitionDocument? document = null)
        => _core.SaveForImage(imagePath, document ?? Document ?? throw new InvalidOperationException("保存する結果がありません。"));

    /// <summary>表示する計画を解決する（毎回作り直す）。</summary>
    /// <returns>描画計画。 結果が無い・表示できない場合は <see cref="TextRecognitionDrawPlan.Empty"/>。</returns>
    public TextRecognitionDrawPlan ResolvePlan()
        => Document is { } document
            ? new TextRecognitionPresenter(Appearance).ResolveDrawPlan(
                document,
                ImageDisplayRect,
                _selection,
                Measurer)
            : TextRecognitionDrawPlan.Empty;

    /// <summary>表示座標の位置が認識した文字の上かを判定し、指している文字の間を求める。</summary>
    /// <param name="displayPoint">表示座標（DIP）の位置。</param>
    /// <param name="position">指している文字の間（文字の上でない場合は既定値）。</param>
    /// <returns>文字の上を指している場合は <see langword="true"/>。</returns>
    public bool TryHitTest(EsPoint displayPoint, out TextRecognitionTextPosition position)
    {
        position = default;
        return Document is { } document
            && TextRecognitionPresenter.TryHitTest(
                document, ImageDisplayRect, displayPoint, out position, Measurer);
    }

    /// <summary>押した位置から選択を始める。</summary>
    /// <param name="displayPoint">表示座標（DIP）の位置。</param>
    /// <returns>文字の上だった場合は <see langword="true"/>（ホストはパンを行わない）。</returns>
    public bool BeginSelection(EsPoint displayPoint)
    {
        if (TryHitTest(displayPoint, out var position))
        {
            _selection = new TextRecognitionTextRange(position, position);
            OnChanged();
            return true;
        }

        _selection = null;
        OnChanged();
        return false;
    }

    /// <summary>ドラッグ中の位置まで選択を広げる。</summary>
    /// <param name="displayPoint">表示座標（DIP）の位置。</param>
    public void ExtendSelection(EsPoint displayPoint)
    {
        if (_selection is not { } current || !TryHitTest(displayPoint, out var position))
        {
            return;
        }

        _selection = new TextRecognitionTextRange(current.Start, position);
        OnChanged();
    }

    /// <summary>押した位置の語を選ぶ（ダブルクリック相当）。</summary>
    /// <param name="displayPoint">表示座標（DIP）の位置。</param>
    /// <returns>語を選べた場合は <see langword="true"/>。</returns>
    public bool SelectWordAt(EsPoint displayPoint)
    {
        if (Document is not { } document || !TryHitTest(displayPoint, out var position))
        {
            return false;
        }

        _selection = Map(document).SelectWord(position);
        OnChanged();
        return true;
    }

    /// <summary>すべてを選択する。</summary>
    public void SelectAll()
    {
        if (Document is { } document)
        {
            _selection = Map(document).SelectAll();
            OnChanged();
        }
    }

    /// <summary>選択を解除する。</summary>
    public void ClearSelection()
    {
        if (_selection is null)
        {
            return;
        }

        _selection = null;
        OnChanged();
    }

    /// <summary>コピーする文字列を求める（選択があればその範囲、無ければ全体）。</summary>
    /// <returns>コピーする文字列。 結果が無い場合は空文字。</returns>
    public string GetText()
    {
        if (Document is not { } document)
        {
            return string.Empty;
        }

        if (_selection is { IsEmpty: false } range)
        {
            return Map(document).GetText(range);
        }

        return TextRecognitionCore.FormatText(document, TextRecognitionMode.Region);
    }

    /// <summary>指定した取り出し方で文字列を求める。</summary>
    /// <param name="mode">取り出し方（行・1 行・表・語）。</param>
    /// <param name="clickPoint">語モードのときに対象の語を指す位置（元画像ピクセル）。</param>
    /// <returns>取り出した文字列。 結果が無い場合は空文字。</returns>
    public string GetText(TextRecognitionMode mode, EsPointInt? clickPoint = null)
        => Document is { } document ? TextRecognitionCore.FormatText(document, mode, clickPoint) : string.Empty;

    /// <summary>RapidOCR のモデルと DLL が揃っているかを取得する。</summary>
    /// <returns>揃っているかと、置き場所。</returns>
    public RapidOcrAssetStatus GetRapidOcrStatus() => _core.GetRapidOcrStatus();

    /// <summary>RapidOCR のモデルと DLL を取得する。</summary>
    /// <param name="progress">取得の進み具合（不要な場合は null）。</param>
    /// <param name="cancellationToken">処理の取り消し。</param>
    /// <returns>取得後の状態。</returns>
    public async Task<RapidOcrAssetStatus> DownloadRapidOcrAsync(
        IProgress<RapidOcrDownloadProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var status = await _core.DownloadRapidOcrAsync(progress, cancellationToken).ConfigureAwait(false);
        OnChanged();
        return status;
    }

    /// <summary>可用性を測り直す。</summary>
    /// <returns>測り直した可用性。</returns>
    public TextRecognitionAvailability RefreshAvailability()
    {
        var availability = _core.RefreshAvailability();
        OnChanged();
        return availability;
    }

    /// <summary>結果の文字の地図を取得する（初回だけ作る）。</summary>
    /// <param name="document">対象の結果。</param>
    /// <returns>文字の地図。</returns>
    private TextRecognitionTextMap Map(TextRecognitionDocument document)
        => _map ??= new TextRecognitionTextMap(document);

    /// <summary>変化を通知する。</summary>
    private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
