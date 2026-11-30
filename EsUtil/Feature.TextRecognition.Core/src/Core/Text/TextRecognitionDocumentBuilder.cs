using System.Collections.Immutable;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Ocr;

namespace EsUtil.Feature.TextRecognition.Core.Text;

/// <summary>認識結果（共通基盤の行と単語）から保存する結果（行の文字列を持つ）を組み立てる。</summary>
/// <remarks>
/// <b>縮小した画像で認識した場合は元画像の座標へ戻す</b>: 長辺の上限を超える画像は縮小してから認識するため、
/// 位置をそのまま保存すると、元画像へ重ねたときに左上へ寄る。 倍率は「元画像 / 認識した画像」の比である。
/// </remarks>
internal static class TextRecognitionDocumentBuilder
{
    /// <summary>認識結果から保存する行を組み立てる。</summary>
    /// <param name="lines">認識した行の並び。</param>
    /// <param name="scaleX">横方向の倍率（元画像の幅 / 認識した画像の幅）。</param>
    /// <param name="scaleY">縦方向の倍率（元画像の高さ / 認識した画像の高さ）。</param>
    /// <param name="width">元画像の幅（ピクセル）。</param>
    /// <param name="height">元画像の高さ（ピクセル）。</param>
    /// <returns>保存する行の並び（位置は元画像ピクセル）。</returns>
    internal static ImmutableArray<TextRecognitionDocumentLine> Build(
        ImmutableArray<TextRecognitionLine> lines,
        double scaleX,
        double scaleY,
        int width,
        int height)
    {
        var result = ImmutableArray.CreateBuilder<TextRecognitionDocumentLine>(lines.Length);
        foreach (var line in lines)
        {
            var words = ImmutableArray.CreateBuilder<TextRecognitionWord>(line.Words.Length);
            foreach (var word in line.Words)
            {
                words.Add(new TextRecognitionWord(word.Text, Scale(word.Bounds, scaleX, scaleY, width, height)));
            }

            if (words.Count == 0)
            {
                continue;
            }

            var bounds = Scale(line.Bounds, scaleX, scaleY, width, height);
            result.Add(new TextRecognitionDocumentLine(
                TextRecognitionLineComposer.Compose(line.Words),
                bounds,
                words.ToImmutable()));
        }

        return result.ToImmutable();
    }

    /// <summary>認識した画像の矩形を元画像の矩形へ写す。</summary>
    /// <param name="rect">認識した画像での矩形（ピクセル）。</param>
    /// <param name="scaleX">横方向の倍率。</param>
    /// <param name="scaleY">縦方向の倍率。</param>
    /// <param name="width">元画像の幅（ピクセル）。</param>
    /// <param name="height">元画像の高さ（ピクセル）。</param>
    /// <returns>元画像の内側へ収めた矩形。</returns>
    private static EsRectInt Scale(EsRectInt rect, double scaleX, double scaleY, int width, int height)
    {
        var left = Clamp(rect.X * scaleX, width);
        var top = Clamp(rect.Y * scaleY, height);
        var right = Clamp(rect.Right * scaleX, width);
        var bottom = Clamp(rect.Bottom * scaleY, height);

        return right > left && bottom > top ? EsRectInt.FromLTRB(left, top, right, bottom) : EsRectInt.Empty;
    }

    /// <summary>座標を丸めて範囲へ収める。</summary>
    /// <param name="value">座標。</param>
    /// <param name="max">上限（ピクセル）。</param>
    /// <returns>0〜<paramref name="max"/> の整数。</returns>
    private static int Clamp(double value, int max)
        => Math.Clamp((int)Math.Round(value), 0, Math.Max(max, 0));
}
