using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Ocr;
using Xunit;

namespace EsUtil.Feature.TextRecognition.OneOcr.Tests;

/// <summary><see cref="OneOcrEngine"/> の検証（Snipping Tool の有無に依存する部分）。</summary>
/// <remarks>
/// <b>Snipping Tool は配布物に含めない</b>ため、認識の統合テストは Snipping Tool が入っている環境だけ実行する
/// （無い環境では <c>Assert.SkipUnless</c> で読み飛ばす）。
/// </remarks>
public sealed class OneOcrEngineTests
{
    /// <summary>Snipping Tool が無い場合は「利用できない」を返し、認識しないことを確認する。</summary>
    [Fact]
    internal async Task Unavailable_without_oneocr()
    {
        using var engine = new OneOcrEngine(() => null);

        Assert.False(engine.GetAvailability().IsAvailable);
        Assert.Equal("OneOCR", engine.EngineName);
        Assert.Equal("oneocr", engine.EngineId);

        using var bitmap = EsBitmap.Create(32, 32, System.Drawing.Color.White);
        bitmap.SetReadOnly();
        using var image = EsReadOnlyBitmap.FromBitmap(bitmap);
        var result = await engine.RecognizeAsync(
            image, new TextRecognitionLanguage("ja", "日本語"), TestContext.Current.CancellationToken);

        Assert.Null(result);
    }

    /// <summary>可用性の判定はキャッシュされ、測り直しで更新されることを確認する。</summary>
    [Fact]
    internal void Availability_is_cached_until_refreshed()
    {
        var calls = 0;
        using var engine = new OneOcrEngine(() =>
        {
            calls++;
            return null;
        });

        _ = engine.GetAvailability();
        _ = engine.GetAvailability();
        Assert.Equal(1, calls);

        _ = engine.RefreshAvailability();
        Assert.Equal(2, calls);
    }

    /// <summary>Snipping Tool がある環境では、文字を認識して位置と文字列を返すことを確認する。</summary>
    [Fact]
    internal async Task Recognizes_text_when_oneocr_is_available()
    {
        var files = OneOcrLocator.Find();
        Assert.SkipUnless(files is not null, "Snipping Tool（oneocr.dll）が見つからないため省略する");

        using var engine = new OneOcrEngine();
        var availability = engine.GetAvailability();
        Assert.SkipUnless(availability.IsAvailable, "oneocr.dll を読み込めないため省略する");

        using var bitmap = CreateTextImage();
        bitmap.SetReadOnly();
        using var image = EsReadOnlyBitmap.FromBitmap(bitmap);
        var result = await engine.RecognizeAsync(
            image, availability.Languages[0], TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.Equal("OneOCR", result.EngineName);
        Assert.NotEmpty(result.Lines);
        Assert.Contains(result.Lines, line => line.Text.Contains("OCR", StringComparison.OrdinalIgnoreCase));
        Assert.All(result.Lines, line => Assert.InRange(line.Bounds.X, 0, image.Width));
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
