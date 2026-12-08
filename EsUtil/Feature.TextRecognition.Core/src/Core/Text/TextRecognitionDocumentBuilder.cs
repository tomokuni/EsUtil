using System.Collections.Immutable;
using EsUtil.Feature.TextRecognition.Core.Formatting;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Ocr;

namespace EsUtil.Feature.TextRecognition.Core.Text;

/// <summary>認識結果（共通基盤の行と単語）から保存する結果（行の文字列を持つ）を組み立てる。</summary>
/// <remarks>
/// <b>位置は前処理した画像から元画像の座標へ戻す</b>: 小さい文字の認識率を上げるため拡大してから認識するため、
/// 位置をそのまま保存すると元画像へ重ねたときにずれる。 戻す式は <c>(位置 - 余白) / 倍率</c> である。<br/>
/// <b>行の文字列は言語に応じて選ぶ</b>: 日本語・中国語は単語を文字種の規則で連結し、それ以外はエンジンの行の文字列を使う
/// （規則は <see cref="OcrTextFormatter"/> が単一所有する）。
/// </remarks>
internal static class TextRecognitionDocumentBuilder
{
    /// <summary>認識結果から保存する行を組み立てる。</summary>
    /// <param name="lines">認識した行の並び。</param>
    /// <param name="scaleX">元画像から認識用の画像への横の倍率。</param>
    /// <param name="scaleY">元画像から認識用の画像への縦の倍率。</param>
    /// <param name="offsetX">認識用の画像での元画像の左端（余白の幅）。</param>
    /// <param name="offsetY">認識用の画像での元画像の上端（余白の高さ）。</param>
    /// <param name="width">元画像の幅（ピクセル）。</param>
    /// <param name="height">元画像の高さ（ピクセル）。</param>
    /// <param name="languageTag">実際に使われた言語のタグ。</param>
    /// <returns>保存する行の並び（位置は元画像ピクセル）。</returns>
    internal static ImmutableArray<TextRecognitionDocumentLine> Build(
        ImmutableArray<TextRecognitionLine> lines,
        double scaleX,
        double scaleY,
        int offsetX,
        int offsetY,
        int width,
        int height,
        string languageTag)
    {
        var usesSpaces = OcrTextFormatter.UsesSpaces(languageTag);
        var result = ImmutableArray.CreateBuilder<TextRecognitionDocumentLine>(lines.Length);
        foreach (var line in lines)
        {
            var words = ImmutableArray.CreateBuilder<TextRecognitionWord>(line.Words.Length);
            foreach (var word in line.Words)
            {
                var bounds = ToSource(word.Bounds, scaleX, scaleY, offsetX, offsetY, width, height);
                if (bounds.Width <= 0 || bounds.Height <= 0)
                {
                    continue;
                }

                words.Add(new TextRecognitionWord(word.Text, bounds));
            }

            if (words.Count == 0)
            {
                continue;
            }

            var lineBounds = ToSource(line.Bounds, scaleX, scaleY, offsetX, offsetY, width, height);
            if (lineBounds.Width <= 0 || lineBounds.Height <= 0)
            {
                continue;
            }

            // 日本語・中国語は連結した文字列を、それ以外はエンジンの行の文字列も残す（取り出しで使い分ける）
            var joined = OcrTextFormatter.JoinCjkAwareWords(line.Words);
            var text = usesSpaces && !string.IsNullOrEmpty(line.Text) ? line.Text : joined;
            result.Add(new TextRecognitionDocumentLine(text, lineBounds, words.ToImmutable(), line.Text));
        }

        return result.ToImmutable();
    }

    /// <summary>認識用の画像の矩形を元画像の矩形へ写す。</summary>
    /// <param name="rect">認識用の画像での矩形（ピクセル）。</param>
    /// <param name="scaleX">横の倍率。</param>
    /// <param name="scaleY">縦の倍率。</param>
    /// <param name="offsetX">余白の幅。</param>
    /// <param name="offsetY">余白の高さ。</param>
    /// <param name="width">元画像の幅（ピクセル）。</param>
    /// <param name="height">元画像の高さ（ピクセル）。</param>
    /// <returns>元画像の内側へ収めた矩形。</returns>
    private static EsRectInt ToSource(
        EsRectInt rect, double scaleX, double scaleY, int offsetX, int offsetY, int width, int height)
    {
        var left = Clamp((rect.X - offsetX) / scaleX, width, floor: true);
        var top = Clamp((rect.Y - offsetY) / scaleY, height, floor: true);
        var right = Clamp((rect.Right - offsetX) / scaleX, width, floor: false);
        var bottom = Clamp((rect.Bottom - offsetY) / scaleY, height, floor: false);

        return right > left && bottom > top ? EsRectInt.FromLTRB(left, top, right, bottom) : EsRectInt.Empty;
    }

    /// <summary>座標を丸めて範囲へ収める。</summary>
    /// <param name="value">座標（元画像のピクセル）。</param>
    /// <param name="max">上限（ピクセル）。</param>
    /// <param name="floor">切り捨てる場合は true（左上の端）。 四捨五入する場合は false（右下の端）。</param>
    /// <returns>0〜<paramref name="max"/> の整数。</returns>
    private static int Clamp(double value, int max, bool floor)
    {
        if (!double.IsFinite(value))
        {
            return 0;
        }

        var rounded = floor ? (int)Math.Floor(value) : (int)Math.Round(value);
        return Math.Clamp(rounded, 0, Math.Max(max, 0));
    }
}