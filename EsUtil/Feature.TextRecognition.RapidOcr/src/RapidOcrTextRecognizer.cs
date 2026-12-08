using EsUtil.Feature.TextRecognition.RapidOcr.Internal;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Ocr;

namespace EsUtil.Feature.TextRecognition.RapidOcr;

/// <summary>RapidOCR（PP-OCRv5 / ONNX Runtime）を使う <see cref="IOcrEngine"/> の実装。</summary>
/// <remarks>
/// <b>Windows の OCR を使わない代替</b>である: 認識は ONNX のモデル（文字の検出・認識）で行い、OS の言語機能に依存しない。<br/>
/// <b>モデルは同梱しない</b>: <see cref="RapidOcrOptions.ModelDirectory"/> に置かれたファイルを読む
/// （ファイル名は <see cref="RapidOcrModelFiles"/> が単一所有する）。 無い場合は <see cref="GetAvailability"/> が
/// 「利用できない」を返し、<see cref="RecognizeAsync"/> は <see langword="null"/> を返す（例外にしない）。<br/>
/// <b>日本語・英語・中国語を 1 つのモデルで扱う</b>（PP-OCRv5）。 位置は画像ピクセルで返し、行の文字列も返す。<br/>
/// <b>Native AOT で動く</b>（実測 2026-12-01）。 推論は同期 API のため、<see cref="Task.Run{TResult}(Func{TResult})"/> で
/// 呼び出し側のスレッドを止めない。
/// </remarks>
public sealed class RapidOcrTextRecognizer : IOcrEngine, IDisposable
{

    /// <summary>モデルが対応する言語（PP-OCRv5 の mobile モデル）。</summary>
    private static readonly TextRecognitionLanguage[] s_languages =
    [
        new("ja", "日本語"),
        new("en", "English"),
        new("zh", "中文"),
    ];

    /// <summary>調整値（補正済み）。</summary>
    private readonly RapidOcrOptions _options;

    /// <summary>モデルの置き場所。</summary>
    private readonly RapidOcrModelFiles _files;

    /// <summary>推論（初回に生成する。 生成はスレッドセーフ）。</summary>
    private readonly Lazy<RapidOcrEngine?> _engine;

    /// <summary>可用性の判定結果（初回だけ測る）。</summary>
    private readonly OcrAvailabilityCache _availability;

    /// <summary>エンジンを初期化する。</summary>
    /// <param name="options">調整値。 null の場合は <see cref="RapidOcrOptions.Default"/>。</param>
    public RapidOcrTextRecognizer(RapidOcrOptions? options = null)
    {
        _options = (options ?? RapidOcrOptions.Default).Normalize();
        _files = RapidOcrModelFiles.FromDirectory(_options.ModelDirectory);
        _engine = new Lazy<RapidOcrEngine?>(CreateEngine, isThreadSafe: true);
        _availability = new OcrAvailabilityCache(ProbeAvailability);
    }

    /// <inheritdoc />
    public string EngineName => "RapidOCR";

    /// <inheritdoc />
    public string EngineId => "rapidocr";

    /// <inheritdoc />
    public string DisplayName => "RapidOCR（ONNX）";

    /// <inheritdoc />
    /// <value>0（上限なし）。 本実装は検出の入力の長辺を <see cref="RapidOcrOptions.DetectionInputLimit"/> へ自前で縮める。</value>
    public int MaxImageDimension => 0;

    /// <summary>モデルの置き場所を取得する。</summary>
    public RapidOcrModelFiles ModelFiles => _files;

    /// <inheritdoc />
    public TextRecognitionAvailability GetAvailability() => _availability.Current;

    /// <inheritdoc />
    /// <remarks>モデルを置いた直後に呼ぶ（<c>RapidOcrAssets.DownloadAsync</c> の完了後など）。</remarks>
    public TextRecognitionAvailability RefreshAvailability()
    {
        _availability.Refresh();
        return GetAvailability();
    }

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

        // ネイティブ DLL が無い環境で DllNotFoundException を公開 API へ漏らさない（契約は null を返す）
        if (!GetAvailability().IsAvailable)
        {
            return null;
        }

        if (_engine.Value is not { } engine)
        {
            return null;
        }

        // 推論は同期 API のため、呼び出し側のスレッド（UI）を止めないよう別スレッドで実行する
        return await Task.Run(
            () => engine.Recognize(image, language.LanguageTag, cancellationToken),
            cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_engine.IsValueCreated)
        {
            _engine.Value?.Dispose();
        }
    }

    /// <summary>モデルとネイティブ DLL が揃っているかを測る。</summary>
    /// <returns>測った可用性。 不足しているものがあれば、その名前を理由として返す。</returns>
    private TextRecognitionAvailability ProbeAvailability()
    {
        var missing = new System.Collections.Generic.List<string>();
        if (!File.Exists(_files.DetectionModel))
        {
            missing.Add(RapidOcrModelFiles.DetectionModelFileName);
        }

        if (!File.Exists(_files.RecognitionModel))
        {
            missing.Add(RapidOcrModelFiles.RecognitionModelFileName);
        }

        if (!File.Exists(_files.Dictionary))
        {
            missing.Add(RapidOcrModelFiles.DictionaryFileName);
        }

        if (!RapidOcrAssets.IsRuntimeAvailable(_options))
        {
            missing.Add("onnxruntime.dll");
        }

        return missing.Count == 0
            ? new TextRecognitionAvailability(true, s_languages, MaxImageDimension)
            : TextRecognitionAvailability.Unavailable(
                MaxImageDimension,
                $"必要なファイルがありません（{string.Join(", ", missing)}。 配置先: {_options.ModelDirectory}）");
    }

    /// <summary>推論のエンジンを生成する（モデルが無い場合は <see langword="null"/>）。</summary>
    /// <returns>生成したエンジン。 モデルが無い場合は <see langword="null"/>。</returns>
    /// <remarks>
    /// <b>ネイティブ DLL は先に読み込む</b>: アプリのフォルダーに無い場合でも、要求に応じて取得した
    /// <see cref="RapidOcrOptions.RuntimeDirectory"/> の DLL を使えるようにする（<see cref="RapidOcrAssets"/>）。
    /// </remarks>
    private RapidOcrEngine? CreateEngine()
    {
        if (!_files.Exists() || !RapidOcrAssets.IsRuntimeAvailable(_options))
        {
            return null;
        }

        RapidOcrAssets.LoadNativeRuntime(_options);
        return new RapidOcrEngine(_files, _options);
    }
}