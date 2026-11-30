using System.Collections.Immutable;
using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Platform.Core.Ocr;

/// <summary>文字認識で得た 1 行（単語の並び）を表す。</summary>
/// <remarks>
/// <b>行の文字列は持たない</b>: 単語をどのように連結するか（日本語に空白を入れない等）は提示の都合であり、
/// 連結の規則は機能アセンブリが単一所有する。<br/>
/// <b>位置は単語の外接矩形の和</b>である（画像ピクセル）。
/// </remarks>
public sealed record TextRecognitionLine
{
    /// <summary>行を構成する単語の並びを取得する（認識した順）。</summary>
    public ImmutableArray<TextRecognitionWord> Words { get; }

    /// <summary>行の外接矩形（画像ピクセル）を取得する。</summary>
    /// <value>単語の外接矩形の和。 単語が無い場合は <see cref="EsRectInt.Empty"/>。</value>
    public EsRectInt Bounds { get; }

    /// <summary>単語の並びを指定して初期化する。</summary>
    /// <param name="words">行を構成する単語の並び。</param>
    public TextRecognitionLine(ImmutableArray<TextRecognitionWord> words)
    {
        Words = words;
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
