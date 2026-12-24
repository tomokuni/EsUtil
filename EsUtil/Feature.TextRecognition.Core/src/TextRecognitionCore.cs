using System.Diagnostics.CodeAnalysis;
using EsUtil.Feature.TextRecognition.Core.Formatting;
using EsUtil.Feature.TextRecognition.Core.Imaging;
using EsUtil.Feature.TextRecognition.Core.Language;
using EsUtil.Feature.TextRecognition.Logging;
using EsUtil.Feature.TextRecognition.Core.Text;
using EsUtil.Feature.TextRecognition.Core.Internal;
using EsUtil.Platform.Core;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Ocr;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace EsUtil.Feature.TextRecognition;

/// <summary>文字認識の窓口（認識・文字列の取り出し・結果の保存と読み込み）。</summary>
/// <remarks>
/// <b>認識の手順を単一所有する</b>（PowerToys の Text Extractor と同じ方針）:
/// <list type="number">
/// <item><description>利用できる言語から使う言語を選ぶ（日本語 → 英語 → 取得できた先頭）。</description></item>
/// <item><description>長辺の上限に収まるなら 1.5 倍へ拡大する（小さい文字の認識率を上げる）。 収まらなければ縮小する。</description></item>
/// <item><description>最小の辺が 64 ピクセル未満なら余白で埋める。</description></item>
/// <item><description>認識し、位置を元画像ピクセルへ戻し、言語に応じて行の文字列を組み立てる。</description></item>
/// </list>
/// <b>エンジンの実装は知らない</b>: エンジンの生成は <see cref="ITextRecognizerFactory"/> の実装（ホストまたは
/// 別アセンブリ）が行う（本層は OneOCR / RapidOCR の実装を参照しない）。<br/>
/// <b>結果の JSON も本クラスが読み書きする</b>（パスは <see cref="TextRecognitionJson.GetDocumentPath"/> が決める）。<br/>
/// <b>回復できる失敗は値で返す</b>（<see langword="null"/>。 例外は投げない）。 記録は本クラスが行う。
/// </remarks>
public sealed class TextRecognitionCore
{
    /// <summary>エンジンを固定した場合の実装（テストや独自の実装向け）。</summary>
    private readonly ITextRecognizer? _fixedRecognizer;

    /// <summary>エンジンを選ぶ仕組み（生成と可用性は実装が持つ）。</summary>
    private readonly ITextRecognizerFactory? _factory;

    private ILogger _logger;
    private readonly TextRecognitionOptions _options;
    private long _recognitionGeneration;
    private TextRecognitionEngine _recognitionRequestEngine;
    private TextRecognitionEngine _recognitionRequestActiveEngine;

    /// <summary>文字認識の窓口を初期化する（エンジンは <see cref="ITextRecognizerFactory"/> の実装が選ぶ）。</summary>
    /// <param name="factory">エンジンを選ぶ仕組み。</param>
    /// <param name="logger">ロガー。 null の場合は何も記録しない（後から <see cref="Logger"/> でも設定できる）。</param>
    /// <param name="options">調整値。 null の場合は <see cref="TextRecognitionOptions.Default"/>。</param>
    /// <exception cref="ArgumentNullException"><paramref name="factory"/> が null の場合。</exception>
    public TextRecognitionCore(
        ITextRecognizerFactory factory,
        ILogger? logger = null,
        TextRecognitionOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
        _logger = logger ?? NullLogger.Instance;
        _options = (options ?? TextRecognitionOptions.Default).Normalize();

        // ロガーの指定がある場合だけ実装へ渡す（null で上書きすると、ホストが実装へ設定した
        // 出力先を消してしまう）。
        if (logger is not null)
        {
            _factory.Logger = logger;
        }
    }

    /// <summary>文字認識の窓口を初期化する（エンジンを固定する。 テストや独自の実装向け）。</summary>
    /// <param name="recognizer">文字を認識する手段。</param>
    /// <param name="logger">ロガー。 null の場合は何も記録しない（後から <see cref="Logger"/> でも設定できる）。</param>
    /// <param name="options">調整値。 null の場合は <see cref="TextRecognitionOptions.Default"/>。</param>
    /// <exception cref="ArgumentNullException"><paramref name="recognizer"/> が null の場合。</exception>
    public TextRecognitionCore(
        ITextRecognizer recognizer,
        ILogger? logger = null,
        TextRecognitionOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(recognizer);
        _fixedRecognizer = recognizer;
        _logger = logger ?? NullLogger.Instance;
        _options = (options ?? TextRecognitionOptions.Default).Normalize();
    }

    /// <summary>認識に使う手段を取得する（エンジンの指定が変われば作り直す）。</summary>
    private ITextRecognizer Recognizer
    {
        get
        {
            var recognizer = _fixedRecognizer ?? _factory!.Create();
            if (recognizer is OcrEngineChain chain)
            {
                chain.LogPrefix = LogPrefix;
            }

            return recognizer;
        }
    }

    /// <summary>指定するエンジンを取得または設定する。</summary>
    /// <value>既定は <see cref="TextRecognitionEngine.Auto"/>（優先順に利用できるものを試す）。</value>
    /// <remarks>エンジンを固定した場合（<see cref="ITextRecognizer"/> を渡した場合）は常に <see cref="TextRecognitionEngine.Auto"/> です。</remarks>
    public TextRecognitionEngine Engine
    {
        get => _factory?.Engine ?? TextRecognitionEngine.Auto;
        set
        {
            if (_factory is not null)
            {
                InvalidateRecognitionRequests();
                _factory.Engine = value;
            }
        }
    }

    /// <summary>実際に使うエンジンを取得する。</summary>
    /// <value>指定が自動の場合は最初に利用できるエンジン（どれも使えない場合は <see cref="TextRecognitionEngine.Auto"/>）。</value>
    public TextRecognitionEngine ActiveEngine => _factory?.ActiveEngine ?? TextRecognitionEngine.Auto;

    /// <summary>実際に使うエンジンの表示名を取得する。</summary>
    public string ActiveEngineName => _factory is null
        ? EngineName
        : TextRecognitionEngines.GetDisplayName(ActiveEngine);

    /// <summary>認識に使うエンジンの名前を取得する（保存する結果とログへ残す識別子）。</summary>
    internal string EngineName => Recognizer.EngineName;

    /// <summary>認識を実行できるかどうかと、使える言語を取得する。</summary>
    /// <returns>利用可否・言語・長辺の上限。</returns>
    public TextRecognitionAvailability Availability => Recognizer.GetAvailability();

    /// <summary>すべてのエンジンの可用性を測り直し、キャッシュを更新する。</summary>
    /// <returns>測り直したあとの、実際に使うエンジンの可用性。</returns>
    public TextRecognitionAvailability RefreshAvailability()
    {
        InvalidateRecognitionRequests();
        return _factory?.RefreshAvailability() ?? Recognizer.GetAvailability();
    }

    /// <summary>実際に使う調整値を取得する。</summary>
    public TextRecognitionOptions Options => _options;

    /// <summary>認識の開始を記録し、その要求を識別する世代を返す。</summary>
    /// <returns>要求の世代。</returns>
    /// <remarks>後から始まった認識だけを現在として扱う規則を 1 か所へ集約する。</remarks>
    public long BeginRecognitionRequest()
    {
        _recognitionRequestEngine = Engine;
        _recognitionRequestActiveEngine = ActiveEngine;
        return Interlocked.Increment(ref _recognitionGeneration);
    }

    /// <summary>進行中の認識要求をすべて無効化する。</summary>
    /// <remarks>画像・エンジン・Factoryを差し替える場合に呼ぶ。</remarks>
    public void InvalidateRecognitionRequests()
        => Interlocked.Increment(ref _recognitionGeneration);

    /// <summary>指定した認識要求が現在の要求かどうかを返す。</summary>
    /// <param name="generation">開始時に取得した世代。</param>
    /// <returns>現在の要求の場合は <see langword="true"/>。</returns>
    public bool IsRecognitionRequestCurrent(long generation)
        => Volatile.Read(ref _recognitionGeneration) == generation
            && _recognitionRequestEngine == Engine
            && _recognitionRequestActiveEngine == ActiveEngine;

    /// <summary>ログの出力先を取得または設定する。</summary>
    /// <value>ロガー。 null を設定すると何も記録しない。</value>
    public ILogger Logger
    {
        get => _logger;
        set
        {
            _logger = value ?? NullLogger.Instance;
            if (_factory is not null)
            {
                _factory.Logger = _logger;
            }
        }
    }

    /// <summary>ログの接頭辞を取得または設定する（ロガーと一緒に設定する）。</summary>
    /// <value>接頭辞（例: <c>[TextRecognition]</c>）。 null または空白を設定すると既定値へ戻す。</value>
    /// <remarks>接頭辞は本インスタンスのログへ明示的に渡され、別インスタンスへ波及しない。</remarks>
    public string? LogPrefix
    {
        get;
        set
        {
            field = value;
        }
    }

    /// <summary>画像を文字認識する。</summary>
    /// <param name="image">認識する画像（読み取り専用）。 破棄は呼び出し側が行う。</param>
    /// <param name="mode">取り出し方。 既定は <see cref="TextRecognitionMode.Region"/>（拡大してから認識する）。</param>
    /// <param name="cancellationToken">処理の取り消し。</param>
    /// <returns>認識結果。 実行できない・認識できなかった場合は <see langword="null"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="image"/> が null の場合。</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> が取り消された場合。</exception>
    /// <remarks>
    /// <b>元画像は変更しない</b>（前処理は新しい画像を作る）。<br/>
    /// <b>結果の位置は元画像ピクセル</b>である（拡大・縮小・余白を戻す）。
    /// </remarks>
    public async Task<TextRecognitionDocument?> RecognizeAsync(
        EsReadOnlyBitmap image,
        TextRecognitionMode mode = TextRecognitionMode.Region,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(image);

        var recognizer = Recognizer;
        var availability = recognizer.GetAvailability();
        var language = TextRecognitionLanguageSelection.Select(availability.Languages, _options.PreferredLanguageTags);
        if (language is null)
        {
            _logger.LogUnavailable(availability.UnavailableReason, prefix: LogPrefix);
            return null;
        }

        OcrPreparedImage? prepared = null;
        try
        {
            // 前処理（強調）の強さはエンジンが自分の得意な値を宣言できる（無ければ呼び出し側の設定）
            var sharpen = (recognizer as IOcrEngine)?.PreferredSharpenAmount ?? _options.SharpenAmount;
            prepared = OcrImagePreparation.Prepare(
                image, mode, _options, recognizer.MaxImageDimension, sharpen);
            _logger.LogPrepared(prepared.ScaleX, prepared.Image.Width, prepared.Image.Height, prefix: LogPrefix);

            prepared.Image.SetReadOnly();
            using var readOnly = EsReadOnlyBitmap.FromBitmap(prepared.Image);
            var result = await recognizer.RecognizeAsync(readOnly, language, cancellationToken).ConfigureAwait(false);
            if (result is null)
            {
                _logger.LogNotRecognized(prefix: LogPrefix);
                return null;
            }

            var lines = TextRecognitionDocumentBuilder.Build(
                result.Lines,
                prepared.ScaleX,
                prepared.ScaleY,
                prepared.OffsetX,
                prepared.OffsetY,
                image.Width,
                image.Height,
                result.LanguageTag);
            // 順に試すエンジン（OcrEngineChain）は採用したエンジンの名前を結果へ入れる
            var engineName = result.EngineName.Length > 0 ? result.EngineName : EngineName;
            var document = new TextRecognitionDocument(
                image.Width, image.Height, result.LanguageTag, engineName, lines);
            _logger.LogRecognized(
                engineName,
                lines.Length,
                result.LanguageTag,
                image.Width,
                image.Height,
                prefix: LogPrefix);
            return document;
        }
        catch (OperationCanceledException)
        {
            // 取り消しは呼び出し側の指示であり障害ではない（呼び出し側へ伝える）
            throw;
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            _logger.LogFailed(ex, recognizer.EngineName, image.Width, image.Height, prefix: LogPrefix);
            return null;
        }
        finally
        {
            prepared?.Image.Dispose();
        }
    }

    /// <summary>結果から取り出す文字列を組み立てる。</summary>
    /// <param name="document">対象の結果。</param>
    /// <param name="mode">取り出し方。</param>
    /// <param name="clickPoint">単語モードのときに対象の語を指す位置（元画像ピクセル）。</param>
    /// <returns>取り出した文字列。 単語が見つからない場合は空文字。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="document"/> が null の場合。</exception>
    /// <remarks>モードごとの組み立て（行・1 行・表・単語）は <see cref="OcrTextFormatter"/> と文字の地図が単一所有する。</remarks>
    public static string FormatText(TextRecognitionDocument document, TextRecognitionMode mode, EsPointInt? clickPoint = null)
    {
        ArgumentNullException.ThrowIfNull(document);

        return mode switch
        {
            TextRecognitionMode.SingleLine => OcrTextFormatter.FormatSingleLine(document.Lines, document.LanguageTag),
            TextRecognitionMode.Table => OcrTextFormatter.FormatTable(document.Lines, document.LanguageTag),
            TextRecognitionMode.Word => GetWordAt(document, clickPoint),
            _ => OcrTextFormatter.FormatDocument(document.Lines, document.LanguageTag),
        };
    }

    /// <summary>画像に対応する認識結果のファイルパスを求める。</summary>
    /// <param name="imagePath">元画像のパス。</param>
    /// <returns>認識結果のファイルパス。</returns>
    /// <exception cref="ArgumentException"><paramref name="imagePath"/>が空白の場合。</exception>
    public static string GetDocumentPath(string imagePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(imagePath);
        return TextRecognitionJson.GetDocumentPath(imagePath);
    }

    /// <summary>画像に対応する認識結果を読み込む。</summary>
    /// <param name="imagePath">元画像のパス。</param>
    /// <param name="document">読み込んだ結果。 ファイルが無い・読み込めない場合は <see langword="null"/>。</param>
    /// <returns>読み込めた場合は <see langword="true"/>。</returns>
    /// <exception cref="ArgumentException"><paramref name="imagePath"/> が空白の場合。</exception>
    /// <remarks>
    /// <b>画像の寸法は確かめない</b>（呼び出し側が現在の画像と比べる）。 保存した結果の位置は元画像ピクセルであるため、
    /// 別の大きさの画像へ重ねると位置がずれる。
    /// </remarks>
    public bool TryLoadForImage(string imagePath, [NotNullWhen(true)] out TextRecognitionDocument? document)
    {
        document = null;
        var documentPath = TextRecognitionJson.GetDocumentPath(imagePath);
        if (!File.Exists(documentPath))
        {
            return false;
        }

        try
        {
            document = TextRecognitionJson.Load(documentPath);
            _logger.LogLoaded(documentPath, prefix: LogPrefix);
            return true;
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            _logger.LogLoadFailed(ex, documentPath, prefix: LogPrefix);
            return false;
        }
    }

    /// <summary>画像に対応する認識結果を書き出す。</summary>
    /// <param name="imagePath">元画像のパス。</param>
    /// <param name="document">書き出す結果。</param>
    /// <exception cref="ArgumentException"><paramref name="imagePath"/> が空白の場合。</exception>
    /// <exception cref="ArgumentNullException"><paramref name="document"/> が null の場合。</exception>
    /// <exception cref="IOException">ファイルへ書けない場合。</exception>
    /// <remarks>失敗は記録して再スローする（保存の可否は呼び出し側が利用者へ伝える）。</remarks>
    public void SaveForImage(string imagePath, TextRecognitionDocument document)
    {
        var documentPath = TextRecognitionJson.GetDocumentPath(imagePath);
        try
        {
            TextRecognitionJson.Save(documentPath, document);
            _logger.LogSaved(documentPath, prefix: LogPrefix);
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            _logger.LogSaveFailed(ex, documentPath, prefix: LogPrefix);
            throw;
        }
    }

    /// <summary>指定した位置の語を取り出す。</summary>
    /// <param name="document">対象の結果。</param>
    /// <param name="clickPoint">対象の語を指す位置（元画像ピクセル）。</param>
    /// <returns>語の文字列。 位置が無い・語が無い場合は空文字。</returns>
    private static string GetWordAt(TextRecognitionDocument document, EsPointInt? clickPoint)
    {
        if (clickPoint is not { } point || document.Lines.IsDefaultOrEmpty)
        {
            return string.Empty;
        }

        var map = new TextRecognitionTextMap(document);
        var range = map.SelectWord(map.HitTest(point));
        return map.GetText(range).Trim();
    }
}
