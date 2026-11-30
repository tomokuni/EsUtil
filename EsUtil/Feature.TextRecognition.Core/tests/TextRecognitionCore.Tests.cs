using System.Collections.Immutable;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Ocr;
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

        using var image = CreateImage(32, 32);
        var document = await core.RecognizeAsync(image, TestContext.Current.CancellationToken);

        Assert.Null(document);
    }

    /// <summary>認識結果を元画像の寸法で返すことを確認する。</summary>
    [Fact]
    internal async Task RecognizeAsync_builds_document()
    {
        var core = new TextRecognitionCore(new FakeRecognizer(available: true));

        using var image = CreateImage(120, 80);
        var document = await core.RecognizeAsync(image, TestContext.Current.CancellationToken);

        Assert.NotNull(document);
        Assert.Equal(120, document.ImageWidth);
        Assert.Equal(80, document.ImageHeight);
        Assert.Equal("ja-JP", document.LanguageTag);
        Assert.Equal("test", document.Engine);
        Assert.Equal("文字", Assert.Single(document.Lines).Text);
    }

    /// <summary>取り消しを呼び出し側へ伝えることを確認する。</summary>
    [Fact]
    internal async Task RecognizeAsync_propagates_cancellation()
    {
        var core = new TextRecognitionCore(new FakeRecognizer(available: true));
        using var image = CreateImage(32, 32);
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => core.RecognizeAsync(image, cancellation.Token));
    }

    /// <summary>ファイルが無い場合は null を返すことを確認する。</summary>
    [Fact]
    internal void TryLoadForImage_returns_null_when_missing()
    {
        var core = new TextRecognitionCore(new FakeRecognizer(available: true));

        Assert.Null(core.TryLoadForImage(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".png")));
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

    /// <summary>テスト用の認識器（決まった 1 行を返す）。</summary>
    /// <param name="available">言語を持つかどうか。</param>
    private sealed class FakeRecognizer(bool available) : ITextRecognizer
    {
        /// <inheritdoc />
        public string EngineName => "test";

        /// <inheritdoc />
        public int MaxImageDimension => 10000;

        /// <inheritdoc />
        public TextRecognitionAvailability GetAvailability()
            => available
                ? new TextRecognitionAvailability(true, [new TextRecognitionLanguage("ja-JP", "日本語")], MaxImageDimension)
                : TextRecognitionAvailability.Unavailable(MaxImageDimension);

        /// <inheritdoc />
        public Task<TextRecognitionResult?> RecognizeAsync(
            EsReadOnlyBitmap image,
            TextRecognitionLanguage language,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var line = new TextRecognitionLine(ImmutableArray.Create(
                new TextRecognitionWord("文", new EsRectInt(0, 0, 30, 30)),
                new TextRecognitionWord("字", new EsRectInt(30, 0, 30, 30))));

            return Task.FromResult<TextRecognitionResult?>(
                new TextRecognitionResult(language.LanguageTag, [line]));
        }
    }
}
