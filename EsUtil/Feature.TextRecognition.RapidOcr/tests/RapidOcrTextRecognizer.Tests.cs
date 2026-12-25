using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Ocr;
using Xunit;

namespace EsUtil.Feature.TextRecognition.RapidOcr.Tests;

/// <summary><see cref="RapidOcrTextRecognizer"/> の検証（モデルの有無に依存する部分）。</summary>
/// <remarks>
/// <b>モデルはリポジトリへ置かない</b>ため、認識の統合テストはモデルがある環境だけ実行する
/// （無い環境では <c>Assert.SkipUnless</c> で読み飛ばす）。
/// </remarks>
public sealed class RapidOcrTextRecognizerTests
{
    /// <summary>モデルが無い場合は「利用できない」を返し、認識しないことを確認する。</summary>
    [Fact]
    internal async Task Unavailable_without_models()
    {
        var directory = Path.Combine(Path.GetTempPath(), "rapidocr-empty-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            using var recognizer = new RapidOcrTextRecognizer(new RapidOcrOptions { ModelDirectory = directory });

            var availability = recognizer.GetAvailability();
            Assert.False(availability.IsAvailable);
            Assert.Equal("RapidOCR", recognizer.EngineName);

            // 不足しているファイル名を理由として返す（利用者へそのまま案内できる）
            Assert.Contains(RapidOcrModelFiles.DetectionModelFileName, availability.UnavailableReason, StringComparison.Ordinal);
            Assert.Contains(RapidOcrModelFiles.RecognitionModelFileName, availability.UnavailableReason, StringComparison.Ordinal);
            Assert.Contains(RapidOcrModelFiles.DictionaryFileName, availability.UnavailableReason, StringComparison.Ordinal);

            using var bitmap = EsBitmap.Create(32, 32, System.Drawing.Color.White);
            bitmap.SetReadOnly();
            using var image = EsReadOnlyBitmap.FromBitmap(bitmap);
            var result = await recognizer.RecognizeAsync(
                image, new TextRecognitionLanguage("ja", "日本語"), TestContext.Current.CancellationToken);

            Assert.Null(result);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>モデルがある環境では、文字を認識して位置と文字列を返すことを確認する。</summary>
    [Fact]
    internal async Task Recognizes_text_when_models_exist()
    {
        var options = RapidOcrOptions.Default;
        var files = RapidOcrModelFiles.FromDirectory(options.ModelDirectory);
        Assert.SkipUnless(files.Exists(), "RapidOCR のモデルがありません（" + options.ModelDirectory + "）");

        using var recognizer = new RapidOcrTextRecognizer(options);
        Assert.True(recognizer.GetAvailability().IsAvailable);

        using var bitmap = CreateTextImage();
        bitmap.SetReadOnly();
        using var image = EsReadOnlyBitmap.FromBitmap(bitmap);
        var result = await recognizer.RecognizeAsync(
            image, new TextRecognitionLanguage("ja", "日本語"), TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.NotEmpty(result.Lines);
        Assert.Contains(result.Lines, line => line.Text.Contains("OCR", StringComparison.Ordinal));
    }

    /// <summary>文字を描いたテスト画像を作る。</summary>
    /// <returns>画像。 破棄は呼び出し側。</returns>
    /// <remarks>描画は GDI+ で行い、画素をコアの画像へ写す（コアは文字を描く手段を持たない）。</remarks>
    private static EsBitmap CreateTextImage()
    {
        const int width = 420;
        const int height = 90;
        using var drawing = new System.Drawing.Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var graphics = System.Drawing.Graphics.FromImage(drawing))
        {
            graphics.Clear(System.Drawing.Color.White);
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            using var font = new System.Drawing.Font("Segoe UI", 20);
            graphics.DrawString("Hello OCR", font, System.Drawing.Brushes.Black, 12, 20);
        }

        var data = drawing.LockBits(
            new System.Drawing.Rectangle(0, 0, width, height),
            System.Drawing.Imaging.ImageLockMode.ReadOnly,
            System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        try
        {
            var pixels = new byte[width * height * 4];
            for (var y = 0; y < height; y++)
            {
                System.Runtime.InteropServices.Marshal.Copy(
                    data.Scan0 + (y * data.Stride), pixels, y * width * 4, width * 4);
            }

            return EsBitmap.FromPixelCopy(width, height, pixels);
        }
        finally
        {
            drawing.UnlockBits(data);
        }
    }
}
