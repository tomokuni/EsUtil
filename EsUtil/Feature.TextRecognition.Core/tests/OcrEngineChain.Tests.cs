using System.Collections.Immutable;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Ocr;
using Microsoft.Extensions.Logging;
using Xunit;

namespace EsUtil.Feature.TextRecognition.Core.Tests;

/// <summary><see cref="OcrEngineChain"/> の検証（順次フォールバックと可用性の扱い）。</summary>
public sealed class OcrEngineChainTests
{
    /// <summary>利用できないエンジンは飛ばし、利用できるエンジンで認識することを確認する。</summary>
    [Fact]
    internal async Task Skips_unavailable_engines()
    {
        var unavailable = new FakeEngine("oneocr", available: false);
        var available = new FakeEngine("rapidocr", available: true);
        var chain = new OcrEngineChain([unavailable, available]);

        using var image = CreateImage();
        var result = await chain.RecognizeAsync(
            image, new TextRecognitionLanguage("ja", "日本語"), TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.Equal("rapidocr", result.EngineName);
        Assert.Equal(0, unavailable.Calls);
        Assert.Equal(1, available.Calls);
        Assert.Equal(
            [OcrEngineAttemptOutcome.Skipped, OcrEngineAttemptOutcome.Recognized],
            chain.LastAttempts.Select(attempt => attempt.Outcome));
    }

    /// <summary>文字が取れなかった場合は次のエンジンへ進むことを確認する。</summary>
    [Fact]
    internal async Task Falls_back_when_no_text()
    {
        var empty = new FakeEngine("oneocr", available: true, result: new TextRecognitionResult("ja", []));
        var next = new FakeEngine("windows-ocr", available: true);
        var chain = new OcrEngineChain([empty, next]);

        using var image = CreateImage();
        var result = await chain.RecognizeAsync(
            image, new TextRecognitionLanguage("ja", "日本語"), TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.Equal("windows-ocr", result.EngineName);
        Assert.Equal(
            [OcrEngineAttemptOutcome.NoText, OcrEngineAttemptOutcome.Recognized],
            chain.LastAttempts.Select(attempt => attempt.Outcome));
    }

    /// <summary>例外を投げるエンジンは失敗として扱い、次のエンジンへ進むことを確認する。</summary>
    [Fact]
    internal async Task Falls_back_when_engine_throws()
    {
        var failing = new FakeEngine("oneocr", available: true, failure: new IOException("読めない"));
        var next = new FakeEngine("windows-ocr", available: true);
        var chain = new OcrEngineChain([failing, next]);

        using var image = CreateImage();
        var result = await chain.RecognizeAsync(
            image, new TextRecognitionLanguage("ja", "日本語"), TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.Equal("windows-ocr", result.EngineName);
        Assert.Equal(
            [OcrEngineAttemptOutcome.Failed, OcrEngineAttemptOutcome.Recognized],
            chain.LastAttempts.Select(attempt => attempt.Outcome));
    }

    /// <summary>エンジンごとの飛ばした・文字なし・失敗をレベルと例外で記録することを確認する。</summary>
    [Fact]
    internal async Task Logs_fallback_outcomes_with_levels_and_exceptions()
    {
        var failure = new IOException("読めない");
        var unavailable = new FakeEngine("rapidocr", available: false, unavailableReason: "DLL がありません");
        var failing = new FakeEngine("oneocr", available: true, failure: failure);
        var empty = new FakeEngine("windows-ocr", available: true, result: new TextRecognitionResult("ja", []));
        var next = new FakeEngine("next", available: true);
        var lines = new List<string>();
        var exceptions = new List<Exception>();
        var chain = new OcrEngineChain(
            [unavailable, failing, empty, next],
            new CaptureLogger(lines, exceptions));

        using var image = CreateImage();
        var result = await chain.RecognizeAsync(
            image, new TextRecognitionLanguage("ja", "日本語"), TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.Contains(lines, line =>
            line.StartsWith("[Information]", StringComparison.Ordinal)
            && line.Contains("rapidocr", StringComparison.Ordinal));
        Assert.Contains(lines, line =>
            line.StartsWith("[Debug]", StringComparison.Ordinal)
            && line.Contains("エンジンを飛ばしました", StringComparison.Ordinal));
        Assert.Contains(lines, line =>
            line.StartsWith("[Warning]", StringComparison.Ordinal)
            && line.Contains("oneocr", StringComparison.Ordinal));
        Assert.Contains(lines, line =>
            line.StartsWith("[Debug]", StringComparison.Ordinal)
            && line.Contains("文字がありません", StringComparison.Ordinal));

        var loggedException = Assert.Single(exceptions);
        Assert.Same(failure, loggedException);
        Assert.False(string.IsNullOrWhiteSpace(loggedException.StackTrace));
    }

    /// <summary>取り消しは握りつぶさず、別のエンジンでも続行しないことを確認する。</summary>
    [Fact]
    internal async Task Propagates_cancellation()
    {
        using var source = new CancellationTokenSource();
        await source.CancelAsync();
        var engine = new FakeEngine("oneocr", available: true);
        var chain = new OcrEngineChain([engine]);

        using var image = CreateImage();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => chain.RecognizeAsync(
            image, new TextRecognitionLanguage("ja", "日本語"), source.Token));
        Assert.Empty(chain.LastAttempts);
    }

    /// <summary>可用性は最初に利用できるエンジンのものを返すことを確認する。</summary>
    [Fact]
    internal void Availability_comes_from_firstavailable_engine()
    {
        var chain = new OcrEngineChain(
        [
            new FakeEngine("oneocr", available: false),
            new FakeEngine("rapidocr", available: true, maxImageDimension: 4096),
        ]);

        var availability = chain.GetAvailability();

        Assert.True(availability.IsAvailable);
        Assert.Equal(4096, availability.MaxImageDimension);
        Assert.Equal("rapidocr", chain.EngineName);
        Assert.Equal("rapidocr", chain.Resolve()?.EngineId);
    }

    /// <summary>どれも使えない場合は各エンジンの理由をまとめて返すことを確認する。</summary>
    [Fact]
    internal void Availability_reports_reasons_when_no_engine_is_available()
    {
        var chain = new OcrEngineChain(
        [
            new FakeEngine("oneocr", available: false, maxImageDimension: 4096, unavailableReason: "oneocr.dll がありません"),
            new FakeEngine("rapidocr", available: false, unavailableReason: "必要なファイルがありません"),
        ]);

        var availability = chain.GetAvailability();

        Assert.False(availability.IsAvailable);
        Assert.Equal(4096, availability.MaxImageDimension);
        Assert.Contains("oneocr:", availability.UnavailableReason, StringComparison.Ordinal);
        Assert.Contains("oneocr.dll がありません", availability.UnavailableReason, StringComparison.Ordinal);
        Assert.Contains("rapidocr:", availability.UnavailableReason, StringComparison.Ordinal);
        Assert.Contains("必要なファイルがありません", availability.UnavailableReason, StringComparison.Ordinal);
    }

    /// <summary>測り直しはすべてのエンジンへ指示することを確認する。</summary>
    [Fact]
    internal void Refresh_refreshes_every_engine()
    {
        var first = new FakeEngine("oneocr", available: false);
        var second = new FakeEngine("rapidocr", available: true);
        var chain = new OcrEngineChain([first, second]);

        _ = chain.RefreshAvailability();

        Assert.Equal(1, first.RefreshCalls);
        Assert.Equal(1, second.RefreshCalls);
    }

    /// <summary>前処理（輪郭の強調）の強さは最初に利用できるエンジンの値を使うことを確認する。</summary>
    /// <remarks>前処理は 1 回だけ行うため、実際に認識するエンジン（通常は最初に利用できるもの）の値を使う。</remarks>
    [Fact]
    internal void PreferredSharpenAmount_comes_from_first_available_engine()
    {
        var chain = new OcrEngineChain(
        [
            new FakeEngine("oneocr", available: false, sharpenAmount: 0),
            new FakeEngine("windows-ocr", available: true, sharpenAmount: 0.6),
            new FakeEngine("rapidocr", available: true, sharpenAmount: 0),
        ]);

        Assert.Equal(0.6, chain.PreferredSharpenAmount);
    }

    /// <summary>利用できないエンジンを Information で 1 回だけ記録し、理由とともに次のエンジンへ進むことを確認する。</summary>
    /// <remarks>
    /// <b>毎回は出さない</b>（認識のたびに記録すると、使えないエンジンがある環境でログが埋まる）。 測り直したときは
    /// 状態が変わり得るため、記録し直す。
    /// </remarks>
    [Fact]
    internal async Task Logs_unavailable_engine_at_information_once()
    {
        var sink = new List<string>();
        var chain = new OcrEngineChain(
        [
            new FakeEngine("rapidocr", available: false, unavailableReason: "必要なファイルがありません"),
            new FakeEngine("windows-ocr", available: true),
        ],
        new CaptureLogger(sink));

        using var image = CreateImage();
        await chain.RecognizeAsync(
            image, new TextRecognitionLanguage("ja", "日本語"), TestContext.Current.CancellationToken);
        await chain.RecognizeAsync(
            image, new TextRecognitionLanguage("ja", "日本語"), TestContext.Current.CancellationToken);

        var information = sink.Where(line => line.StartsWith("[Information]", StringComparison.Ordinal)).ToArray();
        Assert.Single(information);
        Assert.Contains("rapidocr", information[0], StringComparison.Ordinal);
        Assert.Contains("必要なファイルがありません", information[0], StringComparison.Ordinal);

        _ = chain.RefreshAvailability();
        await chain.RecognizeAsync(
            image, new TextRecognitionLanguage("ja", "日本語"), TestContext.Current.CancellationToken);

        Assert.Equal(2, sink.Count(line => line.StartsWith("[Information]", StringComparison.Ordinal)));
    }

    /// <summary>ログのレベルが無効な間に記録しなかったエンジンは、レベルを上げた後に理由を記録する。</summary>
    [Fact]
    internal async Task Reports_unavailable_engine_after_level_raised()
    {
        var sink = new List<string>();
        var logger = new CaptureLogger(sink) { MinimumLevel = LogLevel.Warning };
        var chain = new OcrEngineChain(
        [
            new FakeEngine("rapidocr", available: false, unavailableReason: "必要なファイルがありません"),
            new FakeEngine("windows-ocr", available: true),
        ],
        logger);

        using var image = CreateImage();
        await chain.RecognizeAsync(
            image, new TextRecognitionLanguage("ja", "日本語"), TestContext.Current.CancellationToken);

        Assert.DoesNotContain(sink, line => line.Contains("rapidocr", StringComparison.Ordinal));

        logger.MinimumLevel = LogLevel.Information;
        await chain.RecognizeAsync(
            image, new TextRecognitionLanguage("ja", "日本語"), TestContext.Current.CancellationToken);

        var information = Assert.Single(
            sink, line => line.StartsWith("[Information]", StringComparison.Ordinal));
        Assert.Contains("rapidocr", information, StringComparison.Ordinal);
        Assert.Contains("必要なファイルがありません", information, StringComparison.Ordinal);

        await chain.RecognizeAsync(
            image, new TextRecognitionLanguage("ja", "日本語"), TestContext.Current.CancellationToken);

        Assert.Single(sink, line => line.StartsWith("[Information]", StringComparison.Ordinal));
    }

    /// <summary>エンジンが 1 つも無い場合は作れないことを確認する。</summary>
    [Fact]
    internal void Rejects_empty_engines()
    {
        Assert.Throws<ArgumentException>(() => new OcrEngineChain([]));
    }

    /// <summary>テスト用の画像（白・20x20）を作る。</summary>
    /// <returns>読み取り専用の画像。 破棄は呼び出し側。</returns>
    private static EsReadOnlyBitmap CreateImage()
    {
        using var bitmap = EsBitmap.Create(20, 20, System.Drawing.Color.White);
        bitmap.SetReadOnly();
        return EsReadOnlyBitmap.FromBitmap(bitmap);
    }

    /// <summary>テスト用のエンジン（決まった結果・失敗・未対応を切り替えられる）。</summary>
    /// <param name="engineId">エンジンの識別子。</param>
    /// <param name="available">利用できるかどうか。</param>
    /// <param name="result">返す結果。 null の場合は文字なし。</param>
    /// <param name="failure">投げる例外。 null の場合は投げない。</param>
    /// <param name="maxImageDimension">長辺の上限。</param>
    /// <param name="sharpenAmount">このエンジンに適した輪郭の強調の強さ（null は呼び出し側の設定を使う）。</param>
    /// <param name="unavailableReason">利用できない理由（利用できる場合は使わない）。</param>
    private sealed class FakeEngine(
        string engineId,
        bool available,
        TextRecognitionResult? result = null,
        Exception? failure = null,
        int maxImageDimension = 0,
        double? sharpenAmount = null,
        string? unavailableReason = null) : IOcrEngine
    {
        /// <inheritdoc />
        public double? PreferredSharpenAmount => sharpenAmount;
        /// <inheritdoc />
        public string EngineId { get; } = engineId;

        /// <inheritdoc />
        public string DisplayName => EngineId;

        /// <inheritdoc />
        public string EngineName => EngineId;

        /// <inheritdoc />
        public int MaxImageDimension { get; } = maxImageDimension;

        /// <summary>認識を呼ばれた回数。</summary>
        public int Calls { get; private set; }

        /// <summary>測り直しを呼ばれた回数。</summary>
        public int RefreshCalls { get; private set; }

        /// <inheritdoc />
        public TextRecognitionAvailability GetAvailability()
            => available
                ? new TextRecognitionAvailability(
                    true,
                    [new TextRecognitionLanguage("ja", "日本語")],
                    MaxImageDimension)
                : TextRecognitionAvailability.CreateUnavailable(MaxImageDimension, unavailableReason);

        /// <inheritdoc />
        public TextRecognitionAvailability RefreshAvailability()
        {
            RefreshCalls++;
            return GetAvailability();
        }

        /// <inheritdoc />
        public Task<TextRecognitionResult?> RecognizeAsync(
            EsReadOnlyBitmap image,
            TextRecognitionLanguage language,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Calls++;
            if (failure is not null)
            {
                throw failure;
            }

            if (result is not null)
            {
                return Task.FromResult<TextRecognitionResult?>(result);
            }

            var line = new TextRecognitionLine(
                ImmutableArray.Create(new TextRecognitionWord("文", new EsRectInt(0, 0, 10, 10))),
                "文");
            return Task.FromResult<TextRecognitionResult?>(
                new TextRecognitionResult(language.LanguageTag, [line]));
        }
    }

    /// <summary>テスト用のロガー（「[レベル] 本文」の形で 1 行ずつ保持する）。</summary>
    private sealed class CaptureLogger(List<string> sink, List<Exception>? exceptions = null) : ILogger
    {
        /// <summary>出力する最小レベル（テストの途中で切り替えて、レベルを上げた後の記録を確かめられる）。</summary>
        public LogLevel MinimumLevel { get; set; } = LogLevel.Trace;

        /// <inheritdoc />
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
            => null;

        /// <inheritdoc />
        public bool IsEnabled(LogLevel logLevel) => logLevel >= MinimumLevel;

        /// <inheritdoc />
        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            if (exception is not null)
            {
                exceptions?.Add(exception);
            }

            sink.Add($"[{logLevel}] {formatter(state, exception)}");
        }
    }
}
