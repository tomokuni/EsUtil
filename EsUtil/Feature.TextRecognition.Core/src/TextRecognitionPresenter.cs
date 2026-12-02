using System.Collections.Immutable;
using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.TextRecognition;

/// <summary>文字認識の結果を重ねて表示するための描画計画を解決する（提示層）。</summary>
/// <remarks>
/// <b>画像の表示矩形を受け取り、表示座標（DIP）の矩形へ写す</b>: 倍率と位置の解決を 1 か所へ集約し、
/// 4 つの UI で同じ位置に重なるようにする。<br/>
/// <b>コントロール化を前提としない</b>: 入力の受付・再描画の予約・要素の配置は UI が行う。<br/>
/// <b>選択も同じ写像で解決する</b>: 文字の位置と選択の矩形が同じ倍率・同じずれで動くため、拡大しても選択の枠がずれない。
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
    /// <param name="selection">選択の範囲。 選択が無い場合は null。</param>
    /// <returns>描画計画。 結果が空・表示矩形が不正な場合は <see cref="TextRecognitionDrawPlan.Empty"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="document"/> が null の場合。</exception>
    /// <remarks>
    /// <b>文字の位置は行の外接矩形</b>を使う（単語ごとに囲むと細かくちらつき、読みにくい）。
    /// 余白は元画像ピクセルで与えるため、拡大しても文字との間隔が保たれる。<br/>
    /// <b>文字の大きさは行の高さから決める</b>（元画像の文字の大きさに追従し、拡大しても同じ比で見える）。
    /// </remarks>
    public TextRecognitionDrawPlan ResolveDrawPlan(
        TextRecognitionDocument document,
        EsRect imageDisplayRect,
        TextRecognitionTextRange? selection = null)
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

            lines.Add(new TextRecognitionDrawLine(
                rect,
                line.Text,
                Math.Clamp(line.Bounds.Height * scaleY * Appearance.FontScale, MinFontSize, MaxFontSize)));
        }

        if (lines.Count == 0)
        {
            return TextRecognitionDrawPlan.Empty;
        }

        var selectionRects = ResolveSelectionRects(document, imageDisplayRect, selection);
        return new TextRecognitionDrawPlan(lines.ToImmutable(), selectionRects, Appearance.BorderThickness);
    }

    /// <summary>表示座標の位置から、最も近い文字の間を求める。</summary>
    /// <param name="document">対象の結果。</param>
    /// <param name="imageDisplayRect">画像の表示矩形（プレビューの座標・DIP）。</param>
    /// <param name="displayPoint">表示座標（DIP）の位置。</param>
    /// <returns>その位置を指す文字の間。 結果が空・表示矩形が不正な場合は先頭。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="document"/> が null の場合。</exception>
    /// <remarks><b>表示座標から元画像の座標へ戻してから判定する</b>（拡大しても同じ文字を指す）。</remarks>
    public static TextRecognitionTextPosition HitTest(
        TextRecognitionDocument document,
        EsRect imageDisplayRect,
        EsPoint displayPoint)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (document.ImageWidth <= 0
            || document.ImageHeight <= 0
            || !IsValid(imageDisplayRect)
            || document.Lines.IsDefaultOrEmpty)
        {
            return default;
        }

        var scaleX = document.ImageWidth / imageDisplayRect.Width;
        var scaleY = document.ImageHeight / imageDisplayRect.Height;
        var sourcePoint = new EsPointInt(
            (int)Math.Round(imageDisplayRect.X >= displayPoint.X
                ? 0
                : (displayPoint.X - imageDisplayRect.X) * scaleX),
            (int)Math.Round(imageDisplayRect.Y >= displayPoint.Y
                ? 0
                : (displayPoint.Y - imageDisplayRect.Y) * scaleY));

        return new TextRecognitionTextMap(document).HitTest(sourcePoint);
    }

    /// <summary>表示座標の位置が認識した行の上かを判定し、指している文字の間を求める。</summary>
    /// <param name="document">対象の結果。</param>
    /// <param name="imageDisplayRect">画像の表示矩形（プレビューの座標・DIP）。</param>
    /// <param name="displayPoint">表示座標（DIP）の位置。</param>
    /// <param name="position">指している文字の間（行の上でない場合は既定値）。</param>
    /// <returns>行の上を指している場合は <see langword="true"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="document"/> が null の場合。</exception>
    /// <remarks>
    /// <b>行の矩形の内側だけを「文字の上」とする</b>（文字の無い余白を押したときは選択を始めない。 ホストは
    /// 余白の操作（画像のパン等）をそのまま行える）。<br/>
    /// <b>表示座標から元画像の座標へ戻してから判定する</b>（拡大しても同じ文字を指す）。
    /// </remarks>
    public static bool TryHitTest(
        TextRecognitionDocument document,
        EsRect imageDisplayRect,
        EsPoint displayPoint,
        out TextRecognitionTextPosition position)
    {
        ArgumentNullException.ThrowIfNull(document);

        position = default;
        if (document.ImageWidth <= 0
            || document.ImageHeight <= 0
            || !IsValid(imageDisplayRect)
            || document.Lines.IsDefaultOrEmpty
            || displayPoint.X < imageDisplayRect.X
            || displayPoint.Y < imageDisplayRect.Y
            || displayPoint.X > imageDisplayRect.Right
            || displayPoint.Y > imageDisplayRect.Bottom)
        {
            return false;
        }

        var sourceX = (int)Math.Round((displayPoint.X - imageDisplayRect.X) * document.ImageWidth / imageDisplayRect.Width);
        var sourceY = (int)Math.Round((displayPoint.Y - imageDisplayRect.Y) * document.ImageHeight / imageDisplayRect.Height);
        if (sourceX < 0 || sourceY < 0 || sourceX >= document.ImageWidth || sourceY >= document.ImageHeight)
        {
            return false;
        }

        foreach (var line in document.Lines)
        {
            var bounds = line.Bounds;
            if (sourceX < bounds.X || sourceY < bounds.Y || sourceX >= bounds.Right || sourceY >= bounds.Bottom)
            {
                continue;
            }

            position = new TextRecognitionTextMap(document).HitTest(new EsPointInt(sourceX, sourceY));
            return true;
        }

        return false;
    }

    /// <summary>選択の矩形を表示座標で求める。</summary>
    /// <param name="document">対象の結果。</param>
    /// <param name="imageDisplayRect">画像の表示矩形（プレビューの座標・DIP）。</param>
    /// <param name="selection">選択の範囲。</param>
    /// <returns>行ごとの選択の矩形（表示座標）。</returns>
    private ImmutableArray<EsRect> ResolveSelectionRects(
        TextRecognitionDocument document, EsRect imageDisplayRect, TextRecognitionTextRange? selection)
    {
        if (selection is not { IsEmpty: false } range)
        {
            return [];
        }

        var scaleX = imageDisplayRect.Width / document.ImageWidth;
        var scaleY = imageDisplayRect.Height / document.ImageHeight;
        var padding = Appearance.LinePadding;
        var segments = new TextRecognitionTextMap(document).Resolve(range);
        var rects = ImmutableArray.CreateBuilder<EsRect>(segments.Length);
        foreach (var segment in segments)
        {
            if (segment.Bounds.Width <= 0 || segment.Bounds.Height <= 0)
            {
                continue;
            }

            var rect = new EsRect(
                    imageDisplayRect.X + (segment.Bounds.X - padding) * scaleX,
                    imageDisplayRect.Y + (segment.Bounds.Y - padding) * scaleY,
                    (segment.Bounds.Width + (padding * 2)) * scaleX,
                    (segment.Bounds.Height + (padding * 2)) * scaleY)
                .Intersect(imageDisplayRect);

            if (rect.Width > 0 && rect.Height > 0)
            {
                rects.Add(rect);
            }
        }

        return rects.ToImmutable();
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