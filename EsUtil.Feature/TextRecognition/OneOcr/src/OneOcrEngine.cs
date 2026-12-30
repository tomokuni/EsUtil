using EsUtil.Feature.TextRecognition.OneOcr.Internal;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Ocr;

namespace EsUtil.Feature.TextRecognition.OneOcr;

/// <summary>Snipping Tool の OCR（<c>oneocr.dll</c>）を使う <see cref="IOcrEngine"/> の実装。</summary>
/// <remarks>
/// <b>追加の配布物が不要</b>である: Windows 11 の Snipping Tool（<c>Microsoft.ScreenSketch</c>）が同梱する
/// ネイティブ ライブラリとモデルをそのまま使う（アプリへコピーしない）。<br/>
/// <b>利用可否は動的に判定する</b>: Snipping Tool が無い・ファイルが読めない環境は例外にせず
/// <see cref="GetAvailability"/> が「利用できない」を返す。 判定は <see cref="OcrAvailabilityCache"/> が保持し、
/// <see cref="RefreshAvailability"/> が呼ばれたときだけ測り直す（Snipping Tool を入れた直後はこれを呼ぶ）。<br/>
/// <b>言語を指定しない</b>: モデルが 1 つで複数の言語を扱うため、要求された言語のタグは結果へ残すだけで認識には使わない。<br/>
/// <b>Native AOT で動く</b>（P/Invoke は <c>LibraryImport</c> が生成し、構造体はポインターから直接読む）。
/// </remarks>
public sealed class OneOcrEngine : IOcrEngine, IDisposable
{
    /// <summary>モデルが扱える言語（表示と選択のため。 認識は言語を指定しない）。</summary>
    private static readonly TextRecognitionLanguage[] s_languages =
    [
        new("ja", "日本語"),
        new("en", "English"),
    ];

    /// <summary>可用性の判定結果（初回だけ測る）。</summary>
    private readonly OcrAvailabilityCache _availability;

    /// <summary>置き場所を探す処理（テストから差し替える）。</summary>
    private readonly Func<OneOcrFiles?> _locate;

    /// <summary>ネイティブの呼び出しを直列化する（パイプラインは同時に使えない）。</summary>
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>作成済みのセッション（利用できない場合は null）。</summary>
    private OneOcrSession? _session;

    /// <summary>破棄済みかどうか。</summary>
    private bool _disposed;

    /// <summary>Snipping Tool の OCR を使う実装を初期化する（判定は最初の問い合わせまで行わない）。</summary>
    public OneOcrEngine()
        : this(OneOcrLocator.Find)
    {
    }

    /// <summary>置き場所を探す処理を指定して初期化する。</summary>
    /// <param name="locate">置き場所を探す処理。</param>
    /// <exception cref="ArgumentNullException"><paramref name="locate"/> が null の場合。</exception>
    internal OneOcrEngine(Func<OneOcrFiles?> locate)
    {
        ArgumentNullException.ThrowIfNull(locate);
        _locate = locate;
        _availability = new OcrAvailabilityCache(ProbeAvailability);
    }

    /// <inheritdoc />
    public string EngineName => "OneOCR";

    /// <inheritdoc />
    public string EngineId => "oneocr";

    /// <inheritdoc />
    public string DisplayName => "OneOCR（Snipping Tool）";

    /// <inheritdoc />
    /// <value>0（上限なし）。 画像の大きさは Snipping Tool の実装に任せる。</value>
    public int MaxImageDimension => 0;

    /// <inheritdoc />
    public TextRecognitionAvailability GetAvailability() => _availability.Current;

    /// <inheritdoc />
    public TextRecognitionAvailability RefreshAvailability() => _availability.Refresh();

    /// <inheritdoc />
    /// <exception cref="ArgumentNullException"><paramref name="image"/> または <paramref name="language"/> が null の場合。</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> が取り消された場合。</exception>
    public async Task<TextRecognitionResult?> RecognizeAsync(
        EsReadOnlyBitmap image,
        TextRecognitionLanguage language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(language);
        ObjectDisposedException.ThrowIf(_disposed, this);
        image.ThrowIfDisposed();

        if (!GetAvailability().IsAvailable)
        {
            return null;
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_session is null)
            {
                return null;
            }

            // ネイティブの呼び出しは同期 API のため、呼び出し側のスレッド（UI）を止めないよう別スレッドで実行する
            return await Task.Run(
                () => _session.Recognize(image, language.LanguageTag, cancellationToken),
                cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>資源を破棄する。</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _session = null;
        _gate.Dispose();
    }

    /// <summary>Snipping Tool のファイルを探してセッションを作り、可用性を測る。</summary>
    /// <returns>測った可用性。</returns>
    /// <remarks>
    /// <b>DLL は読み込める置き場所へ用意する</b>（WindowsApps からは直接読み込めない。 <see cref="OneOcrRuntime"/> が単一所有する）。
    /// </remarks>
    private TextRecognitionAvailability ProbeAvailability()
    {
        var files = _locate();
        if (files is null)
        {
            _session = null;
            return TextRecognitionAvailability.CreateUnavailable(
                MaxImageDimension,
                "Snipping Tool（Microsoft.ScreenSketch）が見つかりません");
        }

        if (!files.Exists())
        {
            _session = null;
            return TextRecognitionAvailability.CreateUnavailable(
                MaxImageDimension,
                $"Snipping Tool の OCR のファイルが揃っていません（{files.Directory}）");
        }

        var prepared = OneOcrRuntime.Prepare(files);
        if (prepared is null)
        {
            _session = null;
            return TextRecognitionAvailability.CreateUnavailable(
                MaxImageDimension,
                $"oneocr.dll を読み込める場所へ用意できませんでした（{files.Directory}）");
        }

        var session = OneOcrSession.TryCreate(prepared);
        _session = session;
        return session is null
            ? TextRecognitionAvailability.CreateUnavailable(
                MaxImageDimension,
                $"oneocr.dll を読み込めませんでした（{prepared.Directory}）")
            : new TextRecognitionAvailability(true, s_languages, MaxImageDimension);
    }
}
