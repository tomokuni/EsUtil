using System.Collections.Immutable;
using EsUtil.Feature.TextRecognition.Logging;
using EsUtil.Platform.Core;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Ocr;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace EsUtil.Feature.TextRecognition.Core.Internal;

/// <summary>複数のエンジンを優先順に試す <see cref="IOcrEngine"/> の実装。</summary>
/// <remarks>
/// <b>順次フォールバック</b>である: <see cref="GetAvailability"/> で利用できると判定されたエンジンだけを順に試し、
/// 文字が取れた最初の結果を採用する。 文字が無い・失敗した場合は次のエンジンへ進む（利用者の操作を失敗させない）。<br/>
/// <b>可用性の判定は各エンジンがキャッシュする</b>（本クラスは判定をやり直さない。 <see cref="RefreshAvailability"/> が
/// 呼ばれたときだけ全エンジンへ測り直しを指示する）。<br/>
/// <b>取り消しは伝える</b>: <see cref="OperationCanceledException"/> は握りつぶさず呼び出し側へ投げる
/// （利用者の指示であり、別のエンジンで続行してはならない）。<br/>
/// <b>結果には採用したエンジンの名前を残す</b>（<see cref="TextRecognitionResult.EngineName"/>）。
/// </remarks>
internal sealed class OcrEngineChain : IOcrEngine
{
    /// <summary>優先順に並べたエンジン。</summary>
    private readonly ImmutableArray<IOcrEngine> _engines;

    /// <summary>試行の記録に使うロガー（未設定は何も記録しない）。</summary>
    private readonly ILogger _logger;

    /// <summary>ログの接頭辞を取得または設定する。</summary>
    internal string? LogPrefix { get; set; }

    /// <summary>利用できないことを既に記録したエンジン（同じ理由を毎回出さない）。</summary>
    private readonly HashSet<string> _reportedUnavailable = new(StringComparer.Ordinal);

    /// <summary>優先順に並べたエンジンを指定して初期化する。</summary>
    /// <param name="engines">先頭ほど優先されるエンジン（1 つ以上）。</param>
    /// <param name="logger">ロガー。 null の場合は何も記録しない。</param>
    /// <exception cref="ArgumentNullException"><paramref name="engines"/> が null の場合。</exception>
    /// <exception cref="ArgumentException"><paramref name="engines"/> が空の場合。</exception>
    /// <remarks>
    /// <b>試行の結果を記録する</b>: どのエンジンが飛ばされ（利用できない）・文字を返さず・失敗したかは、
    /// 障害の切り分けに要る。 失敗は <c>Warning</c>（回復して続行した）、それ以外は <c>Debug</c> で記録する
    /// （規則は <c>.github/ログ規約.md</c> 第 2 節）。
    /// </remarks>
    public OcrEngineChain(IEnumerable<IOcrEngine> engines, ILogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(engines);

        _engines = [.. engines];
        if (_engines.IsEmpty)
        {
            throw new ArgumentException("エンジンが 1 つも指定されていません。", nameof(engines));
        }

        _logger = logger ?? NullLogger.Instance;
    }

    /// <summary>優先順に並べたエンジンを取得する。</summary>
    public IReadOnlyList<IOcrEngine> Engines => _engines;

    /// <summary>最後の認識で試したエンジンと結果を取得する。</summary>
    /// <value>認識する前は空。 認識のたびに置き換わる。</value>
    public IReadOnlyList<OcrEngineAttempt> LastAttempts { get; private set; } = [];

    /// <inheritdoc />
    public string EngineId => "auto";

    /// <inheritdoc />
    public string DisplayName => "自動（利用できるエンジンを順に試す）";

    /// <inheritdoc />
    /// <value>最初に利用できるエンジンの名前。 どれも使えない場合は先頭のエンジンの名前。</value>
    public string EngineName => (Resolve() ?? _engines[0]).EngineName;

    /// <inheritdoc />
    /// <value>最初に利用できるエンジンの上限。 どれも使えない場合は <c>0</c>（上限なし）。</value>
    public int MaxImageDimension => Resolve()?.MaxImageDimension ?? 0;

    /// <inheritdoc />
    /// <value>最初に利用できるエンジンの値。 どれも使えない場合は <see langword="null"/>（呼び出し側の設定を使う）。</value>
    /// <remarks>
    /// <b>前処理は 1 回だけ行う</b>ため、実際に認識するエンジン（通常は最初に利用できるもの）の値を先に使う。
    /// 先のエンジンが文字を返さず次のエンジンで認識した場合、前処理は先のエンジン向けのままになる
    /// （前処理をエンジンごとに変えるには、エンジン側へ前処理を移す必要がある）。
    /// </remarks>
    public double? PreferredSharpenAmount
        => Resolve()?.PreferredSharpenAmount ?? _engines[0].PreferredSharpenAmount;

    /// <summary>最初に利用できるエンジンを取得する。</summary>
    /// <returns>利用できるエンジン。 どれも使えない場合は <see langword="null"/>。</returns>
    public IOcrEngine? Resolve()
    {
        foreach (var engine in _engines)
        {
            if (engine.GetAvailability().IsAvailable)
            {
                return engine;
            }
        }

        return null;
    }

    /// <inheritdoc />
    /// <returns>最初に利用できるエンジンの可用性。 どれも使えない場合は、各エンジンが返した理由をまとめた「利用できない」。</returns>
    /// <remarks>
    /// <b>理由を落とさない</b>: どれも使えないときに理由の無い値へ置き換えると、呼び出し側が「モデルが無い」
    /// 「DLL が無い」といった対処を案内できない（各エンジンの理由は利用者へそのまま見せられる文言である）。
    /// </remarks>
    public TextRecognitionAvailability GetAvailability()
    {
        var reasons = new List<string>(_engines.Length);
        var maxImageDimension = 0;
        foreach (var engine in _engines)
        {
            var availability = engine.GetAvailability();
            if (availability.IsAvailable)
            {
                return availability;
            }

            maxImageDimension = Math.Max(maxImageDimension, availability.MaxImageDimension);
            if (!string.IsNullOrWhiteSpace(availability.UnavailableReason))
            {
                reasons.Add($"{engine.DisplayName}: {availability.UnavailableReason}");
            }
        }

        return TextRecognitionAvailability.CreateUnavailable(
            maxImageDimension,
            reasons.Count > 0 ? string.Join(" / ", reasons) : null);
    }

    /// <summary>エンジンを利用できないことを、エンジンごとに 1 回だけ Warning で記録する。</summary>
    /// <param name="engine">利用できないエンジン。</param>
    /// <param name="availability">そのエンジンの可用性（理由を含む）。</param>
    /// <remarks>
    /// <b>毎回は出さない</b>: 認識のたびに記録すると、使えないエンジンがある環境でログが埋まる。 同じエンジンは
    /// 1 回だけ記録し、<see cref="RefreshAvailability"/> で測り直したときに記録し直せるようにする（利用者が
    /// モデルや Snipping Tool を用意した後は、再び測ることで状態が変わるため）。<br/>
    /// <b>理由も残す</b>: 「DLL が無い」「モデルが無い」「OS の言語が無い」は対処が異なるため、そのまま案内できる文言で出す。
    /// </remarks>
    private void ReportUnavailable(IOcrEngine engine, TextRecognitionAvailability availability)
    {
        var reason = string.IsNullOrWhiteSpace(availability.UnavailableReason)
            ? "理由は報告されていません"
            : availability.UnavailableReason;

        bool added;
        lock (_reportedUnavailable)
        {
            added = _reportedUnavailable.Add(engine.EngineId);
        }

        if (!added)
        {
            return;
        }

        if (!_logger.TryLogEngineUnavailable(engine.EngineId, reason, prefix: LogPrefix))
        {
            // ログのレベルで出力されなかった場合は記録済みにしない（後からレベルを上げたときに理由を記録できるようにする）
            lock (_reportedUnavailable)
            {
                _reportedUnavailable.Remove(engine.EngineId);
            }
        }
    }

    /// <inheritdoc />
    public TextRecognitionAvailability RefreshAvailability()
    {
        lock (_reportedUnavailable)
        {
            _reportedUnavailable.Clear();
        }

        foreach (var engine in _engines)
        {
            engine.RefreshAvailability();
        }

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

        var attempts = new List<OcrEngineAttempt>(_engines.Length);
        foreach (var engine in _engines)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var availability = engine.GetAvailability();
            if (!availability.IsAvailable)
            {
                attempts.Add(new OcrEngineAttempt(engine.EngineId, OcrEngineAttemptOutcome.Skipped));
                ReportUnavailable(engine, availability);
                _logger.LogEngineSkipped(engine.EngineId, prefix: LogPrefix);
                continue;
            }

            TextRecognitionResult? result;
            try
            {
                result = await engine.RecognizeAsync(image, language, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // 取り消しは利用者の指示である（別のエンジンで続行しない）
                throw;
            }
            catch (Exception ex) when (EsErrors.IsRecoverable(ex))
            {
                // 1 つのエンジンの失敗で全体を止めない（次のエンジンへ進む。 原因は記録して切り分けられるようにする）
                attempts.Add(new OcrEngineAttempt(engine.EngineId, OcrEngineAttemptOutcome.Failed));
                _logger.LogEngineFailed(ex, engine.EngineId, prefix: LogPrefix);
                continue;
            }

            if (result is null || result.Lines.IsDefaultOrEmpty)
            {
                attempts.Add(new OcrEngineAttempt(engine.EngineId, OcrEngineAttemptOutcome.NoText));
                _logger.LogEngineNoText(engine.EngineId, prefix: LogPrefix);
                continue;
            }

            attempts.Add(new OcrEngineAttempt(engine.EngineId, OcrEngineAttemptOutcome.Recognized));
            LastAttempts = attempts;
            return result.EngineName.Length > 0
                ? result
                : new TextRecognitionResult(result.LanguageTag, result.Lines, engine.EngineName);
        }

        LastAttempts = attempts;
        return null;
    }
}
