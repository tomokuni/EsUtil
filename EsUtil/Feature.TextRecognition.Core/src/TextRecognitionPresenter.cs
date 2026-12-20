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
/// すべて同じ実測を使う（測った位置と描いた位置がずれると、重ねた文字と選択の範囲が一致しない）。<br/>
/// <b>コントロール化を前提としない</b>: 入力の受付・再描画の予約・要素の配置は UI が行う。<br/>
/// <b>状態を持たない計算も公開する</b>: <see cref="ResolveDrawPlan(TextRecognitionDocument, EsRect, TextRecognitionTextRange?, ITextRecognitionTextMeasurer?, EsRectInt?)"/>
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
    private TextRecognitionSelectionMode _selectionMode = TextRecognitionSelectionMode.Line;
    private EsRectInt? _rectangleSelection;
    private EsPointInt? _rectangleAnchor;
    private TextRecognitionTextMap? _map;
    private ITextRecognitionTextMeasurer? _measurer;
    private EsRect _imageDisplayRect;
    private ImmutableArray<LineLayout?> _layoutCache;
    private TextRecognitionDocument? _layoutDocument;
    private EsRect _layoutImageDisplayRect;
    private ITextRecognitionTextMeasurer? _layoutMeasurer;
    private TextRecognitionAppearance? _layoutAppearance;
    private bool _layoutCacheValid;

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

    /// <summary>行選択方式の選択の範囲を取得または設定する。</summary>
    /// <value>選択が無い場合は null。</value>
    /// <remarks>
    /// <b>ドラッグの方式を切り替えるのは <see cref="SelectionMode"/> である</b>。 このプロパティへ範囲を設定すると、
    /// 矩形選択の範囲（<see cref="RectangleSelection"/>）は捨てる（語選択・全選択の結果は行選択の範囲で表す）。
    /// </remarks>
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
            _rectangleSelection = null;
            _rectangleAnchor = null;
            OnChanged();
        }
    }

    /// <summary>矩形選択方式の選択の範囲（元画像ピクセル）を取得または設定する。</summary>
    /// <value>選択が無い場合は null。 座標系は元画像ピクセル（拡大・パンしても同じ文字が選ばれる）。</value>
    /// <remarks>設定すると行選択の範囲（<see cref="Selection"/>）は捨てる。</remarks>
    public EsRectInt? RectangleSelection
    {
        get => _rectangleSelection;
        set
        {
            if (_rectangleSelection == value)
            {
                return;
            }

            _rectangleSelection = value;
            _selection = null;
            _rectangleAnchor = null;
            OnChanged();
        }
    }

    /// <summary>文字を選択しているかどうかを取得する。</summary>
    /// <value>行選択の範囲が空でない、または矩形選択の範囲（幅・高さ）がある場合に <see langword="true"/>。</value>
    public bool HasSelection
        => _selection is { IsEmpty: false } || _rectangleSelection is { IsEmpty: false };

    /// <summary>ドラッグで選択する方式を取得または設定する。</summary>
    /// <value>既定は行選択方式（<see cref="TextRecognitionSelectionMode.Line"/>）。</value>
    /// <remarks>
    /// <b>方式を変えると選択は解除される</b>（前の方式の範囲が残って見た目とコピーの範囲が食い違わないようにする）。<br/>
    /// ダブルクリックの語選択・全選択・コピーはどちらの方式でも同じ操作で使える。
    /// </remarks>
    public TextRecognitionSelectionMode SelectionMode
    {
        get => _selectionMode;
        set
        {
            if (_selectionMode == value)
            {
                return;
            }

            _selectionMode = value;
            _selection = null;
            _rectangleSelection = null;
            _rectangleAnchor = null;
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
        _rectangleSelection = null;
        _rectangleAnchor = null;
        OnChanged();
    }

    /// <summary>結果と選択を捨てる（画像を差し替えたとき）。</summary>
    public void Clear() => SetDocument(null);

    /// <summary>結果と画像の表示矩形から描画計画を解決する。</summary>
    /// <param name="document">表示する結果。</param>
    /// <param name="imageDisplayRect">画像の表示矩形（プレビューの座標・DIP）。</param>
    /// <param name="selection">行選択方式の選択の範囲。 選択が無い場合は null。</param>
    /// <param name="measurer">文字の実寸を測る仕組み（UI が渡す）。 null の場合は文字数で按分する。</param>
    /// <param name="rectangleSelection">矩形選択方式の選択の範囲（元画像ピクセル）。 選択が無い場合は null。</param>
    /// <returns>描画計画。 結果が空・表示矩形が不正な場合は <see cref="TextRecognitionDrawPlan.Empty"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="document"/> が null の場合。</exception>
    /// <remarks>
    /// <b>文字の位置は行の外接矩形</b>を使う（単語ごとに囲むと細かくちらつき、読みにくい）。
    /// 余白は元画像ピクセルで与えるため、拡大しても文字との間隔が保たれる。<br/>
    /// <b>文字の大きさは行の高さから決める</b>（元画像の文字の大きさに追従し、拡大しても同じ比で見える）。<br/>
    /// <b>矩形選択の範囲がある場合は矩形を優先する</b>（行選択の範囲とは排他に扱い、矩形と重なる文字を塗る）。
    /// </remarks>
    public TextRecognitionDrawPlan ResolveDrawPlan(
        TextRecognitionDocument document,
        EsRect imageDisplayRect,
        TextRecognitionTextRange? selection = null,
        ITextRecognitionTextMeasurer? measurer = null,
        EsRectInt? rectangleSelection = null)
    {
        ArgumentNullException.ThrowIfNull(document);

        var layouts = ResolveLineLayouts(document, imageDisplayRect, measurer, Appearance);
        return ResolveDrawPlanCore(document, imageDisplayRect, layouts, selection, rectangleSelection);
    }

    /// <summary>行ごとの描画の位置と実寸から描画計画を組み立てる。</summary>
    /// <param name="document">表示する結果。</param>
    /// <param name="imageDisplayRect">画像の表示矩形。</param>
    /// <param name="layouts">行ごとの描画の位置と実寸。</param>
    /// <param name="selection">行選択方式の選択の範囲。</param>
    /// <param name="rectangleSelection">矩形選択方式の選択の範囲（元画像ピクセル）。</param>
    /// <returns>描画計画。 描く行が無い場合は <see cref="TextRecognitionDrawPlan.Empty"/>。</returns>
    private TextRecognitionDrawPlan ResolveDrawPlanCore(
        TextRecognitionDocument document,
        EsRect imageDisplayRect,
        ImmutableArray<LineLayout?> layouts,
        TextRecognitionTextRange? selection,
        EsRectInt? rectangleSelection)
    {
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
            ResolveSelectionRects(document, imageDisplayRect, layouts, selection, rectangleSelection),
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
            if (layout is null || !layout.TextRect.Contains(displayPoint))
            {
                continue;
            }

            position = ResolvePosition(layout, displayPoint.X);
            return true;
        }

        return false;
    }

    /// <summary>保持している結果から描画計画を解決する。</summary>
    /// <returns>描画計画。 結果が無い・表示できない場合は <see cref="TextRecognitionDrawPlan.Empty"/>。</returns>
    /// <remarks>
    /// <b>行の配置と実寸は使い回す</b>: 結果・表示矩形・実測・外観が変わらない間は、前回求めた行の配置と
    /// 文字の実寸を使う（ドラッグ中の選択の更新のたびに文字を測り直さない。 計画そのものは毎回作る）。
    /// </remarks>
    public TextRecognitionDrawPlan ResolveDrawPlan()
        => _document is { } document
            ? ResolveDrawPlanCore(document, ImageDisplayRect, GetLineLayouts(), Selection, RectangleSelection)
            : TextRecognitionDrawPlan.Empty;

    /// <summary>表示座標の位置が認識した文字の上かを判定し、指している文字の間を求める。</summary>
    /// <param name="displayPoint">表示座標（DIP）の位置。</param>
    /// <param name="position">指している文字の間（文字の上でない場合は既定値）。</param>
    /// <returns>文字の上を指している場合は <see langword="true"/>。</returns>
    /// <remarks><b>文字の無い余白を押したときは <see langword="false"/> を返す</b>（ホストは余白の操作（パン等）を行える）。</remarks>
    public bool TryHitTest(EsPoint displayPoint, out TextRecognitionTextPosition position)
    {
        position = default;
        if (_document is not { } document)
        {
            return false;
        }

        if (_measurer is null)
        {
            return TryHitTest(document, ImageDisplayRect, displayPoint, out position, measurer: null, Appearance);
        }

        foreach (var layout in GetLineLayouts())
        {
            if (layout is null || !layout.TextRect.Contains(displayPoint))
            {
                continue;
            }

            position = ResolvePosition(layout, displayPoint.X);
            return true;
        }

        return false;
    }

    /// <summary>表示座標の位置が選択ハイライトの矩形の内側かを判定する。</summary>
    /// <param name="displayPoint">表示座標（DIP）の位置。</param>
    /// <returns>選択ハイライトの内側を指している場合は <see langword="true"/>。</returns>
    /// <remarks>
    /// 選択ハイライトは描画計画の選択矩形で表し、右クリックのメニュー表示にも同じ矩形を使う。
    /// <b>行選択方式と矩形選択方式の両方の選択</b>を対象にする（どちらの方式でも選択ハイライトの上で
    /// 右クリックのメニュー（コピー）を開けるようにする）。 選択が無い場合は矩形を作らない。
    /// </remarks>
    public bool ContainsSelectionPoint(EsPoint displayPoint)
    {
        if (!HasSelection)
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
    /// <remarks>
    /// <b>文字の上で押したときだけ選択を始める</b>（矩形選択方式も同じ）。 文字の無い余白を押したときは
    /// <see langword="false"/> を返し、ホストが余白の操作（画像のパン等）を行えるようにする。<br/>
    /// 矩形選択方式では、押した位置（元画像ピクセル）を始点として保持し、<see cref="ExtendSelection(EsPoint)"/> で
    /// 終点までの矩形へ広げる。
    /// </remarks>
    public bool TryBeginSelection(EsPoint displayPoint)
    {
        if (!TryHitTest(displayPoint, out var position))
        {
            ClearSelectionCore();
            return false;
        }

        if (_selectionMode == TextRecognitionSelectionMode.Rectangle && _document is { } document)
        {
            // 押した位置（元画像ピクセル）を始点として覚える（矩形はドラッグで広げたときに作る。
            // 押しただけで離した場合は何も選ばない）
            _selection = null;
            _rectangleAnchor = ToSourcePixel(document, ImageDisplayRect, displayPoint);
            _rectangleSelection = null;
            OnChanged();
            return true;
        }

        _rectangleSelection = null;
        _rectangleAnchor = null;
        BeginSelection(position);
        return true;
    }

    /// <summary>文字の位置から選択を始める（行選択方式）。</summary>
    /// <param name="position">選択を始める文字の間。</param>
    public void BeginSelection(TextRecognitionTextPosition position)
    {
        _selection = new TextRecognitionTextRange(position, position);
        _rectangleSelection = null;
        _rectangleAnchor = null;
        OnChanged();
    }

    /// <summary>ドラッグ中の位置まで選択を広げる。</summary>
    /// <param name="displayPoint">表示座標（DIP）の位置。</param>
    /// <remarks>
    /// <b>矩形選択方式では押下の位置と現在位置を対角とする矩形（元画像ピクセル）へ広げる</b>。 画像の表示矩形の外へ
    /// 出ても画像の端へ丸めるため、選択は途中で止まらない。<br/>
    /// <b>行選択方式では行の外や文字の無い余白へ動いても選択を続ける</b>: ドラッグ中のポインターは行の帯から
    /// 少し外れる（斜めに動く・行と行の間を通る）ため、文字の上だけを対象にすると選択が途中で止まり、
    /// ポインターの位置と選択の範囲が食い違う。 最も近い行へ寄せ、行の外へ出た X は端へ丸める。
    /// </remarks>
    public void ExtendSelection(EsPoint displayPoint)
    {
        if (_selectionMode == TextRecognitionSelectionMode.Rectangle)
        {
            if (_rectangleAnchor is not { } anchor || _document is not { } rectangleDocument
                || !CanMap(rectangleDocument, ImageDisplayRect))
            {
                return;
            }

            var current = ToSourcePixel(rectangleDocument, ImageDisplayRect, displayPoint);
            // ポインターがあった画素を含める（同じ行を水平にドラッグしても高さ 1 ピクセルの帯になる）
            var rectangle = EsRectInt.FromLTRB(
                Math.Min(anchor.X, current.X),
                Math.Min(anchor.Y, current.Y),
                Math.Max(anchor.X, current.X) + 1,
                Math.Max(anchor.Y, current.Y) + 1);
            if (_rectangleSelection == rectangle)
            {
                return;
            }

            _rectangleSelection = rectangle;
            OnChanged();
            return;
        }

        if (_selection is null || _document is not { } document || !CanMap(document, ImageDisplayRect))
        {
            return;
        }

        var imageRect = ImageDisplayRect;
        if (displayPoint.X < imageRect.X
            || displayPoint.Y < imageRect.Y
            || displayPoint.X > imageRect.Right
            || displayPoint.Y > imageRect.Bottom)
        {
            return;
        }

        var layout = FindNearestLine(GetLineLayouts(), displayPoint);
        if (layout is not null)
        {
            ExtendSelection(ResolvePosition(layout, displayPoint.X));
        }
    }

    /// <summary>ドラッグ中の文字の位置まで選択を広げる（行選択方式）。</summary>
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
    public bool TrySelectWordAt(EsPoint displayPoint)
    {
        if (_document is null || !TryHitTest(displayPoint, out var position))
        {
            return false;
        }

        return TrySelectWord(position);
    }

    /// <summary>指定した文字の位置の語を選ぶ。</summary>
    /// <param name="position">選ぶ語を表す文字の間。</param>
    /// <returns>語を選べた場合は <see langword="true"/>。</returns>
    public bool TrySelectWord(TextRecognitionTextPosition position)
    {
        if (_document is not { } document)
        {
            return false;
        }

        _rectangleSelection = null;
        _rectangleAnchor = null;
        Selection = Map(document).SelectWord(position);
        return true;
    }

    /// <summary>すべてを選択する（どちらの方式でも全行を選ぶ。 行選択方式の範囲で表す）。</summary>
    public void SelectAll()
    {
        if (_document is { } document)
        {
            _rectangleSelection = null;
            _rectangleAnchor = null;
            Selection = Map(document).SelectAll();
        }
    }

    /// <summary>選択を解除する（行選択・矩形選択の両方）。</summary>
    public void ClearSelection() => ClearSelectionCore();

    /// <summary>選択を解除し、変わった場合だけ通知する。</summary>
    private void ClearSelectionCore()
    {
        if (_selection is null && _rectangleSelection is null && _rectangleAnchor is null)
        {
            return;
        }

        _selection = null;
        _rectangleSelection = null;
        _rectangleAnchor = null;
        OnChanged();
    }

    /// <summary>コピーする文字列を求める（選択があればその範囲、無ければ全体）。</summary>
    /// <returns>コピーする文字列。 結果が無い場合は空文字。</returns>
    public string GetText()
    {
        if (_document is not { } document)
        {
            return string.Empty;
        }

        if (_rectangleSelection is { IsEmpty: false } rectangle)
        {
            // **描いた文字の実寸で選ぶ**: 矩形と重なる文字の判定は、重ねて描く文字と同じ実寸
            // （選択のハイライトを描く位置）で行う。 OCR の単語の矩形で判定すると、描いた文字と
            // マウスの位置がずれる（行ごとに文字の幅が違うため、選択の端が行ごとにばらつく）。
            var layouts = GetLineLayouts();
            return layouts.IsDefaultOrEmpty
                ? Map(document).GetText(rectangle)
                : Map(document).GetText(ResolveRectangleSegments(document, ImageDisplayRect, layouts, rectangle));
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

    /// <summary>行ごとの描画の位置と実寸を取得する（結果・表示矩形・実測・外観が変わらない間は使い回す）。</summary>
    /// <returns>行ごとの描画の位置と実寸（描く行が無い場合は空）。</returns>
    /// <remarks>
    /// <b>文字の実測は重い</b>: 実測は UI の文字の仕組みで行うため、ドラッグ中の選択の更新のたびに
    /// 測り直すと操作が遅れる。 行の配置と実寸は結果・表示矩形・実測・外観だけで決まるため、
    /// それらが変わらない間は前回の結果を使う（選択の範囲は含めない）。
    /// </remarks>
    private ImmutableArray<LineLayout?> GetLineLayouts()
    {
        if (_layoutCacheValid
            && ReferenceEquals(_layoutDocument, _document)
            && _layoutImageDisplayRect == _imageDisplayRect
            && ReferenceEquals(_layoutMeasurer, _measurer)
            && _layoutAppearance == _appearance)
        {
            return _layoutCache;
        }

        var layouts = _document is { } document
            ? ResolveLineLayouts(document, _imageDisplayRect, _measurer, _appearance)
            : [];
        _layoutDocument = _document;
        _layoutImageDisplayRect = _imageDisplayRect;
        _layoutMeasurer = _measurer;
        _layoutAppearance = _appearance;
        _layoutCache = layouts;
        _layoutCacheValid = true;
        return layouts;
    }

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
    /// <param name="selection">行選択方式の選択の範囲。</param>
    /// <param name="rectangleSelection">矩形選択方式の選択の範囲（元画像ピクセル）。</param>
    /// <returns>行ごとの選択の矩形（表示座標）。</returns>
    /// <remarks>
    /// <b>矩形選択の範囲がある場合は矩形を優先する</b>（矩形と重なる文字を行ごとに塗る。 矩形そのものは描かない）。
    /// 矩形選択の範囲が無い場合は行選択の範囲を行ごとに塗る。
    /// </remarks>
    private static ImmutableArray<EsRect> ResolveSelectionRects(
        TextRecognitionDocument document,
        EsRect imageDisplayRect,
        ImmutableArray<LineLayout?> layouts,
        TextRecognitionTextRange? selection,
        EsRectInt? rectangleSelection)
    {
        ImmutableArray<TextRecognitionTextSegment> segments;
        if (rectangleSelection is { IsEmpty: false } rectangle)
        {
            segments = ResolveRectangleSegments(document, imageDisplayRect, layouts, rectangle);
        }
        else if (selection is { IsEmpty: false } range)
        {
            segments = new TextRecognitionTextMap(document).Resolve(range);
        }
        else
        {
            return [];
        }

        var rects = ImmutableArray.CreateBuilder<EsRect>();
        foreach (var segment in segments)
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

    /// <summary>矩形と重なる文字の範囲を、描いた文字の実寸から行ごとに求める（矩形選択方式）。</summary>
    /// <param name="document">対象の結果。</param>
    /// <param name="imageDisplayRect">画像の表示矩形。</param>
    /// <param name="layouts">行ごとの描画の位置と実寸。</param>
    /// <param name="rectangle">選択の矩形（元画像ピクセル）。</param>
    /// <returns>行ごとの選択（重なる文字が無い行は含まない）。</returns>
    /// <remarks>
    /// <b>判定は描いた文字の位置で行う</b>: マウスの位置（表示座標）と選択のハイライト（実測の文字の境界から描く）を
    /// 一致させるため、矩形を表示座標へ写し、実測の文字の矩形と重なる文字を選ぶ。 OCR の単語の矩形は実際に描いた
    /// 文字の幅と一致しないため、それで判定すると選択の端がマウスとずれる。 文字の矩形と少しでも重なる文字を含め、
    /// 単語の間の空白も文字として扱う（文字単位）。
    /// </remarks>
    private static ImmutableArray<TextRecognitionTextSegment> ResolveRectangleSegments(
        TextRecognitionDocument document,
        EsRect imageDisplayRect,
        ImmutableArray<LineLayout?> layouts,
        EsRectInt rectangle)
    {
        if (rectangle.IsEmpty || layouts.IsDefaultOrEmpty || !CanMap(document, imageDisplayRect))
        {
            return [];
        }

        var scaleX = imageDisplayRect.Width / document.ImageWidth;
        var scaleY = imageDisplayRect.Height / document.ImageHeight;
        var left = imageDisplayRect.X + (rectangle.X * scaleX);
        var top = imageDisplayRect.Y + (rectangle.Y * scaleY);
        var right = imageDisplayRect.X + (rectangle.Right * scaleX);
        var bottom = imageDisplayRect.Y + (rectangle.Bottom * scaleY);

        var segments = ImmutableArray.CreateBuilder<TextRecognitionTextSegment>();
        foreach (var layout in layouts)
        {
            if (layout is null)
            {
                continue;
            }

            var metrics = layout.Metrics;
            var length = Math.Min(layout.Text.Length, metrics.Length);
            if (length <= 0)
            {
                continue;
            }

            var textTop = layout.TextY;
            var textBottom = layout.TextY + metrics.Size.Height;
            if (textBottom <= top || textTop >= bottom)
            {
                continue;
            }

            var start = -1;
            var end = -1;
            for (var i = 0; i < length; i++)
            {
                var charLeft = layout.TextX + metrics.ResolveOffset(i);
                var charRight = layout.TextX + metrics.ResolveOffset(i + 1);
                if (charRight <= left || charLeft >= right)
                {
                    continue;
                }

                if (start < 0)
                {
                    start = i;
                }

                end = i + 1;
            }

            if (start < 0 || end <= start)
            {
                continue;
            }

            // 選択の範囲の矩形は元画像ピクセル（行の文字の外接矩形）で持つ
            var firstLeft = layout.TextX + metrics.ResolveOffset(start);
            var lastRight = layout.TextX + metrics.ResolveOffset(end);
            var bounds = EsRectInt.FromLTRB(
                (int)Math.Floor((firstLeft - imageDisplayRect.X) / scaleX),
                (int)Math.Floor((textTop - imageDisplayRect.Y) / scaleY),
                (int)Math.Ceiling((lastRight - imageDisplayRect.X) / scaleX),
                (int)Math.Ceiling((textBottom - imageDisplayRect.Y) / scaleY));
            segments.Add(new TextRecognitionTextSegment(layout.Index, start, end, bounds));
        }

        return segments.ToImmutable();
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

            if (layout.TextRect.Contains(point))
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

    /// <summary>表示座標の位置を、元画像の画素の位置へ戻す（矩形選択の端点）。</summary>
    /// <param name="document">対象の結果。</param>
    /// <param name="imageDisplayRect">画像の表示矩形。</param>
    /// <param name="displayPoint">表示座標の位置。</param>
    /// <returns>元画像ピクセルの位置（0 以上・画像の幅と高さ未満）。</returns>
    /// <remarks>
    /// <b>画像の外へドラッグしても選択を続ける</b>: ドラッグ中のポインターは画像の外へ出ることがあり、
    /// 外れた時点で止まるとポインターと選択の範囲が食い違う。 画素の添字は 0 以上・幅と高さ未満へ丸める。
    /// </remarks>
    private static EsPointInt ToSourcePixel(
        TextRecognitionDocument document, EsRect imageDisplayRect, EsPoint displayPoint)
    {
        var scaleX = document.ImageWidth / imageDisplayRect.Width;
        var scaleY = document.ImageHeight / imageDisplayRect.Height;
        var x = (int)Math.Round((displayPoint.X - imageDisplayRect.X) * scaleX);
        var y = (int)Math.Round((displayPoint.Y - imageDisplayRect.Y) * scaleY);
        return new EsPointInt(
            Math.Clamp(x, 0, Math.Max(0, document.ImageWidth - 1)),
            Math.Clamp(y, 0, Math.Max(0, document.ImageHeight - 1)));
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
