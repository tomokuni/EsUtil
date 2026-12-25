using System.Buffers;
using System.Collections.Immutable;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Ocr;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace EsUtil.Feature.TextRecognition.RapidOcr.Internal;

/// <summary>RapidOCR（PP-OCRv5）の検出と認識を 1 回分実行する（ONNX のセッションを保持する）。</summary>
/// <remarks>
/// <b>手順</b>:
/// <list type="number">
/// <item><description>検出モデルへ渡すため、長辺を上限へ縮めた画像を作る（BGR・ImageNet の平均と標準偏差で正規化）。</description></item>
/// <item><description>確率の地図を 2 値化して文字の領域を求め、元の画像の座標へ戻す。</description></item>
/// <item><description>領域ごとに高さ 48 ピクセルへ拡大し、認識モデルで文字列へ復号する（CTC・貪欲法）。</description></item>
/// </list>
/// <b>セッションは使い回す</b>。 <see cref="InferenceSession.Run(System.Collections.Generic.IReadOnlyCollection{Microsoft.ML.OnnxRuntime.NamedOnnxValue})"/> は
/// 複数のスレッドから呼べるため、生成は <see cref="Lazy{T}"/> で 1 回だけ行う。<br/>
/// <b>モデルが無い場合は生成しない</b>（<see cref="RapidOcrTextRecognizer.GetAvailability"/> が先に確かめる）。
/// </remarks>
internal sealed class RapidOcrEngine : IDisposable
{
    /// <summary>検出の正規化に使う平均（ImageNet。 PaddleOCR と同じ）。</summary>
    private static readonly double[] s_detectionMean = [0.485, 0.456, 0.406];

    /// <summary>検出の正規化に使う標準偏差（ImageNet。 PaddleOCR と同じ）。</summary>
    private static readonly double[] s_detectionStd = [0.229, 0.224, 0.225];

    /// <summary>調整値（補正済み）。</summary>
    private readonly RapidOcrOptions _options;

    /// <summary>モデルの置き場所。</summary>
    private readonly RapidOcrModelFiles _files;

    /// <summary>検出のセッション（初回だけ生成する）。</summary>
    private readonly Lazy<InferenceSession> _detection;

    /// <summary>認識のセッション（初回だけ生成する）。</summary>
    private readonly Lazy<InferenceSession> _recognition;

    /// <summary>認識の辞書（初回だけ読む）。</summary>
    private readonly Lazy<RapidOcrDictionary> _dictionary;

    /// <summary>エンジンを初期化する。</summary>
    /// <param name="files">モデルの置き場所。</param>
    /// <param name="options">調整値。</param>
    /// <exception cref="ArgumentNullException"><paramref name="files"/> または <paramref name="options"/> が null の場合。</exception>
    internal RapidOcrEngine(RapidOcrModelFiles files, RapidOcrOptions options)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(options);

        _files = files;
        _options = options.Normalize();
        _detection = new Lazy<InferenceSession>(() => new InferenceSession(_files.DetectionModel));
        _recognition = new Lazy<InferenceSession>(() => new InferenceSession(_files.RecognitionModel));
        _dictionary = new Lazy<RapidOcrDictionary>(() => new RapidOcrDictionary(_files.Dictionary));
    }

    /// <summary>画像を認識する。</summary>
    /// <param name="image">認識する画像（読み取り専用）。 破棄はしない。</param>
    /// <param name="languageTag">結果に残す言語のタグ。</param>
    /// <param name="cancellationToken">処理の取り消し。</param>
    /// <returns>認識した行（位置は元画像ピクセル）。 文字が無い場合は空。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="image"/> が null の場合。</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> が取り消された場合。</exception>
    internal TextRecognitionResult Recognize(
        EsReadOnlyBitmap image, string languageTag, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(image);
        cancellationToken.ThrowIfCancellationRequested();

        var source = RapidOcrImage.From(image);
        var scale = Math.Min(1.0, _options.DetectionInputLimit / (double)Math.Max(source.Width, source.Height));
        var inputWidth = Math.Max(32, (int)Math.Round(source.Width * scale / 32) * 32);
        var inputHeight = Math.Max(32, (int)Math.Round(source.Height * scale / 32) * 32);

        var (detectionInput, detectionBuffer) = BuildDetectionInput(source, inputWidth, inputHeight);
        List<RapidOcrTextBox> boxes;
        int mapWidth;
        int mapHeight;
        try
        {
            var detectionInputName = ResolveInputName(_detection.Value);
            using var detectionOutput = _detection.Value.Run(
                [NamedOnnxValue.CreateFromTensor(detectionInputName, detectionInput)]);
            var probability = detectionOutput[0].AsTensor<float>();
            mapWidth = probability.Dimensions[3];
            mapHeight = probability.Dimensions[2];

            boxes = RapidOcrDbPostProcessor.FindBoxes(
                (x, y) => probability[0, 0, y, x],
                mapWidth,
                mapHeight,
                _options.DetectionThreshold,
                _options.UnclipRatio);
        }
        finally
        {
            ArrayPool<float>.Shared.Return(detectionBuffer, clearArray: false);
        }

        var scaleX = source.Width / (double)mapWidth;
        var scaleY = source.Height / (double)mapHeight;
        var lines = ImmutableArray.CreateBuilder<TextRecognitionLine>(boxes.Count);
        foreach (var box in boxes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var bounds = new EsRectInt(
                    (int)Math.Floor(box.Bounds.X * scaleX),
                    (int)Math.Floor(box.Bounds.Y * scaleY),
                    (int)Math.Ceiling(box.Bounds.Width * scaleX),
                    (int)Math.Ceiling(box.Bounds.Height * scaleY))
                .Intersect(new EsRectInt(0, 0, source.Width, source.Height));

            if (bounds.Height < _options.MinimumLineHeight || bounds.Width <= 0)
            {
                continue;
            }

            var (text, score) = RecognizeLine(source, bounds, cancellationToken);
            if (string.IsNullOrWhiteSpace(text) || score < _options.MinimumTextScore)
            {
                continue;
            }

            var word = new TextRecognitionWord(text, bounds);
            lines.Add(new TextRecognitionLine(ImmutableArray.Create(word), text));
        }

        return new TextRecognitionResult(languageTag, lines.ToImmutable(), "RapidOCR");
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_detection.IsValueCreated)
        {
            _detection.Value.Dispose();
        }

        if (_recognition.IsValueCreated)
        {
            _recognition.Value.Dispose();
        }
    }

    /// <summary>検出モデルへ渡す入力を作る（縮小・BGR・正規化）。</summary>
    /// <param name="source">元の画像。</param>
    /// <param name="width">入力の幅。</param>
    /// <param name="height">入力の高さ。</param>
    /// <returns>入力のテンソルと、推論の完了後にプールへ返すバッファ。</returns>
    private static (DenseTensor<float> Tensor, float[] Buffer) BuildDetectionInput(
        RapidOcrImage source, int width, int height)
    {
        var elementCount = checked(3 * height * width);
        var buffer = ArrayPool<float>.Shared.Rent(elementCount);
        try
        {
            var tensor = new DenseTensor<float>(buffer.AsMemory(0, elementCount), [1, 3, height, width]);
            for (var y = 0; y < height; y++)
            {
                var sourceY = (((y + 0.5) / height) * source.Height) - 0.5;
                for (var x = 0; x < width; x++)
                {
                    var sourceX = (((x + 0.5) / width) * source.Width) - 0.5;
                    var (b, g, r) = source.SampleBilinear(sourceX, sourceY);
                    tensor[0, 0, y, x] = (float)((b / 255.0 - s_detectionMean[0]) / s_detectionStd[0]);
                    tensor[0, 1, y, x] = (float)((g / 255.0 - s_detectionMean[1]) / s_detectionStd[1]);
                    tensor[0, 2, y, x] = (float)((r / 255.0 - s_detectionMean[2]) / s_detectionStd[2]);
                }
            }

            return (tensor, buffer);
        }
        catch
        {
            // テンソルの生成に失敗しても借用したバッファだけを返し、元の例外は呼び出し側へ伝える
            ArrayPool<float>.Shared.Return(buffer, clearArray: false);
            throw;
        }
    }

    /// <summary>1 行の領域を認識する。</summary>
    /// <param name="source">元の画像。</param>
    /// <param name="bounds">行の領域（元画像ピクセル）。</param>
    /// <param name="cancellationToken">処理の取り消し。</param>
    /// <returns>認識した文字列と確信度。</returns>
    private (string Text, double Score) RecognizeLine(
        RapidOcrImage source, EsRectInt bounds, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var height = _options.RecognitionHeight;
        var width = Math.Clamp(
            (int)Math.Round(height * (double)bounds.Width / bounds.Height),
            8,
            _options.MaxRecognitionWidth);

        var recognitionInputName = ResolveInputName(_recognition.Value);
        var elementCount = checked(3 * height * width);
        var buffer = ArrayPool<float>.Shared.Rent(elementCount);
        try
        {
            var tensor = new DenseTensor<float>(buffer.AsMemory(0, elementCount), [1, 3, height, width]);
            for (var y = 0; y < height; y++)
            {
                var sourceY = bounds.Y + (((y + 0.5) / height) * bounds.Height) - 0.5;
                for (var x = 0; x < width; x++)
                {
                    var sourceX = bounds.X + (((x + 0.5) / width) * bounds.Width) - 0.5;
                    var (b, g, r) = source.SampleBilinear(sourceX, sourceY);

                    // 認識の正規化は平均 0.5・標準偏差 0.5（検出とは異なる。 PaddleOCR と同じ）
                    tensor[0, 0, y, x] = (float)(b / 255.0 - 0.5);
                    tensor[0, 1, y, x] = (float)(g / 255.0 - 0.5);
                    tensor[0, 2, y, x] = (float)(r / 255.0 - 0.5);
                }
            }

            using var output = _recognition.Value.Run(
                [NamedOnnxValue.CreateFromTensor(recognitionInputName, tensor)]);
            var logits = output[0].AsTensor<float>();
            var timeSteps = logits.Dimensions[1];
            var classCount = logits.Dimensions[2];

            var (text, score) = RapidOcrCtcDecoder.Decode(
                (step, index) => logits[0, step, index], timeSteps, classCount, _dictionary.Value);

            return (text.Trim(), score);
        }
        finally
        {
            ArrayPool<float>.Shared.Return(buffer, clearArray: false);
        }
    }

    /// <summary>セッションの入力の名前を求める（ONNX の入力は 1 つだけである）。</summary>
    /// <param name="session">対象のセッション。</param>
    /// <returns>入力の名前。</returns>
    /// <exception cref="InvalidOperationException">入力が無い場合。</exception>
    private static string ResolveInputName(InferenceSession session)
    {
        foreach (var name in session.InputMetadata.Keys)
        {
            return name;
        }

        throw new InvalidOperationException("ONNX のモデルに入力がありません。");
    }
}