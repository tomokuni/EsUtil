using System.Collections.Immutable;
using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.TextRecognition;

/// <summary>文字認識の結果の表示・選択と、重ねて表示するための描画計画を解決する（提示層の窓口）。</summary>
/// <remarks>
/// <b>画像の表示矩形を受け取り、表示座標（DIP）の矩形へ写す</b>: 倍率と位置の解決を 1 か所へ集約し、
/// 4 つの UI で同じ位置に重なるようにする。<br/>
/// <b>結果と選択を持つ</b>: 認識・読み込みの結果はホスト（UI・アプリ）が <see cref="SetDocument"/> で渡す
/// （本クラスは認識しない。 認識は <see cref="TextRecognitionCore"/> が持つ）。<br/>
/// <b>文字の位置は UI の実測から決める</b>: 文字の字幅は UI のフォントで決まるため、文字の実寸は
/// <see cref="ITextRecognitionTextMeasurer"/> から受け取る。 描き始めの位置・選択の矩形・押した位置の判定は
/// すべて同じ実測を使う（測った位置と描いた位置がずれると、重ねた文字と選択の範囲が一致しない。 実測 2026-12-03）。<br/>
/// <b>コントロール化を前提としない</b>: 入力の受付・再描画の予約・要素の配置は UI が行う。<br/>
/// <b>状態を持たない計算も公開する</b>: <see cref="ResolveDrawPlan(TextRecognitionDocument, EsRect, TextRecognitionTextRange?, ITextRecognitionTextMeasurer?)"/>
/// と <see cref="TryHitTest(TextRecognitionDocument, EsRect, EsPoint, out TextRecognitionTextPosition, ITextRecognitionTextMeasurer?, TextRecognitionAppearance?)"/> は
/// 任意の結果に対して解ける（ホストが保持していない結果を確かめるとき）。
/// </remarks>
public sealed class TextRecognitionPresenter(TextRecognitionAppearance? appearance = null)
{
    /// <summary>文字の大きさの下限（DIP）。</summary>
    private const double MinFontSize = 0.1;

    /// <summary>文字の大きさの上限（DIP）。</summary>
    private const double MaxFontSize = 512;

    /// <summary>認識した行の高さを元文字の大きさへ写す比（拡大は行わず、はみ出す場合だけ縮小する）。</summary>
    private const double TextFontScale = 0.72;

    private TextRecognitionAppearance _appearance = (appearance ?? TextRecognitionAppearance.Default).Normalize();
    private TextRecognitionDocument? _document;
    private TextRecognitionTextRange? _selection;
    private TextRecognitionTextMap? _map;
    private ITextRecognitionTextMeasurer? _measurer;
    private EsRect _imageDisplayRect;

    /// <summary>重ね表示の外観を取得または設定する。</summary>
    /// <value>設定した値は安全域へ補正して保持する。 変更すると <see cref="Changed"/> を発火する。</value>
    public TextRecognitionAppearance Appearance
    {
        get => _appearance;
        set
        {
            var normalized = (value ?? TextRecognitionAppearance.Default).Normalize();
            if (_appearance == normalized)
            {
                return;
            }

            _appearance = normalized;
            OnChanged();
        }
    }

    /// <summary>文字の実寸を測る仕組みを取得または設定する（UI が設定する）。</summary>
    /// <value>null の場合は文字数で按分した近似を使う（選択の枠が字幅とわずかにずれる）。</value>
    /// <remarks>描画に使う文字の仕組みで測らないと、重ねた文字と選択の範囲がずれる。</remarks>
    public ITextRecognitionTextMeasurer? Measurer
    {
        get => _measurer;
        set
        {
            if (ReferenceEquals(_measurer, value))
            {
                return;
            }

            _measurer = value;
            OnChanged();
        }
    }

    /// <summary>画像の表示矩形（プレビューの座標・DIP）を取得または設定する。</summary>
    /// <value>既定は空（幅・高さが 0）。 表示できない場合は計画も空になる。</value>
    public EsRect ImageDisplayRect
    {
        get => _imageDisplayRect;
        set
        {
            if (_imageDisplayRect == value)
            {
                return;
            }

            _imageDisplayRect = value;
            OnChanged();
        }
    }

    /// <summary>認識した結果を取得する。</summary>
    /// <value>未認識の場合は null。</value>
    public TextRecognitionDocument? Document => _document;

    /// <summary>結果を持っているかどうかを取得する。</summary>
    public bool HasDocument => _document is not null;

    /// <summary>選択の範囲を取得または設定する。</summary>
    /// <value>選択が無い場合は null。</value>
    public TextRecognitionTextRange? Selection
    {
        get => _selection;
        set
        {
            if (_selection == value)
            {
                return;
            }

            _selection = value;
            OnChanged();
        }
    }

    /// <summary>結果・選択・計画が変わったときに発生する。</summary>
    /// <remarks>UI は購読して再描画を予約する（本クラスは描画を知らない）。</remarks>
    public event EventHandler? Changed;

    /// <summary>表示する結果を設定する（認識・読み込みの結果をホストが渡す）。</summary>
    /// <param name="document">設定する結果。 null の場合は結果を消す。</param>
    /// <remarks><b>結果は画像に属する</b>: 画像を差し替えたら <see cref="Clear"/> を呼ぶ。</remarks>
    public void SetDocument(TextRecognitionDocument? document)
    {
        _document = document;
        _map = null;
        _selection = null;
        OnChanged();
    }

    /// <summary>結果と選択を捨てる（画像を差し替えたとき）。</summary>
    public void Clear() => SetDocument(null);

    /// <summary>結果と画像の表示矩形から描画計画を解決する。</summary>
    /// <param name="document">表示する結果。</param>
    /// <param name="imageDisplayRect">画像の表示矩形（プレビューの座標・DIP）。</param>
    /// <param name="selection">選択の範囲。 選択が無い場合は null。</param>
    /// <param name="measurer">文字の実寸を測る仕組み（UI が渡す）。 null の場合は文字数で按分する。</param>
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
        TextRecognitionTextRange? selection = null,
        ITextRecognitionTextMeasurer? measurer = null)
    {
        ArgumentNullException.ThrowIfNull(document);

        var layouts = ResolveLineLayouts(document, imageDisplayRect, measurer, Appearance);
        if (layouts.IsDefaultOrEmpty)
        {
            return TextRecognitionDrawPlan.Empty;
        }

        var lines = ImmutableArray.CreateBuilder<TextRecognitionDrawLine>(layouts.Length);
        foreach (var layout in layouts)
        {
            if (layout is not null)
            {
                lines.Add(new TextRecognitionDrawLine(
                    layout.Rect,
                    layout.Text,
                    layout.FontSize,
                    layout.TextX,
                    layout.TextY));
            }
        }

        if (lines.Count == 0)
        {
            return TextRecognitionDrawPlan.Empty;
        }

        return new TextRecognitionDrawPlan(
            lines.ToImmutable(),
            ResolveSelectionRects(document, imageDisplayRect, layouts, selection),
            Appearance.BorderThickness);
    }

    /// <summary>表示座標の位置から、最も近い文字の間を求める。</summary>
    /// <param name="document">対象の結果。</param>
    /// <param name="imageDisplayRect">画像の表示矩形（プレビューの座標・DIP）。</param>
    /// <param name="displayPoint">表示座標（DIP）の位置。</param>
    /// <param name="measurer">文字の実寸を測る仕組み（UI が渡す）。 null の場合は認識した単語の矩形で近似する。</param>
    /// <param name="appearance">ハイライト余白を含む外観。 null の場合は既定外観を使う。</param>
    /// <returns>その位置を指す文字の間。 結果が空・表示矩形が不正な場合は先頭。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="document"/> が null の場合。</exception>
    /// <remarks><b>表示座標のまま判定する</b>（重ねて描いた文字と同じ実測を使うため、押した文字がそのまま選ばれる）。</remarks>
    public static TextRecognitionTextPosition HitTest(
        TextRecognitionDocument document,
        EsRect imageDisplayRect,
        EsPoint displayPoint,
        ITextRecognitionTextMeasurer? measurer = null,
        TextRecognitionAppearance? appearance = null)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (measurer is not null)
        {
            var layouts = ResolveLineLayouts(
                document,
                imageDisplayRect,
                measurer,
                appearance ?? TextRecognitionAppearance.Default);
            var layout = FindNearestLine(layouts, displayPoint);
            return layout is null ? default : ResolvePosition(layout, displayPoint.X);
        }

        return HitTestBySource(document, imageDisplayRect, displayPoint);
    }

    /// <summary>表示座標の位置が認識した行の上かを判定し、指している文字の間を求める。</summary>
    /// <param name="document">対象の結果。</param>
    /// <param name="imageDisplayRect">画像の表示矩形（プレビューの座標・DIP）。</param>
    /// <param name="displayPoint">表示座標（DIP）の位置。</param>
    /// <param name="position">指している文字の間（行の上でない場合は既定値）。</param>
    /// <param name="measurer">文字の実寸を測る仕組み（UI が渡す）。 null の場合は認識した単語の矩形で近似する。</param>
    /// <param name="appearance">ハイライト余白を含む外観。 null の場合は既定外観を使う。</param>
    /// <returns>行の上を指している場合は <see langword="true"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="document"/> が null の場合。</exception>
    /// <remarks>
    /// <b>行の矩形の内側だけを「文字の上」とする</b>（文字の無い余白を押したときは選択を始めない。 ホストは
    /// 余白の操作（画像のパン等）をそのまま行える）。<br/>
    /// <b>表示座標のまま判定する</b>（重ねて描いた文字と同じ実測を使うため、押した文字がそのまま選ばれる）。
    /// </remarks>
    public static bool TryHitTest(
        TextRecognitionDocument document,
        EsRect imageDisplayRect,
        EsPoint displayPoint,
        out TextRecognitionTextPosition position,
        ITextRecognitionTextMeasurer? measurer = null,
        TextRecognitionAppearance? appearance = null)
    {
        ArgumentNullException.ThrowIfNull(document);

        position = default;
        if (measurer is null)
        {
            return TryHitTestBySource(document, imageDisplayRect, displayPoint, out position);
        }

        foreach (var layout in ResolveLineLayouts(
                     document,
                     imageDisplayRect,
                     measurer,
                     appearance ?? TextRecognitionAppearance.Default))
        {
            if (layout is null || !Contains(layout.TextRect, displayPoint))
            {
                continue;
            }

            position = ResolvePosition(layout, displayPoint.X);
            return true;
        }

        return false;
    }

    /// <summary>ドラッグ中の位置から、選択を広げる文字の間を求める（行の外へ出ても続ける）。</summary>
    /// <param name="document">対象の結果。</param>
    /// <param name="imageDisplayRect">画像の表示矩形（プレビューの座標・DIP）。</param>
    /// <param name="displayPoint">表示座標（DIP）の位置。</param>
    /// <param name="position">広げる先の文字の間。</param>
    /// <param name="measurer">文字の実寸を測る仕組み（UI が渡す）。 null の場合は認識した単語の矩形で近似する。</param>
    /// <param name="appearance">ハイライト余白を含む外観。 null の場合は既定外観を使う。</param>
    /// <returns>位置が求まった場合は <see langword="true"/>。</returns>
    /// <remarks>
    /// <b>最も近い行へ寄せ、X は行の端へ丸める</b>: ドラッグ中のポインターは行の帯から少し外れるため、
    /// 文字の上だけを対象にすると選択が途中で止まり、ポインターの位置と選択の範囲が食い違う。
    /// 画像の表示矩形の外（プレビューの外）へ出たときは広げない。
    /// </remarks>
    private static bool TryExtendHitTest(
        TextRecognitionDocument document,
        EsRect imageDisplayRect,
        EsPoint displayPoint,
        out TextRecognitionTextPosition position,
        ITextRecognitionTextMeasurer? measurer,
        TextRecognitionAppearance? appearance)
    {
        position = default;
        if (!CanMap(document, imageDisplayRect)
            || displayPoint.X < imageDisplayRect.X
            || displayPoint.Y < imageDisplayRect.Y
            || displayPoint.X > imageDisplayRect.Right
            || displayPoint.Y > imageDisplayRect.Bottom)
        {
            return false;
        }

        if (measurer is null)
        {
            // 実測が無い場合も最寄り行へ寄せる（ドラッグの仕様を実測ありと同じにする）。
            // 近似の行の高さで配置を解くため、X の丸めだけが実測ありと変わる。
            var estimated = ResolveLineLayouts(
                document,
                imageDisplayRect,
                measurer: null,
                appearance ?? TextRecognitionAppearance.Default);
            var estimatedLayout = FindNearestLine(estimated, displayPoint);
            if (estimatedLayout is null)
            {
                return false;
            }

            position = ResolvePosition(estimatedLayout, displayPoint.X);
            return true;
        }

        var layouts = ResolveLineLayouts(
            document,
            imageDisplayRect,
            measurer,
            appearance ?? TextRecognitionAppearance.Default);
        var layout = FindNearestLine(layouts, displayPoint);
        if (layout is null)
        {
            return false;
        }

        position = ResolvePosition(layout, displayPoint.X);
        return true;
    }

    /// <summary>保持している結果から描画計画を解決する。</summary>
    /// <returns>描画計画。 結果が無い・表示できない場合は <see cref="TextRecognitionDrawPlan.Empty"/>。</returns>
    /// <remarks>毎回作り直す（計画はキャッシュしない）。</remarks>
    public TextRecognitionDrawPlan ResolveDrawPlan()
        => _document is { } document
            ? ResolveDrawPlan(document, ImageDisplayRect, Selection, Measurer)
            : TextRecognitionDrawPlan.Empty;

    /// <summary>表示座標の位置が認識した文字の上かを判定し、指している文字の間を求める。</summary>
    /// <param name="displayPoint">表示座標（DIP）の位置。</param>
    /// <param name="position">指している文字の間（文字の上でない場合は既定値）。</param>
    /// <returns>文字の上を指している場合は <see langword="true"/>。</returns>
    /// <remarks><b>文字の無い余白を押したときは <see langword="false"/> を返す</b>（ホストは余白の操作（パン等）を行える）。</remarks>
    public bool TryHitTest(EsPoint displayPoint, out TextRecognitionTextPosition position)
    {
        position = default;
        return _document is { } document
            && TryHitTest(document, ImageDisplayRect, displayPoint, out position, Measurer, Appearance);
    }

    /// <summary>表示座標の位置が選択ハイライトの矩形の内側かを判定する。</summary>
    /// <param name="displayPoint">表示座標（DIP）の位置。</param>
    /// <returns>選択ハイライトの内側を指している場合は <see langword="true"/>。</returns>
    /// <remarks>
    /// 選択ハイライトは描画計画の選択矩形で表し、右クリックのメニュー表示にも同じ矩形を使う。
    /// 選択が無い場合は矩形を作らない。
    /// </remarks>
    public bool ContainsSelectionPoint(EsPoint displayPoint)
    {
        if (Selection is null)
        {
            return false;
        }

        var plan = ResolveDrawPlan();
        foreach (var rect in plan.SelectionRects)
        {
            if (rect.Contains(displayPoint))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>押した位置から選択を始める。</summary>
    /// <param name="displayPoint">表示座標（DIP）の位置。</param>
    /// <returns>文字の上だった場合は <see langword="true"/>（ホストはパンを行わない）。</returns>
    public bool BeginSelection(EsPoint displayPoint)
    {
        if (TryHitTest(displayPoint, out var position))
        {
            BeginSelection(position);
            return true;
        }

        Selection = null;
        return false;
    }

    /// <summary>文字の位置から選択を始める。</summary>
    /// <param name="position">選択を始める文字の間。</param>
    public void BeginSelection(TextRecognitionTextPosition position)
    {
        _selection = new TextRecognitionTextRange(position, position);
        OnChanged();
    }

    /// <summary>ドラッグ中の位置まで選択を広げる。</summary>
    /// <param name="displayPoint">表示座標（DIP）の位置。</param>
    /// <remarks>
    /// <b>行の外や文字の無い余白へ動いても選択を続ける</b>: ドラッグ中のポインターは行の帯から少し外れる
    /// （斜めに動く・行と行の間を通る）ため、文字の上だけを対象にすると選択が途中で止まり、
    /// ポインターの位置と選択の範囲が食い違う。 最も近い行へ寄せ、行の外へ出た X は端へ丸める。
    /// </remarks>
    public void ExtendSelection(EsPoint displayPoint)
    {
        if (_selection is null)
        {
            return;
        }

        if (_document is { } document
            && TryExtendHitTest(document, ImageDisplayRect, displayPoint, out var position, Measurer, Appearance))
        {
            ExtendSelection(position);
        }
    }

    /// <summary>ドラッグ中の文字の位置まで選択を広げる。</summary>
    /// <param name="position">選択の終点になる文字の間。</param>
    public void ExtendSelection(TextRecognitionTextPosition position)
    {
        if (_selection is not { } current)
        {
            return;
        }

        _selection = new TextRecognitionTextRange(current.Start, position);
        OnChanged();
    }

    /// <summary>押した位置の語を選ぶ（ダブルクリック相当）。</summary>
    /// <param name="displayPoint">表示座標（DIP）の位置。</param>
    /// <returns>語を選べた場合は <see langword="true"/>。</returns>
    public bool SelectWordAt(EsPoint displayPoint)
    {
        if (_document is null || !TryHitTest(displayPoint, out var position))
        {
            return false;
        }

        return SelectWord(position);
    }

    /// <summary>指定した文字の位置の語を選ぶ。</summary>
    /// <param name="position">選ぶ語を表す文字の間。</param>
    /// <returns>語を選べた場合は <see langword="true"/>。</returns>
    public bool SelectWord(TextRecognitionTextPosition position)
    {
        if (_document is not { } document)
        {
            return false;
        }

        Selection = Map(document).SelectWord(position);
        return true;
    }

    /// <summary>すべてを選択する。</summary>
    public void SelectAll()
    {
        if (_document is { } document)
        {
            Selection = Map(document).SelectAll();
        }
    }

    /// <summary>選択を解除する。</summary>
    public void ClearSelection() => Selection = null;

    /// <summary>コピーする文字列を求める（選択があればその範囲、無ければ全体）。</summary>
    /// <returns>コピーする文字列。 結果が無い場合は空文字。</returns>
    public string GetText()
    {
        if (_document is not { } document)
        {
            return string.Empty;
        }

        if (_selection is { IsEmpty: false } range)
        {
            return Map(document).GetText(range);
        }

        return TextRecognitionCore.FormatText(document, TextRecognitionMode.Region);
    }

    /// <summary>指定した取り出し方で文字列を求める。</summary>
    /// <param name="mode">取り出し方（行・1 行・表・語）。</param>
    /// <param name="clickPoint">語モードのときに対象の語を指す位置（元画像ピクセル）。</param>
    /// <returns>取り出した文字列。 結果が無い場合は空文字。</returns>
    public string GetText(TextRecognitionMode mode, EsPointInt? clickPoint = null)
        => _document is { } document ? TextRecognitionCore.FormatText(document, mode, clickPoint) : string.Empty;

    /// <summary>結果の文字の地図を取得する（初回だけ作る）。</summary>
    /// <param name="document">対象の結果。</param>
    /// <returns>文字の地図。</returns>
    private TextRecognitionTextMap Map(TextRecognitionDocument document)
        => _map ??= new TextRecognitionTextMap(document);

    /// <summary>変化を通知する。</summary>
    private void OnChanged()
    {
        var handler = Changed;
        if (handler is not null)
        {
            handler(this, EventArgs.Empty);
        }
    }

    /// <summary>行ごとの描画の位置と実寸を解決する。</summary>
    /// <param name="document">対象の結果。</param>
    /// <param name="imageDisplayRect">画像の表示矩形。</param>
    /// <param name="measurer">文字の実寸を測る仕組み。</param>
    /// <param name="appearance">重ね表示の外観（余白と文字の比）。</param>
    /// <returns>結果の行と同じ添字の配列（描かない行は null）。 描く行が無い場合は空。</returns>
    private static ImmutableArray<LineLayout?> ResolveLineLayouts(
        TextRecognitionDocument document,
        EsRect imageDisplayRect,
        ITextRecognitionTextMeasurer? measurer,
        TextRecognitionAppearance appearance)
    {
        if (document.ImageWidth <= 0
            || document.ImageHeight <= 0
            || !IsValid(imageDisplayRect)
            || document.Lines.IsDefaultOrEmpty)
        {
            return [];
        }

        var scaleX = imageDisplayRect.Width / document.ImageWidth;
        var scaleY = imageDisplayRect.Height / document.ImageHeight;
        var padding = appearance.HighlightPadding;

        var layouts = ImmutableArray.CreateBuilder<LineLayout?>(document.Lines.Length);
        var count = 0;
        for (var index = 0; index < document.Lines.Length; index++)
        {
            var line = document.Lines[index];
            if (line.Bounds.Width <= 0 || line.Bounds.Height <= 0)
            {
                layouts.Add(null);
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
                layouts.Add(null);
                continue;
            }

            var paddingX = padding * scaleX;
            var paddingY = padding * scaleY;
            var textRect = new EsRect(
                rect.X + paddingX,
                rect.Y + paddingY,
                Math.Max(0, rect.Width - (paddingX * 2)),
                Math.Max(0, rect.Height - (paddingY * 2)));

            if (textRect.Width <= 0 || textRect.Height <= 0)
            {
                layouts.Add(null);
                continue;
            }

            var fontSize = Math.Clamp(line.Bounds.Height * scaleY * TextFontScale, MinFontSize, MaxFontSize);
            var metrics = measurer is null
                ? TextRecognitionTextMetrics.Estimate(line.Text.Length, new EsSize(textRect.Width, fontSize))
                : Normalize(measurer.Measure(line.Text, fontSize), line.Text.Length, textRect.Width);

            (fontSize, metrics) = FitText(
                measurer,
                line.Text,
                fontSize,
                textRect.Width,
                textRect.Height,
                metrics);

            var textY = textRect.Y + Math.Max(0, (textRect.Height - metrics.Size.Height) / 2);
            layouts.Add(new LineLayout(index, rect, textRect, line.Text, fontSize, metrics, textRect.X, textY));
            count++;
        }

        return count == 0 ? [] : layouts.ToImmutable();
    }

    /// <summary>選択の矩形を表示座標で求める。</summary>
    /// <param name="document">対象の結果。</param>
    /// <param name="imageDisplayRect">画像の表示矩形。</param>
    /// <param name="layouts">行ごとの描画の位置。</param>
    /// <param name="selection">選択の範囲。</param>
    /// <returns>行ごとの選択の矩形（表示座標）。</returns>
    private static ImmutableArray<EsRect> ResolveSelectionRects(
        TextRecognitionDocument document,
        EsRect imageDisplayRect,
        ImmutableArray<LineLayout?> layouts,
        TextRecognitionTextRange? selection)
    {
        if (selection is not { IsEmpty: false } range)
        {
            return [];
        }

        var rects = ImmutableArray.CreateBuilder<EsRect>();
        foreach (var segment in new TextRecognitionTextMap(document).Resolve(range))
        {
            if (segment.Line < 0 || segment.Line >= layouts.Length || layouts[segment.Line] is not { } layout)
            {
                continue;
            }

            var left = layout.TextX + layout.Metrics.ResolveOffset(segment.Start);
            var right = layout.TextX + layout.Metrics.ResolveOffset(segment.End);
            var rect = new EsRect(
                    left,
                    layout.TextY,
                    Math.Max(0, right - left),
                    layout.Metrics.Size.Height)
                .Intersect(layout.TextRect)
                .Intersect(imageDisplayRect);

            if (rect.Width > 0 && rect.Height > 0)
            {
                rects.Add(rect);
            }
        }

        return rects.ToImmutable();
    }

    /// <summary>表示座標の X から、行の中の文字の間を求める。</summary>
    /// <param name="layout">行の描画の位置。</param>
    /// <param name="x">表示座標（DIP）の X。</param>
    /// <returns>その位置を指す文字の間。</returns>
    /// <remarks><b>文字の中央で前後に分ける</b>（押した位置に近い側の境界を選ぶ）。</remarks>
    private static TextRecognitionTextPosition ResolvePosition(LineLayout layout, double x)
    {
        var length = layout.Metrics.Length;
        if (length == 0)
        {
            return new TextRecognitionTextPosition(layout.Index, 0);
        }

        var local = x - layout.TextX;
        if (local <= 0)
        {
            return new TextRecognitionTextPosition(layout.Index, 0);
        }

        for (var i = 0; i < length; i++)
        {
            var left = layout.Metrics.ResolveOffset(i);
            var right = layout.Metrics.ResolveOffset(i + 1);
            if (local < left)
            {
                return new TextRecognitionTextPosition(layout.Index, i);
            }

            if (local <= right)
            {
                return new TextRecognitionTextPosition(layout.Index, local < ((left + right) / 2) ? i : i + 1);
            }
        }

        return new TextRecognitionTextPosition(layout.Index, length);
    }

    /// <summary>位置を含む行のうち最も近いものを求める。</summary>
    /// <param name="layouts">行ごとの描画の位置。</param>
    /// <param name="point">表示座標の位置。</param>
    /// <returns>最も近い行（描く行が無い場合は null）。</returns>
    private static LineLayout? FindNearestLine(ImmutableArray<LineLayout?> layouts, EsPoint point)
    {
        LineLayout? best = null;
        var bestDistance = double.MaxValue;
        foreach (var layout in layouts)
        {
            if (layout is null)
            {
                continue;
            }

            if (Contains(layout.TextRect, point))
            {
                return layout;
            }

            var distance = point.Y < layout.TextRect.Y
                ? layout.TextRect.Y - point.Y
                : point.Y > layout.TextRect.Bottom ? point.Y - layout.TextRect.Bottom : 0;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = layout;
            }
        }

        return best;
    }

    /// <summary>測った実寸を文字数と表示の幅へ合わせる。</summary>
    /// <param name="metrics">測った実寸。</param>
    /// <param name="length">行の文字数。</param>
    /// <param name="width">行の幅（表示座標）。</param>
    /// <returns>文字数と幅を合わせた実寸。</returns>
    /// <remarks>
    /// <b>文字数が合わない場合は按分へ切り替える</b>（UI の実測が空・短い場合に、選択の矩形が行の外へ出ないようにする）。
    /// </remarks>
    private static TextRecognitionTextMetrics Normalize(TextRecognitionTextMetrics metrics, int length, double width)
    {
        if (length <= 0 || metrics.Offsets.IsDefaultOrEmpty || metrics.Length != length)
        {
            return TextRecognitionTextMetrics.Estimate(length, new EsSize(width, metrics.Size.Height));
        }

        return metrics;
    }

    /// <summary>文字を拡大せず、ハイライト矩形へ収まる大きさへ縮小する。</summary>
    /// <param name="measurer">文字の実寸を測る仕組み。</param>
    /// <param name="text">表示する文字列。</param>
    /// <param name="fontSize">元の文字の大きさ（DIP）。</param>
    /// <param name="width">収める幅（DIP）。</param>
    /// <param name="height">収める高さ（DIP）。</param>
    /// <param name="metrics">最初に測った実寸。</param>
    /// <returns>縮小後の文字の大きさと実寸。</returns>
    private static (double FontSize, TextRecognitionTextMetrics Metrics) FitText(
        ITextRecognitionTextMeasurer? measurer,
        string text,
        double fontSize,
        double width,
        double height,
        TextRecognitionTextMetrics metrics)
    {
        var resolvedFontSize = fontSize;
        var resolvedMetrics = metrics;

        for (var i = 0; i < 12; i++)
        {
            var shrink = Math.Min(
                1,
                Math.Min(
                    width / Math.Max(resolvedMetrics.Size.Width, 0.0001),
                    height / Math.Max(resolvedMetrics.Size.Height, 0.0001)));
            if (shrink >= 1)
            {
                break;
            }

            resolvedFontSize = Math.Max(MinFontSize, resolvedFontSize * shrink);
            resolvedMetrics = measurer is null
                ? TextRecognitionTextMetrics.Estimate(text.Length, new EsSize(width, resolvedFontSize))
                : Normalize(measurer.Measure(text, resolvedFontSize), text.Length, width);
        }

        return (resolvedFontSize, resolvedMetrics);
    }

    /// <summary>表示座標の位置から、認識した単語の矩形で文字の間を求める（実測が無いときの近似）。</summary>
    /// <param name="document">対象の結果。</param>
    /// <param name="imageDisplayRect">画像の表示矩形。</param>
    /// <param name="displayPoint">表示座標の位置。</param>
    /// <returns>その位置を指す文字の間。</returns>
    private static TextRecognitionTextPosition HitTestBySource(
        TextRecognitionDocument document, EsRect imageDisplayRect, EsPoint displayPoint)
    {
        if (!CanMap(document, imageDisplayRect))
        {
            return default;
        }

        return new TextRecognitionTextMap(document).HitTest(ToSource(document, imageDisplayRect, displayPoint));
    }

    /// <summary>行の矩形の内側を指したときだけ、認識した単語の矩形で文字の間を求める（実測が無いときの近似）。</summary>
    /// <param name="document">対象の結果。</param>
    /// <param name="imageDisplayRect">画像の表示矩形。</param>
    /// <param name="displayPoint">表示座標の位置。</param>
    /// <param name="position">指している文字の間。</param>
    /// <returns>行の上を指している場合は <see langword="true"/>。</returns>
    private static bool TryHitTestBySource(
        TextRecognitionDocument document,
        EsRect imageDisplayRect,
        EsPoint displayPoint,
        out TextRecognitionTextPosition position)
    {
        position = default;
        if (!CanMap(document, imageDisplayRect)
            || displayPoint.X < imageDisplayRect.X
            || displayPoint.Y < imageDisplayRect.Y
            || displayPoint.X > imageDisplayRect.Right
            || displayPoint.Y > imageDisplayRect.Bottom)
        {
            return false;
        }

        var source = ToSource(document, imageDisplayRect, displayPoint);
        if (source.X < 0 || source.Y < 0 || source.X >= document.ImageWidth || source.Y >= document.ImageHeight)
        {
            return false;
        }

        foreach (var line in document.Lines)
        {
            var bounds = line.Bounds;
            if (source.X < bounds.X || source.Y < bounds.Y || source.X >= bounds.Right || source.Y >= bounds.Bottom)
            {
                continue;
            }

            position = new TextRecognitionTextMap(document).HitTest(source);
            return true;
        }

        return false;
    }

    /// <summary>表示座標と元画像の座標を相互に写せるかを返す。</summary>
    /// <param name="document">対象の結果。</param>
    /// <param name="imageDisplayRect">画像の表示矩形。</param>
    /// <returns>写せる場合は <see langword="true"/>。</returns>
    private static bool CanMap(TextRecognitionDocument document, EsRect imageDisplayRect)
        => document.ImageWidth > 0
            && document.ImageHeight > 0
            && IsValid(imageDisplayRect)
            && !document.Lines.IsDefaultOrEmpty;

    /// <summary>表示座標の位置を元画像の座標へ戻す。</summary>
    /// <param name="document">対象の結果。</param>
    /// <param name="imageDisplayRect">画像の表示矩形。</param>
    /// <param name="displayPoint">表示座標の位置。</param>
    /// <returns>元画像ピクセルの位置。</returns>
    private static EsPointInt ToSource(TextRecognitionDocument document, EsRect imageDisplayRect, EsPoint displayPoint)
    {
        var scaleX = document.ImageWidth / imageDisplayRect.Width;
        var scaleY = document.ImageHeight / imageDisplayRect.Height;
        return new EsPointInt(
            (int)Math.Round(imageDisplayRect.X >= displayPoint.X
                ? 0
                : (displayPoint.X - imageDisplayRect.X) * scaleX),
            (int)Math.Round(imageDisplayRect.Y >= displayPoint.Y
                ? 0
                : (displayPoint.Y - imageDisplayRect.Y) * scaleY));
    }

    /// <summary>位置が矩形の内側かを返す。</summary>
    /// <param name="rect">判定する矩形。</param>
    /// <param name="point">判定する位置。</param>
    /// <returns>内側（辺を含む）の場合は <see langword="true"/>。</returns>
    private static bool Contains(EsRect rect, EsPoint point)
        => point.X >= rect.X && point.X <= rect.Right && point.Y >= rect.Y && point.Y <= rect.Bottom;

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

    /// <summary>行の描画の位置と実寸（1 行分）。</summary>
    /// <param name="Index">結果の行の添字。</param>
    /// <param name="Rect">行の領域（表示座標）。</param>
    /// <param name="TextRect">文字を描く領域（表示座標）。</param>
    /// <param name="Text">描く文字列。</param>
    /// <param name="FontSize">文字の大きさ（DIP）。</param>
    /// <param name="Metrics">文字の実寸と文字の境界の位置。</param>
    /// <param name="TextX">文字を描き始める X 座標。</param>
    /// <param name="TextY">文字を描き始める Y 座標。</param>
    private sealed record LineLayout(
        int Index,
        EsRect Rect,
        EsRect TextRect,
        string Text,
        double FontSize,
        TextRecognitionTextMetrics Metrics,
        double TextX,
        double TextY);
}
