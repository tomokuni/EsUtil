using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Native.Win;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Ocr;

/// <summary><see cref="WinOcrTextRecognizer"/> の検証（OS の OCR を使う）。</summary>
/// <remarks>
/// <b>OS の言語機能に依存する</b>: OCR の言語が入っていない環境（CI を含む）は読み飛ばす。
/// 文字の認識そのものは実画面で確認する（環境の言語に依存するため、単体テストでは固定できない）。
/// </remarks>
public sealed class WinOcrTextRecognizerTests
{
    /// <summary>長辺の上限と、利用できる言語の一覧を返すことを確認する。</summary>
    [Fact]
    internal void GetAvailability_returns_languages()
    {
        var recognizer = new WinOcrTextRecognizer();

        var availability = recognizer.GetAvailability();

        Assert.True(recognizer.MaxImageDimension > 0);
        Assert.Equal(recognizer.MaxImageDimension, availability.MaxImageDimension);
        Assert.All(availability.Languages, language => Assert.False(string.IsNullOrWhiteSpace(language.LanguageTag)));
    }

    /// <summary>白い画像を認識できることを確認する（文字は 0 行）。</summary>
    [Fact]
    internal async Task RecognizeAsync_accepts_blank_image()
    {
        var recognizer = new WinOcrTextRecognizer();
        var availability = recognizer.GetAvailability();
        Assert.SkipUnless(availability.IsAvailable, "この環境には OCR の言語がありません。");

        using var bitmap = EsBitmap.Create(320, 200, System.Drawing.Color.White);
        bitmap.SetReadOnly();
        using var image = EsReadOnlyBitmap.FromBitmap(bitmap);

        var result = await recognizer.RecognizeAsync(image, availability.Languages[0], TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.Equal(availability.Languages[0].LanguageTag, result.LanguageTag);
        Assert.Empty(result.Lines);
    }
}
