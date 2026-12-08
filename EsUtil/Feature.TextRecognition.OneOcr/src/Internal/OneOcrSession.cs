using System.Collections.Immutable;
using EsUtil.Platform.Core;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Ocr;

namespace EsUtil.Feature.TextRecognition.OneOcr.Internal;

/// <summary>Snipping Tool のネイティブ OCR（<c>oneocr.dll</c>）を呼ぶセッション。</summary>
/// <remarks>
/// <b>パイプラインは使い回す</b>（作成にモデルの読み込みを伴うため、認識のたびに作らない）。<br/>
/// <b>コピーしない</b>: DLL とモデルは Snipping Tool のインストール先のファイルをそのまま読む。<br/>
/// <b>スレッドセーフではない</b>: 呼び出しは <see cref="OneOcrEngine"/> が直列化する。
/// </remarks>
internal sealed class OneOcrSession
{
    /// <summary>モデルの鍵（Snipping Tool が同梱する値。 変更すると読み込めない）。</summary>
    private const string ModelKey = "kj)TGtrK>f]b[Piow.gU+nC@s\"\"\"\"\"\"4";

    /// <summary>1 回の認識で受け取る行の上限。</summary>
    private const long MaxRecognitionLineCount = 1000;

    /// <summary>BGRA を表す画像の形式。</summary>
    private const int BgraImageType = 3;

    /// <summary>初期化のオプション。</summary>
    private readonly long _context;

    /// <summary>認識のパイプライン。</summary>
    private readonly long _pipeline;

    /// <summary>実行のオプション。</summary>
    private readonly long _options;

    /// <summary>作成済みの資源を指定して初期化する。</summary>
    /// <param name="context">初期化のオプション。</param>
    /// <param name="pipeline">認識のパイプライン。</param>
    /// <param name="options">実行のオプション。</param>
    private OneOcrSession(long context, long pipeline, long options)
    {
        _context = context;
        _pipeline = pipeline;
        _options = options;
    }

    /// <summary>ネイティブの資源を初期化する。</summary>
    /// <param name="files">DLL とモデルの置き場所。</param>
    /// <returns>初期化したセッション。 初期化できない場合は <see langword="null"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="files"/> が null の場合。</exception>
    internal static OneOcrSession? TryCreate(OneOcrFiles files)
    {
        ArgumentNullException.ThrowIfNull(files);
        if (!OneOcrNative.TryRegisterResolver(files.Library, files.Runtime))
        {
            return null;
        }

        try
        {
            if (OneOcrNative.CreateOcrInitOptions(out var context) != 0)
            {
                return null;
            }

            // モデルの遅延読み込みを無効にする（最初の認識で失敗するより、作成時に失敗させる）
            if (OneOcrNative.OcrInitOptionsSetUseModelDelayLoad(context, 0) != 0)
            {
                return null;
            }

            if (OneOcrNative.CreateOcrPipeline(files.Model, ModelKey, context, out var pipeline) != 0)
            {
                return null;
            }

            if (OneOcrNative.CreateOcrProcessOptions(out var options) != 0)
            {
                return null;
            }

            if (OneOcrNative.OcrProcessOptionsSetMaxRecognitionLineCount(options, MaxRecognitionLineCount) != 0)
            {
                return null;
            }

            return new OneOcrSession(context, pipeline, options);
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // DLL を読み込めない環境（Snipping Tool が壊れている等）は「利用できない」として扱う
            return null;
        }
    }

    /// <summary>画像を認識する。</summary>
    /// <param name="image">認識する画像（BGRA）。</param>
    /// <param name="languageTag">結果へ残す言語のタグ（OneOCR は言語を指定しない）。</param>
    /// <param name="cancellationToken">処理の取り消し。</param>
    /// <returns>認識結果。 認識できない場合は <see langword="null"/>。</returns>
    internal TextRecognitionResult? Recognize(
        EsReadOnlyBitmap image,
        string languageTag,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var width = image.Width;
        var height = image.Height;
        var rowBytes = width * EsReadOnlyBitmap.BytesPerPixel;
        var pixels = Pack(image, rowBytes);

        var handle = System.Runtime.InteropServices.GCHandle.Alloc(
            pixels,
            System.Runtime.InteropServices.GCHandleType.Pinned);
        try
        {
            var native = new OneOcrImage
            {
                Type = BgraImageType,
                Columns = width,
                Rows = height,
                Reserved = 0,
                Step = rowBytes,
                Data = handle.AddrOfPinnedObject(),
            };

            if (OneOcrNative.RunOcrPipeline(_pipeline, ref native, _options, out var instance) != 0)
            {
                return null;
            }

            var lines = ReadLines(instance, width, height);
            return new TextRecognitionResult(languageTag, lines, "OneOCR");
        }
        finally
        {
            handle.Free();
        }
    }

    /// <summary>画像のピクセルを 1 行の隙間がない配列へ写す。</summary>
    /// <param name="image">写す画像。</param>
    /// <param name="rowBytes">1 行のバイト数。</param>
    /// <returns>写したピクセル。</returns>
    private static byte[] Pack(EsReadOnlyBitmap image, int rowBytes)
    {
        var pixels = new byte[rowBytes * image.Height];
        var source = image.ReadOnlyPixels;
        var stride = image.Stride;
        if (stride < 0)
        {
            // 下から上の並びの画像は、上の行から順に詰め直す
            stride = -stride;
            for (var y = 0; y < image.Height; y++)
            {
                source.Slice((image.Height - 1 - y) * stride, rowBytes).CopyTo(pixels.AsSpan(y * rowBytes, rowBytes));
            }

            return pixels;
        }

        for (var y = 0; y < image.Height; y++)
        {
            source.Slice(y * stride, rowBytes).CopyTo(pixels.AsSpan(y * rowBytes, rowBytes));
        }

        return pixels;
    }

    /// <summary>認識の結果から行と単語を読み取る。</summary>
    /// <param name="instance">認識の結果。</param>
    /// <param name="width">画像の幅（ピクセル）。</param>
    /// <param name="height">画像の高さ（ピクセル）。</param>
    /// <returns>行の並び（上から下・左から右の順）。</returns>
    private static ImmutableArray<TextRecognitionLine> ReadLines(long instance, int width, int height)
    {
        if (OneOcrNative.GetOcrLineCount(instance, out var lineCount) != 0 || lineCount <= 0)
        {
            return [];
        }

        var lines = ImmutableArray.CreateBuilder<TextRecognitionLine>((int)lineCount);
        for (var i = 0; i < lineCount; i++)
        {
            if (OneOcrNative.GetOcrLine(instance, i, out var line) != 0 || line == 0)
            {
                continue;
            }

            if (OneOcrNative.GetOcrLineContent(line, out var lineContent) != 0)
            {
                continue;
            }

            var words = ReadWords(line, width, height);
            if (words.IsDefaultOrEmpty)
            {
                continue;
            }

            var text = System.Runtime.InteropServices.Marshal.PtrToStringUTF8(lineContent) ?? string.Empty;
            lines.Add(new TextRecognitionLine(words, text));
        }

        return lines.ToImmutable();
    }

    /// <summary>行の単語を読み取る。</summary>
    /// <param name="line">行。</param>
    /// <param name="width">画像の幅（ピクセル）。</param>
    /// <param name="height">画像の高さ（ピクセル）。</param>
    /// <returns>単語の並び。</returns>
    private static ImmutableArray<TextRecognitionWord> ReadWords(long line, int width, int height)
    {
        if (OneOcrNative.GetOcrLineWordCount(line, out var wordCount) != 0 || wordCount <= 0)
        {
            return [];
        }

        var words = ImmutableArray.CreateBuilder<TextRecognitionWord>((int)wordCount);
        for (var i = 0; i < wordCount; i++)
        {
            if (OneOcrNative.GetOcrWord(line, i, out var word) != 0 || word == 0)
            {
                continue;
            }

            if (OneOcrNative.GetOcrWordContent(word, out var content) != 0)
            {
                continue;
            }

            var text = System.Runtime.InteropServices.Marshal.PtrToStringUTF8(content);
            if (string.IsNullOrEmpty(text) || OneOcrNative.GetOcrWordBoundingBox(word, out var box) != 0)
            {
                continue;
            }

            var bounds = ToBounds(box, width, height);
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                continue;
            }

            words.Add(new TextRecognitionWord(text, bounds));
        }

        return words.ToImmutable();
    }

    /// <summary>4 点の外接枠を画像ピクセルの整数矩形へ写す。</summary>
    /// <param name="pointer">4 点の外接枠へのポインター。</param>
    /// <param name="width">画像の幅（ピクセル）。</param>
    /// <param name="height">画像の高さ（ピクセル）。</param>
    /// <returns>画像の内側へ収めた整数矩形。 大きさが無い場合は <see cref="EsRectInt.Empty"/>。</returns>
    private static unsafe EsRectInt ToBounds(nint pointer, int width, int height)
    {
        var quad = *(OneOcrQuad*)pointer;
        var left = MathF.Min(MathF.Min(quad.X1, quad.X2), MathF.Min(quad.X3, quad.X4));
        var top = MathF.Min(MathF.Min(quad.Y1, quad.Y2), MathF.Min(quad.Y3, quad.Y4));
        var right = MathF.Max(MathF.Max(quad.X1, quad.X2), MathF.Max(quad.X3, quad.X4));
        var bottom = MathF.Max(MathF.Max(quad.Y1, quad.Y2), MathF.Max(quad.Y3, quad.Y4));

        var x = Math.Clamp((int)MathF.Round(left), 0, width);
        var y = Math.Clamp((int)MathF.Round(top), 0, height);
        var rightEdge = Math.Clamp((int)MathF.Round(right), x, width);
        var bottomEdge = Math.Clamp((int)MathF.Round(bottom), y, height);

        return rightEdge > x && bottomEdge > y ? EsRectInt.FromLTRB(x, y, rightEdge, bottomEdge) : EsRectInt.Empty;
    }
}
