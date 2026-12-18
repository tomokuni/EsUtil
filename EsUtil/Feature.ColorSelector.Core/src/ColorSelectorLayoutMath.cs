namespace EsUtil.Feature.ColorSelector;

/// <summary>色選択コントロールのレイアウト計算（タブの幅・格子の寸法・入力欄の展開ボタンの判定）。</summary>
/// <remarks>
/// <b>状態を持たない純粋計算</b>: 文字の実寸を測る処理は UI フレームワークに依存するため、
/// 呼び出し側が計測関数として渡す（渡さない場合は文字数からの近似を使う）。<br/>
/// <b>3 UI で同じ規則を使う</b>: タブの幅の配分・格子の寸法・一覧の幅の下限をここで単一所有する。
/// </remarks>
public static class ColorSelectorLayoutMath
{
    /// <summary>題名の実寸から一覧のタブの行を出すかどうかを決める。</summary>
    /// <param name="tabCount">表示できるタブの数。</param>
    /// <param name="showTabTitles">題名を出す設定かどうか。</param>
    /// <returns>タブの行を出す場合は <see langword="true"/>。</returns>
    /// <remarks>
    /// <b>タブが 1 つだけのときに効く</b>: 切り替える相手が無いため、題名を省いて一覧を狭くできる。<br/>
    /// タブが 2 つ以上あるときは切り替えに必要なので、設定に関わらず出す。
    /// </remarks>
    public static bool ShouldShowTabStrip(int tabCount, bool showTabTitles) => tabCount > 1 || showTabTitles;

    /// <summary>題名の幅を文字数から近似する（実寸を測れない環境の予備）。</summary>
    /// <param name="title">題名。</param>
    /// <returns>近似の幅（DIP）。</returns>
    public static double ApproximateTabTitleWidth(string title)
        => (title.Length * ColorSelectorMetrics.CategoryTabFontSize * 0.6) + ColorSelectorMetrics.CategoryTabHorizontalPadding;

    /// <summary>タブの行の幅（DIP）を求める（表示中のタブと余白の合計）。</summary>
    /// <param name="tabs">開くタブ。</param>
    /// <param name="measureTabTitle">題名の幅（DIP）を測る関数。 null の場合は文字数から近似する。</param>
    /// <param name="minimumTabWidth">タブ 1 つ分の最小幅（DIP）。</param>
    /// <param name="tabSpacing">タブとタブの間の余白（DIP）。</param>
    /// <param name="trailingWidth">タブの右端に置くボタンの幅（DIP。 0 の場合は置かない）。</param>
    /// <returns>幅（DIP）。</returns>
    /// <remarks>
    /// <b>各タブは最小幅を下回らない</b>: それを超える長いカスタム題名は実寸（Fit 幅）へ広げる。<br/>
    /// <b>右端のボタンの幅も含める</b>: タブが 1 つも無い場合は 0 を返す（行そのものを出さない）。
    /// </remarks>
    public static double ResolveTabStripWidth(
        IReadOnlyList<ColorSelectorTabSpec> tabs,
        Func<string, double>? measureTabTitle = null,
        double minimumTabWidth = ColorSelectorMetrics.MinTabWidth,
        double tabSpacing = ColorSelectorMetrics.TabSpacing,
        double trailingWidth = 0)
    {
        ArgumentNullException.ThrowIfNull(tabs);
        if (tabs.Count == 0)
        {
            return 0;
        }

        var measure = measureTabTitle ?? ApproximateTabTitleWidth;
        var total = 0.0;
        foreach (var tab in tabs)
        {
            total += Math.Max(minimumTabWidth, measure(tab.Title));
        }

        total += (tabs.Count - 1) * tabSpacing;
        return trailingWidth > 0 ? total + tabSpacing + trailingWidth : total;
    }

    /// <summary>タブごとの列幅を求める（最低幅を確保し、余りを均等に配る）。</summary>
    /// <param name="tabs">並べるタブ。</param>
    /// <param name="width">一覧の幅（DIP）。</param>
    /// <param name="measureTabTitle">題名の幅（DIP）を測る関数。 null の場合は文字数から近似する。</param>
    /// <param name="minimumTabWidth">タブ 1 つ分の最小幅（DIP）。</param>
    /// <param name="tabSpacing">タブとタブの間の余白（DIP）。</param>
    /// <param name="trailingWidth">タブの右端に置くボタンの幅（DIP。 0 の場合は置かない）。</param>
    /// <returns>タブごとの列幅（DIP）。</returns>
    /// <remarks>
    /// <b>標準タブの題名の最大幅を最低幅にする</b>（呼び出し側が <paramref name="minimumTabWidth"/> で渡す）:
    /// どのタブもその幅を下回らない。<br/>
    /// <b>長いカスタム題名は実寸へ広げる</b>: 最低幅を超える題名は省略せず、その幅を使う。<br/>
    /// <b>右端のボタンの幅はタブへ配らない</b>: ボタンの幅とその前の余白を除いた残りをタブへ配る。<br/>
    /// <b>上限の幅に収まらないときは按分して詰める</b>: はみ出すとタブが一覧の外へ描かれる。
    /// </remarks>
    public static IReadOnlyList<double> ResolveTabColumnWidths(
        IReadOnlyList<ColorSelectorTabSpec> tabs,
        double width,
        Func<string, double>? measureTabTitle = null,
        double minimumTabWidth = ColorSelectorMetrics.MinTabWidth,
        double tabSpacing = ColorSelectorMetrics.TabSpacing,
        double trailingWidth = 0)
    {
        ArgumentNullException.ThrowIfNull(tabs);
        if (tabs.Count == 0)
        {
            return [];
        }

        var measure = measureTabTitle ?? ApproximateTabTitleWidth;
        var widths = new double[tabs.Count];
        var total = 0.0;
        for (var i = 0; i < tabs.Count; i++)
        {
            widths[i] = Math.Max(minimumTabWidth, measure(tabs[i].Title));
            total += widths[i];
        }

        // 右端のボタンの分（幅と、その前の余白）をタブへ配らない
        var reserved = trailingWidth > 0 ? trailingWidth + tabSpacing : 0;
        var available = width - reserved - ((tabs.Count - 1) * tabSpacing);
        var remaining = available - total;
        if (remaining > 0)
        {
            var share = remaining / tabs.Count;
            for (var i = 0; i < widths.Length; i++)
            {
                widths[i] += share;
            }
        }
        else if (remaining < 0 && available > 0)
        {
            // 上限の幅に収まらないときは按分して詰める（はみ出すとタブが一覧の外へ描かれる）
            var factor = available / total;
            for (var i = 0; i < widths.Length; i++)
            {
                widths[i] *= factor;
            }
        }

        return widths;
    }

    /// <summary>タブの題名の実寸と一覧の幅の下限から、一覧ポップアップの幅を決める。</summary>
    /// <param name="frameWidth">互換用の引数。 コントロールの幅を一覧へ含めないため、値を使わない。</param>
    /// <param name="showTabStrip">タブの行を出すかどうか。</param>
    /// <param name="tabs">並べるタブ。</param>
    /// <param name="contentWidth">タブの中身のうち最も広いものの幅（DIP）。</param>
    /// <param name="measureTabTitle">題名の幅（DIP）を測る関数。 null の場合は文字数から近似する。</param>
    /// <param name="minimumTabWidth">タブ 1 つ分の最小幅（DIP）。</param>
    /// <param name="tabSpacing">タブとタブの間の余白（DIP）。</param>
    /// <param name="trailingWidth">タブの右端に置くボタンの幅（DIP。 0 の場合は置かない）。</param>
    /// <returns>一覧の幅（DIP）。</returns>
    /// <remarks>
    /// <b>格子 8 列分の幅を下限にする</b>: 一覧の幅は <see cref="ColorSelectorMetrics.MinPopupSwatchColumns"/> 列分
    /// （256 DIP。 <see cref="CalculateSwatchGridWidth"/>）を下回らない。 内容やタブの行が広ければそちらに合わせる。
    /// </remarks>
    public static double ResolvePopupWidth(
        double frameWidth,
        bool showTabStrip,
        IReadOnlyList<ColorSelectorTabSpec> tabs,
        double contentWidth,
        Func<string, double>? measureTabTitle = null,
        double minimumTabWidth = ColorSelectorMetrics.MinTabWidth,
        double tabSpacing = ColorSelectorMetrics.TabSpacing,
        double trailingWidth = 0)
    {
        _ = frameWidth;
        ArgumentNullException.ThrowIfNull(tabs);

        var width = Math.Max(contentWidth, CalculateSwatchGridWidth(ColorSelectorMetrics.MinPopupSwatchColumns));
        if (showTabStrip)
        {
            width = Math.Max(width, ResolveTabStripWidth(tabs, measureTabTitle, minimumTabWidth, tabSpacing, trailingWidth));
        }

        return width;
    }

    /// <summary>格子の幅を決める（セルの大きさ × 列数）。</summary>
    /// <param name="columns">■ を並べる列数。</param>
    /// <returns>格子の幅（DIP）。 列数が 1 未満の場合は 1 列分。</returns>
    /// <remarks>
    /// <b>列数 0 は格子にしない</b>: 0 は色名付きの一覧を表すため、格子を作るときは 1 列へ丸める。
    /// </remarks>
    public static double CalculateSwatchGridWidth(int columns)
        => ColorSelectorMetrics.SwatchCellSize * Math.Max(1, columns);

    /// <summary>格子に必要な行数を決める。</summary>
    /// <param name="itemCount">並べる色の数。</param>
    /// <param name="columns">■ を並べる列数。</param>
    /// <returns>必要な行数。 0 件なら 0。</returns>
    /// <remarks><paramref name="columns"/> 列で折り返す（16 色なら 6 列 × 3 行、40 色なら 8 列 × 5 行）。</remarks>
    public static int CalculateSwatchRows(int itemCount, int columns)
    {
        var actualColumns = Math.Max(1, columns);
        return itemCount <= 0 ? 0 : (itemCount + actualColumns - 1) / actualColumns;
    }

    /// <summary>スクロールする色名一覧へ生成する行の範囲を決める。</summary>
    /// <param name="itemCount">一覧の項目数。</param>
    /// <param name="verticalOffset">スクロール位置。</param>
    /// <param name="rowHeight">1 行の高さ（DIP。 正の値）。</param>
    /// <param name="visibleHeight">表示領域の高さ（DIP）。</param>
    /// <returns>表示する最初と最後の行。 項目が無い場合は (-1, -1)。</returns>
    public static (int First, int Last) ResolveVisibleRowRange(
        int itemCount,
        double verticalOffset,
        double rowHeight,
        double visibleHeight)
    {
        if (itemCount <= 0)
        {
            return (-1, -1);
        }

        var first = Math.Max(0, (int)(verticalOffset / rowHeight) - 2);
        var visibleRowCount = (int)Math.Ceiling(visibleHeight / rowHeight) + 4;
        var last = Math.Min(itemCount - 1, first + visibleRowCount);
        return (first, last);
    }

    /// <summary>押下の位置が右端の展開ボタンの範囲かどうかを判定する。</summary>
    /// <param name="x">入力欄内の押下の位置（DIP）。</param>
    /// <param name="width">入力欄の幅（DIP）。</param>
    /// <param name="toggleWidth">展開ボタンの操作領域の幅（DIP。 右端からの距離）。</param>
    /// <returns>展開ボタンの範囲なら <see langword="true"/>。</returns>
    public static bool IsInToggleArea(double x, double width, double toggleWidth)
        => x >= width - toggleWidth;

    /// <summary>展開ボタンの操作領域の幅（DIP。 右端からの距離）を求める。</summary>
    /// <param name="overlayWidth">標準テンプレートの展開操作領域の幅（DIP。 取得できないときは 0）。</param>
    /// <param name="overlayRightMargin">その右の余白（DIP）。</param>
    /// <param name="fallbackToggleWidth">標準テンプレートから取得できないときに使う幅（DIP）。</param>
    /// <returns>操作領域の幅（DIP）。</returns>
    public static double ResolveToggleWidth(double overlayWidth, double overlayRightMargin, double fallbackToggleWidth)
        => overlayWidth > 0 ? overlayWidth + overlayRightMargin : fallbackToggleWidth;
}
