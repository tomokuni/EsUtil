using System.Collections.Immutable;
using System.Buffers;
using System.Runtime.InteropServices.WindowsRuntime;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Ocr;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace EsUtil.Platform.Core.Native.Win;

/// <summary>Windows の OCR（<c>Windows.Media.Ocr</c>）を使う <see cref="IOcrEngine"/> の実装。</summary>
/// <remarks>
/// <b>OS の言語機能を使う</b>: 追加のモデル・ネイティブ DLL を持たない（言語は Windows の言語オプションで入る）。<br/>
/// <b>認識できる画像は長辺 <c>10000</c> ピクセルまで</b>である（<see cref="OcrEngine.MaxImageDimension"/>）。
/// 超える画像は呼び出し側が縮小してから渡す。<br/>
/// <b>日本語のエンジンでも英数字を認識できる</b>。<br/>
/// <b>ログを出さない</b>（共通基盤の規則）。 記録は呼び出し側の層が行う。
/// </remarks>
public sealed class WinOcrTextRecognizer : IOcrEngine
{
    /// <summary>言語の一覧の判定結果（初回だけ OS へ問い合わせる）。</summary>
    private readonly OcrAvailabilityCache _availability;

    /// <summary>OS の OCR を使う実装を初期化する。</summary>
    public WinOcrTextRecognizer()
    {
        _availability = new OcrAvailabilityCache(ProbeAvailability);
    }

    /// <inheritdoc />
    public string EngineName => "Windows.Media.Ocr";

    /// <inheritdoc />
    public string EngineId => "windows-ocr";

    /// <inheritdoc />
    public string DisplayName => "Windows の OCR";

    /// <inheritdoc />
    public int MaxImageDimension => (int)OcrEngine.MaxImageDimension;

    /// <inheritdoc />
    /// <value><c>0.6</c>（拡大でぼけた細い線を戻す）。</value>
    /// <remarks>OS の OCR は線の細い小さい文字に弱いため、拡大したあとの強調が効く（OneOCR と RapidOCR では効かなかった）。</remarks>
    public double? PreferredSharpenAmount => 0.6;

    /// <inheritdoc />
    public TextRecognitionAvailability GetAvailability() => _availability.Current;

    /// <inheritdoc />
    public TextRecognitionAvailability RefreshAvailability() => _availability.Refresh();

    /// <summary>OS へ問い合わせて可用性を測る。</summary>
    /// <returns>使える言語と長辺の上限。</returns>
    private TextRecognitionAvailability ProbeAvailability()
    {
        try
        {
            var languages = OcrEngine.AvailableRecognizerLanguages;
            var items = ImmutableArray.CreateBuilder<TextRecognitionLanguage>(languages.Count);
            foreach (var language in languages)
            {
                items.Add(new TextRecognitionLanguage(language.LanguageTag, language.DisplayName));
            }

            return items.Count > 0
                ? new TextRecognitionAvailability(true, items.ToImmutable(), MaxImageDimension)
                : TextRecognitionAvailability.CreateUnavailable(
                    MaxImageDimension,
                    "Windows の OCR の言語がありません（言語オプションの光学式文字認識を入れてください）");
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // OCR の機能自体が無い環境（言語パックの欠落以外の理由を含む）は「利用できない」として扱う
            return TextRecognitionAvailability.CreateUnavailable(
                MaxImageDimension,
                $"Windows の OCR を利用できません（{ex.GetType().Name}）");
        }
    }

    /// <inheritdoc />
    public async Task<TextRecognitionResult?> RecognizeAsync(
        EsReadOnlyBitmap image,
        TextRecognitionLanguage language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(language);

        OcrEngine? engine;
        try
        {
            engine = OcrEngine.TryCreateFromLanguage(new Language(language.LanguageTag));
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 解決できない言語タグ（書式の誤り等）は認識できない
            return null;
        }

        if (engine is null)
        {
            return null;
        }

        image.ThrowIfDisposed();
        var source = image.ReadOnlyPixels;
        var pixels = ArrayPool<byte>.Shared.Rent(source.Length);
        try
        {
            source.CopyTo(pixels);
            using var bitmap = SoftwareBitmap.CreateCopyFromBuffer(
                pixels.AsBuffer(),
                BitmapPixelFormat.Bgra8,
                image.Width,
                image.Height,
                BitmapAlphaMode.Premultiplied);

            var result = await engine.RecognizeAsync(bitmap).AsTask(cancellationToken).ConfigureAwait(false);
            return ToResult(result, engine.RecognizerLanguage.LanguageTag, image.Width, image.Height);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(pixels, clearArray: false);
        }
    }

    /// <summary>OS の認識結果を共通基盤の結果へ写す。</summary>
    /// <param name="result">OS の認識結果。</param>
    /// <param name="languageTag">OS が実際に使った言語のタグ。</param>
    /// <param name="width">画像の幅（ピクセル）。 位置の範囲を収めるために使う。</param>
    /// <param name="height">画像の高さ（ピクセル）。 位置の範囲を収めるために使う。</param>
    /// <returns>写した結果（行の文字列は持たない）。</returns>
    private static TextRecognitionResult ToResult(OcrResult result, string languageTag, int width, int height)
    {
        var lines = ImmutableArray.CreateBuilder<TextRecognitionLine>(result.Lines.Count);
        foreach (var line in result.Lines)
        {
            var words = ImmutableArray.CreateBuilder<TextRecognitionWord>(line.Words.Count);
            foreach (var word in line.Words)
            {
                if (string.IsNullOrEmpty(word.Text))
                {
                    continue;
                }

                var bounds = ToBounds(word.BoundingRect, width, height);
                if (bounds.Width <= 0 || bounds.Height <= 0)
                {
                    continue;
                }

                words.Add(new TextRecognitionWord(word.Text, bounds));
            }

            if (words.Count > 0)
            {
                lines.Add(new TextRecognitionLine(words.ToImmutable(), line.Text));
            }
        }

        return new TextRecognitionResult(languageTag, lines.ToImmutable(), "Windows.Media.Ocr");
    }

    /// <summary>OS の矩形を画像ピクセルの整数矩形へ写す。</summary>
    /// <param name="rect">OS の矩形（画像ピクセル。 小数を含む）。</param>
    /// <param name="width">画像の幅（ピクセル）。</param>
    /// <param name="height">画像の高さ（ピクセル）。</param>
    /// <returns>画像の内側へ収めた整数矩形。 大きさが無い場合は <see cref="EsRectInt.Empty"/>。</returns>
    private static EsRectInt ToBounds(Windows.Foundation.Rect rect, int width, int height)
    {
        var left = (int)Math.Round(rect.X);
        var top = (int)Math.Round(rect.Y);
        var right = (int)Math.Round(rect.X + rect.Width);
        var bottom = (int)Math.Round(rect.Y + rect.Height);

        left = Math.Clamp(left, 0, width);
        top = Math.Clamp(top, 0, height);
        right = Math.Clamp(right, left, width);
        bottom = Math.Clamp(bottom, top, height);

        return right > left && bottom > top ? EsRectInt.FromLTRB(left, top, right, bottom) : EsRectInt.Empty;
    }
}
