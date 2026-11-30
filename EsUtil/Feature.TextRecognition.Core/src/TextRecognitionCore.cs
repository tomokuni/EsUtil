using EsUtil.Feature.TextRecognition.Core.Language;
using EsUtil.Feature.TextRecognition.Core.Logging;
using EsUtil.Feature.TextRecognition.Core.Text;
using EsUtil.Platform.Core;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Ocr;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace EsUtil.Feature.TextRecognition;

/// <summary>文字認識の窓口（認識・結果の保存と読み込み）。</summary>
/// <remarks>
/// <b>認識の手順を単一所有する</b>:
/// <list type="number">
/// <item><description>利用できる言語から使う言語を選ぶ（日本語 → 英語 → 取得できた先頭）。</description></item>
/// <item><description>長辺がエンジンの上限を超える画像は縮小する（元画像は変更しない）。</description></item>
/// <item><description>認識し、行の文字列を組み立て、位置を元画像ピクセルへ戻す。</description></item>
/// </list>
/// <b>結果の JSON も本クラスが読み書きする</b>（パスは <see cref="TextRecognitionJson.GetDocumentPath"/> が決める）。<br/>
/// <b>回復できる失敗は値で返す</b>（<see langword="null"/>。 例外は投げない）。 記録は本クラスが行う。
/// </remarks>
public sealed class TextRecognitionCore
{
    private readonly ITextRecognizer _recognizer;
    private readonly ILogger _logger;
    private readonly TextRecognitionOptions _options;

    /// <summary>文字認識の窓口を初期化する。</summary>
    /// <param name="recognizer">文字を認識する手段。</param>
    /// <param name="logger">ロガー。 null の場合は何も記録しない。</param>
    /// <param name="options">調整値。 null の場合は <see cref="TextRecognitionOptions.Default"/>。</param>
    /// <exception cref="ArgumentNullException"><paramref name="recognizer"/> が null の場合。</exception>
    public TextRecognitionCore(
        ITextRecognizer recognizer,
        ILogger? logger = null,
        TextRecognitionOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(recognizer);
        _recognizer = recognizer;
        _logger = logger ?? NullLogger.Instance;
        _options = options ?? TextRecognitionOptions.Default;
    }

    /// <summary>認識に使うエンジンの名前を取得する。</summary>
    public string EngineName => _recognizer.EngineName;

    /// <summary>認識を実行できるかどうかと、使える言語を取得する。</summary>
    /// <returns>利用可否・言語・長辺の上限。</returns>
    public TextRecognitionAvailability Availability => _recognizer.GetAvailability();

    /// <summary>ログの接頭辞を取得または設定する。</summary>
    /// <value>既定は <c>[TextRecognition]</c>。</value>
    /// <remarks>接頭辞はアセンブリ単位で 1 つのため、設定すると本アセンブリのすべてのログに効く。</remarks>
    public static string LogPrefix
    {
        get => TextRecognitionLogMessage.Prefix;
        set => TextRecognitionLogMessage.Prefix = value;
    }

    /// <summary>画像を文字認識する。</summary>
    /// <param name="image">認識する画像（読み取り専用）。 破棄は呼び出し側が行う。</param>
    /// <param name="cancellationToken">処理の取り消し。</param>
    /// <returns>認識結果。 実行できない・認識できなかった場合は <see langword="null"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="image"/> が null の場合。</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> が取り消された場合。</exception>
    /// <remarks>
    /// <b>元画像は変更しない</b>（縮小は新しい画像を作る）。<br/>
    /// <b>結果の位置は元画像ピクセル</b>である（縮小して認識した場合も元の座標へ戻す）。
    /// </remarks>
    public async Task<TextRecognitionDocument?> RecognizeAsync(
        EsReadOnlyBitmap image,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(image);

        var availability = _recognizer.GetAvailability();
        var language = TextRecognitionLanguageSelection.Select(availability.Languages, _options.PreferredLanguageTags);
        if (language is null)
        {
            _logger.LogUnavailable();
            return null;
        }

        EsBitmap? scaled = null;
        EsReadOnlyBitmap? scaledRead = null;
        try
        {
            var width = image.Width;
            var height = image.Height;
            var scaleX = 1d;
            var scaleY = 1d;
            var source = image;

            var maxDimension = _recognizer.MaxImageDimension;
            if (maxDimension > 0 && Math.Max(width, height) > maxDimension)
            {
                // 縮小した画像は凍結して 0 コピーで認識へ渡し、結果の位置は元画像の座標へ戻す
                scaled = image.Resize(maxDimension);
                scaled.SetReadOnly();
                scaledRead = EsReadOnlyBitmap.FromBitmap(scaled);
                source = scaledRead;
                scaleX = (double)width / scaled.Width;
                scaleY = (double)height / scaled.Height;
            }

            var result = await _recognizer.RecognizeAsync(source, language, cancellationToken).ConfigureAwait(false);
            if (result is null)
            {
                _logger.LogNotRecognized();
                return null;
            }

            var lines = TextRecognitionDocumentBuilder.Build(result.Lines, scaleX, scaleY, width, height);
            var document = new TextRecognitionDocument(width, height, result.LanguageTag, EngineName, lines);
            _logger.LogRecognized(lines.Length, result.LanguageTag, width, height);
            return document;
        }
        catch (OperationCanceledException)
        {
            // 取り消しは呼び出し側の指示であり障害ではない（呼び出し側へ伝える）
            throw;
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            _logger.LogFailed(ex);
            return null;
        }
        finally
        {
            scaledRead?.Dispose();
            scaled?.Dispose();
        }
    }

    /// <summary>画像に対応する認識結果を読み込む。</summary>
    /// <param name="imagePath">元画像のパス。</param>
    /// <returns>読み込んだ結果。 ファイルが無い・読み込めない場合は <see langword="null"/>。</returns>
    /// <exception cref="ArgumentException"><paramref name="imagePath"/> が空白の場合。</exception>
    /// <remarks>
    /// <b>画像の寸法は確かめない</b>（呼び出し側が現在の画像と比べる）。 保存した結果の位置は元画像ピクセルであるため、
    /// 別の大きさの画像へ重ねると位置がずれる。
    /// </remarks>
    public TextRecognitionDocument? TryLoadForImage(string imagePath)
    {
        var documentPath = TextRecognitionJson.GetDocumentPath(imagePath);
        if (!File.Exists(documentPath))
        {
            return null;
        }

        try
        {
            return TextRecognitionJson.Load(documentPath);
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            _logger.LogLoadFailed(ex, documentPath);
            return null;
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
            _logger.LogSaved(documentPath);
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            _logger.LogSaveFailed(ex, documentPath);
            throw;
        }
    }
}
