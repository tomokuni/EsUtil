using System.Collections.Immutable;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Ocr;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EsUtil.Feature.TextRecognition.Core.Tests;

/// <summary><see cref="TextRecognitionCore"/> の検証（偽の認識器を使う）。</summary>
public sealed class TextRecognitionCoreTests
{
    /// <summary>言語が無い場合は認識しないことを確認する。</summary>
    [Fact]
    internal async Task RecognizeAsync_returns_null_without_language()
    {
        var core = new TextRecognitionCore(new FakeRecognizer(available: false));

        using var image = CreateImage(320, 320);
        var document = await core.RecognizeAsync(image, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Null(document);
    }

    /// <summary>認識結果を元画像の寸法で返すことを確認する。</summary>
    [Fact]
    internal async Task RecognizeAsync_builds_document()
    {
        var core = new TextRecognitionCore(new FakeRecognizer(available: true));

        using var image = CreateImage(120, 80);
        var document = await core.RecognizeAsync(image, cancellationToken: TestContext.Current.CancellationToken);

        Assert.NotNull(document);
        Assert.Equal(120, document.ImageWidth);
        Assert.Equal(80, document.ImageHeight);
        Assert.Equal("ja-JP", document.LanguageTag);
        Assert.Equal("test", document.Engine);
        Assert.Equal("文字", Assert.Single(document.Lines).Text);
    }

    /// <summary>小さい文字のために 1.5 倍へ拡大してから認識することを確認する。</summary>
    [Fact]
    internal async Task RecognizeAsync_upscales_before_recognition()
    {
        var recognizer = new FakeRecognizer(available: true);
        var core = new TextRecognitionCore(recognizer);

        using var image = CreateImage(400, 200);
        var document = await core.RecognizeAsync(image, cancellationToken: TestContext.Current.CancellationToken);

        Assert.NotNull(document);
        // 400x200 の 1.5 倍は 600x300（64 以上なので余白なし）
        Assert.Equal(600, recognizer.LastWidth);
        Assert.Equal(300, recognizer.LastHeight);
    }

    /// <summary>最小寸法に満たない画像を余白で埋めることを確認する。</summary>
    [Fact]
    internal async Task RecognizeAsync_pads_small_images()
    {
        var recognizer = new FakeRecognizer(available: true);
        var core = new TextRecognitionCore(recognizer);

        using var image = CreateImage(10, 10);
        var document = await core.RecognizeAsync(image, cancellationToken: TestContext.Current.CancellationToken);

        Assert.NotNull(document);
        // 15x15 へ拡大し、64 + 余白 8 x 2 = 80 へ埋める
        Assert.Equal(80, recognizer.LastWidth);
        Assert.Equal(80, recognizer.LastHeight);
    }

    /// <summary>拡大して認識した位置を元画像の座標へ戻すことを確認する。</summary>
    [Fact]
    internal async Task RecognizeAsync_maps_positions_back_to_source()
    {
        var recognizer = new FakeRecognizer(available: true);
        var core = new TextRecognitionCore(recognizer);

        using var image = CreateImage(400, 200);
        var document = await core.RecognizeAsync(image, cancellationToken: TestContext.Current.CancellationToken);

        // 偽の認識器は (0,0,30,30) の位置に 1 文字返す。 1.5 倍の座標なので元画像では (0,0,20,20)
        var line = Assert.Single(document!.Lines);
        Assert.Equal(new EsRectInt(0, 0, 40, 20), line.Bounds);
    }

    /// <summary>取り消しを呼び出し側へ伝えることを確認する。</summary>
    [Fact]
    internal async Task RecognizeAsync_propagates_cancellation()
    {
        var core = new TextRecognitionCore(new FakeRecognizer(available: true));
        using var image = CreateImage(320, 320);
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => core.RecognizeAsync(image, cancellationToken: cancellation.Token));
    }

    /// <summary>認識器が失敗した場合は Error と例外を記録し、呼び出し側へ null を返すことを確認する。</summary>
    [Fact]
    internal async Task RecognizeAsync_logs_error_with_exception()
    {
        var failure = new IOException("読めない");
        var lines = new List<string>();
        var exceptions = new List<Exception>();
        var core = new TextRecognitionCore(
            new FakeRecognizer(available: true, failure: failure),
            new CaptureLogger(lines, exceptions));
        using var image = CreateImage(320, 320);

        var document = await core.RecognizeAsync(
            image, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Null(document);
        Assert.Contains(lines, line =>
            line.StartsWith("[Error]", StringComparison.Ordinal)
            && line.Contains("文字認識に失敗しました", StringComparison.Ordinal));

        var loggedException = Assert.Single(exceptions);
        Assert.Same(failure, loggedException);
        Assert.False(string.IsNullOrWhiteSpace(loggedException.StackTrace));
    }

    /// <summary>後発の認識だけを現在の認識として適用できることを確認する。</summary>
    [Fact]
    internal void BeginRecognitionRequest_後発だけを現在として保持する()
    {
        var core = new TextRecognitionCore(new FakeRecognizer(available: true));

        var first = core.BeginRecognitionRequest();
        var second = core.BeginRecognitionRequest();

        Assert.False(core.IsRecognitionRequestCurrent(first));
        Assert.True(core.IsRecognitionRequestCurrent(second));
    }

    /// <summary>無効化した認識は現在の認識として扱わないことを確認する。</summary>
    [Fact]
    internal void InvalidateRecognitionRequests_進行中の認識を無効化する()
    {
        var core = new TextRecognitionCore(new FakeRecognizer(available: true));
        var request = core.BeginRecognitionRequest();

        core.InvalidateRecognitionRequests();

        Assert.False(core.IsRecognitionRequestCurrent(request));
    }

    /// <summary>要求開始後に指定エンジンを直接変更したら認識を無効化する。</summary>
    [Fact]
    internal void BeginRecognitionRequest_指定エンジンの変更を検出する()
    {
        var factory = new FakeFactory();
        var core = new TextRecognitionCore(factory);
        var request = core.BeginRecognitionRequest();

        factory.Engine = TextRecognitionEngine.WindowsOcr;

        Assert.False(core.IsRecognitionRequestCurrent(request));
    }

    /// <summary>要求開始後に実際のエンジンを直接変更したら認識を無効化する。</summary>
    [Fact]
    internal void BeginRecognitionRequest_実際のエンジンの変更を検出する()
    {
        var factory = new FakeFactory();
        var core = new TextRecognitionCore(factory);
        var request = core.BeginRecognitionRequest();

        factory.ActiveEngine = TextRecognitionEngine.WindowsOcr;

        Assert.False(core.IsRecognitionRequestCurrent(request));
    }

    /// <summary>可用性の再測定で進行中の認識を無効化する。</summary>
    [Fact]
    internal void RefreshAvailability_進行中の認識を無効化する()
    {
        var core = new TextRecognitionCore(new FakeRecognizer(available: true));
        var request = core.BeginRecognitionRequest();

        core.RefreshAvailability();

        Assert.False(core.IsRecognitionRequestCurrent(request));
    }

    /// <summary>モードに応じた文字列を返すことを確認する。</summary>
    [Fact]
    internal void FormatText_supports_modes()
    {
        var document = new TextRecognitionDocument(
            100, 100, "ja-JP", "test",
            [
                DocumentLine("文字", new EsRectInt(0, 0, 60, 30)),
                DocumentLine("認識", new EsRectInt(0, 40, 60, 30)),
            ]);

        Assert.Equal("文字\r\n認識", TextRecognitionCore.FormatText(document, TextRecognitionMode.Region));
        Assert.Equal("文字認識", TextRecognitionCore.FormatText(document, TextRecognitionMode.SingleLine));
        Assert.Equal("文字", TextRecognitionCore.FormatText(
            document, TextRecognitionMode.Word, new EsPointInt(10, 10)));
    }

    /// <summary>ファイルが無い場合は false を返すことを確認する。</summary>
    [Fact]
    internal void TryLoadForImage_returns_false_when_missing()
    {
        var core = new TextRecognitionCore(new FakeRecognizer(available: true));

        Assert.False(core.TryLoadForImage(
            Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".png"), out var document));
        Assert.Null(document);
    }

    /// <summary>指定した寸法の白い画像を作る。</summary>
    /// <param name="width">幅（ピクセル）。</param>
    /// <param name="height">高さ（ピクセル）。</param>
    /// <returns>読み取り専用の画像。</returns>
    /// <remarks>白で塗るのは、未初期化の画素を認識器へ渡さないため。</remarks>
    private static EsReadOnlyBitmap CreateImage(int width, int height)
    {
        using var bitmap = EsBitmap.Create(width, height, System.Drawing.Color.White);
        bitmap.SetReadOnly();
        return EsReadOnlyBitmap.FromBitmap(bitmap);
    }

    /// <summary>結果の行を作る（日本語）。</summary>
    /// <param name="text">行の文字列。</param>
    /// <param name="bounds">行の矩形。</param>
    /// <returns>行。</returns>
    private static TextRecognitionDocumentLine DocumentLine(string text, EsRectInt bounds)
        => new(text, bounds, ImmutableArray.Create(new TextRecognitionWord(text, bounds)));

    /// <summary>エンジンの指定と実行中のエンジンを直接変えられるテスト用のFactory。</summary>
    private sealed class FakeFactory : ITextRecognizerFactory
    {
        /// <inheritdoc />
        public TextRecognitionEngine Engine { get; set; } = TextRecognitionEngine.Auto;

        /// <inheritdoc />
        public TextRecognitionEngine ActiveEngine { get; set; } = TextRecognitionEngine.Auto;

        /// <inheritdoc />
        public string ActiveEngineName => "fake";

        /// <inheritdoc />
        public ILogger Logger { get; set; } = NullLogger.Instance;

        /// <inheritdoc />
        public TextRecognitionAvailability RefreshAvailability()
            => TextRecognitionAvailability.CreateUnavailable();

        /// <inheritdoc />
        public IOcrEngine Create()
            => throw new NotSupportedException("このテストでは認識器を生成しません。");
    }

    /// <summary>テスト用の認識器（決まった 1 行を返す）。</summary>
    /// <param name="available">言語を持つかどうか。</param>
    /// <param name="failure">認識時に投げる例外。 null の場合は投げない。</param>
    private sealed class FakeRecognizer(bool available, Exception? failure = null) : ITextRecognizer
    {
        /// <summary>最後に認識へ渡された画像の幅。</summary>
        public int LastWidth { get; private set; }

        /// <summary>最後に認識へ渡された画像の高さ。</summary>
        public int LastHeight { get; private set; }

        /// <inheritdoc />
        public string EngineName => "test";

        /// <inheritdoc />
        public int MaxImageDimension => 10000;

        /// <inheritdoc />
        public TextRecognitionAvailability GetAvailability()
            => available
                ? new TextRecognitionAvailability(true, [new TextRecognitionLanguage("ja-JP", "日本語")], MaxImageDimension)
                : TextRecognitionAvailability.CreateUnavailable(MaxImageDimension);

        /// <inheritdoc />
        public Task<TextRecognitionResult?> RecognizeAsync(
            EsReadOnlyBitmap image,
            TextRecognitionLanguage language,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (failure is not null)
            {
                throw failure;
            }

            LastWidth = image.Width;
            LastHeight = image.Height;

            var line = new TextRecognitionLine(ImmutableArray.Create(
                new TextRecognitionWord("文", new EsRectInt(0, 0, 30, 30)),
                new TextRecognitionWord("字", new EsRectInt(30, 0, 30, 30))));

            return Task.FromResult<TextRecognitionResult?>(
                new TextRecognitionResult(language.LanguageTag, [line]));
        }
    }

    /// <summary>テスト用のロガー（レベル付きの本文と例外を保持する）。</summary>
    private sealed class CaptureLogger(List<string> sink, List<Exception>? exceptions = null) : ILogger
    {
        /// <inheritdoc />
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
            => null;

        /// <inheritdoc />
        public bool IsEnabled(LogLevel logLevel) => true;

        /// <inheritdoc />
        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (exception is not null)
            {
                exceptions?.Add(exception);
            }

            sink.Add($"[{logLevel}] {formatter(state, exception)}");
        }
    }
}
