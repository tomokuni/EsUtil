using System.Collections.Immutable;
using EsUtil.Feature.TextRecognition.Core.Geometry;
using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.TextRecognition;

/// <summary>文字認識の結果を重ねて表示するための描画計画を解決する（提示層）。</summary>
/// <remarks>
/// <b>画像の表示矩形を受け取り、表示座標（DIP）の矩形へ写す</b>: 倍率と位置の解決を 1 か所へ集約し、
/// 4 つの UI で同じ位置に重なるようにする。<br/>
/// <b>コントロール化を前提としない</b>: 入力の受付・再描画の予約・要素の配置は UI が行う。
/// </remarks>
public sealed class TextRecognitionPresenter(TextRecognitionAppearance? appearance = null)
{
    /// <summary>文字の大きさの下限（DIP）。</summary>
    private const double MinFontSize = 6;

    /// <summary>文字の大きさの上限（DIP）。</summary>
    private const double MaxFontSize = 512;

    private TextRecognitionAppearance _appearance = (appearance ?? TextRecognitionAppearance.Default).Normalize();

    /// <summary>重ね表示の外観を取得または設定する。</summary>
    /// <value>設定した値は安全域へ補正して保持する。</value>
    public TextRecognitionAppearance Appearance
    {
        get => _appearance;
        set => _appearance = (value ?? TextRecognitionAppearance.Default).Normalize();
    }

    /// <summary>結果と画像の表示矩形から描画計画を解決する。</summary>
    /// <param name="document">表示する結果。</param>
    /// <param name="imageDisplayRect">画像の表示矩形（プレビューの座標・DIP）。</param>
    /// <returns>描画計画。 結果が空・表示矩形が不正な場合は <see cref="TextRecognitionDrawPlan.Empty"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="document"/> が null の場合。</exception>
    /// <remarks>
    /// <b>文字の位置は行の外接矩形</b>を使う（単語ごとに囲むと細かくちらつき、読みにくい）。
    /// 余白は元画像ピクセルで与えるため、拡大しても文字との間隔が保たれる。<br/>
    /// <b>文字の大きさは行の高さから決める</b>（元画像の文字の大きさに追従し、拡大しても同じ比で見える）。
    /// </remarks>
    public TextRecognitionDrawPlan ResolveDrawPlan(TextRecognitionDocument document, EsRect imageDisplayRect)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (document.ImageWidth <= 0
            || document.ImageHeight <= 0
            || !IsValid(imageDisplayRect)
            || document.Lines.IsDefaultOrEmpty)
        {
            return TextRecognitionDrawPlan.Empty;
        }

        var scaleX = imageDisplayRect.Width / document.ImageWidth;
        var scaleY = imageDisplayRect.Height / document.ImageHeight;
        var padding = Appearance.LinePadding;

        var lineRects = ImmutableArray.CreateBuilder<EsRect>(document.Lines.Length);
        var lines = ImmutableArray.CreateBuilder<TextRecognitionDrawLine>(document.Lines.Length);
        foreach (var line in document.Lines)
        {
            if (line.Bounds.Width <= 0 || line.Bounds.Height <= 0)
            {
                continue;
            }

            var rect = new EsRect(
                    imageDisplayRect.X + (line.Bounds.X - padding) * scaleX,
                    imageDisplayRect.Y + (line.Bounds.Y - padding) * scaleY,
                    (line.Bounds.Width + (padding * 2)) * scaleX,
                    (line.Bounds.Height + (padding * 2)) * scaleY)
                .Intersect(imageDisplayRect);

            if (rect.Width <= 0 || rect.Height <= 0)
            {
                continue;
            }

            lineRects.Add(rect);
            lines.Add(new TextRecognitionDrawLine(
                rect,
                line.Text,
                Math.Clamp(line.Bounds.Height * scaleY * Appearance.FontScale, MinFontSize, MaxFontSize)));
        }

        if (lineRects.Count == 0)
        {
            return TextRecognitionDrawPlan.Empty;
        }

        var maskRects = TextRecognitionMaskGeometry.Resolve(imageDisplayRect, lineRects);
        return new TextRecognitionDrawPlan(maskRects, lines.ToImmutable(), Appearance.BorderThickness);
    }


    /// <summary>矩形が表示に使える値かを返す。</summary>
    /// <param name="rect">判定する矩形。</param>
    /// <returns>有限で、幅と高さが正の場合 <see langword="true"/>。</returns>
    private static bool IsValid(EsRect rect)
        => double.IsFinite(rect.X)
            && double.IsFinite(rect.Y)
            && double.IsFinite(rect.Width)
            && double.IsFinite(rect.Height)
            && rect.Width > 0
            && rect.Height > 0;
}
