using System.Collections.Immutable;
using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Platform.Core.Ocr;

/// <summary>文字認識で得た 1 行（単語の並びと、エンジンが返した行の文字列）を表す。</summary>
/// <remarks>
/// <b>行の文字列も持つ</b>: エンジンは言語ごとに正しい区切りで行の文字列を返すため、日本語・中国語以外は
/// その文字列をそのまま使うのが最も安定する（PowerToys と同じ判断）。 単語を連結する規則（日本語に空白を入れない等）は
/// 機能アセンブリが単一所有する。<br/>
/// <b>位置は単語の外接矩形の和</b>である（画像ピクセル）。
/// </remarks>
public sealed record TextRecognitionLine
{
    /// <summary>行を構成する単語の並びを取得する（認識した順）。</summary>
    public ImmutableArray<TextRecognitionWord> Words { get; }

    /// <summary>エンジンが返した行の文字列を取得する。</summary>
    /// <value>単語が無い場合は空文字。 エンジンが文字列を返さない場合は空。</value>
    public string Text { get; }

    /// <summary>行の外接矩形（画像ピクセル）を取得する。</summary>
    /// <value>単語の外接矩形の和。 単語が無い場合は <see cref="EsRectInt.Empty"/>。</value>
    public EsRectInt Bounds { get; }

    /// <summary>単語の並びを指定して初期化する（エンジンの行の文字列は持たない）。</summary>
    /// <param name="words">行を構成する単語の並び。</param>
    public TextRecognitionLine(ImmutableArray<TextRecognitionWord> words)
        : this(words, string.Empty)
    {
    }

    /// <summary>単語の並びとエンジンの行の文字列を指定して初期化する。</summary>
    /// <param name="words">行を構成する単語の並び。</param>
    /// <param name="text">エンジンが返した行の文字列。</param>
    public TextRecognitionLine(ImmutableArray<TextRecognitionWord> words, string text)
    {
        Words = words;
        Text = text ?? string.Empty;
        Bounds = ResolveBounds(words);
    }

    /// <summary>単語の外接矩形の和を求める（大きさを持たない単語は無視する）。</summary>
    /// <param name="words">対象の単語。</param>
    /// <returns>外接矩形。 対象が無い場合は <see cref="EsRectInt.Empty"/>。</returns>
    private static EsRectInt ResolveBounds(ImmutableArray<TextRecognitionWord> words)
    {
        var bounds = EsRectInt.Empty;
        var hasBounds = false;
        foreach (var word in words)
        {
            if (word.Bounds.Width <= 0 || word.Bounds.Height <= 0)
            {
                continue;
            }

            bounds = hasBounds ? bounds.Union(word.Bounds) : word.Bounds;
            hasBounds = true;
        }

        return bounds;
    }
}
