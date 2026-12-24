using System.Text;
using EsUtil.Feature.ColumnPacking.Core.Internal;

namespace EsUtil.Feature.ColumnPacking;

/// <summary>複数列の配置の計算（<see cref="ColumnPacker"/>）の呼び出しと結果の保持を単一所有する。</summary>
/// <remarks>
/// <b>UI は子要素の計測結果だけを渡す</b>: 幅の上限の決定（確定しないパスでは直前に確定した幅を使う）・
/// 最適レイアウトの計算・結果（使用幅・最小の高さ・列数・列の区切り・項目の座標）の取得までを本クラスが行う。<br/>
/// <b>項目や設定が変わったら実体を作り直す</b>: 項目の寸法または余白・列数の上限が前回と異なるときは作り直す
/// （UI は項目の変更通知で <see cref="Reset()"/> を呼ぶ必要がない）。
/// </remarks>
public sealed class ColumnPackingCore
{
    /// <summary>直近の計算に使った配置の実体（未計算は <see langword="null"/>）。</summary>
    private ColumnPacker? _layout;

    /// <summary>直近の計算に使った項目の寸法（外から実体を渡した直後は <see langword="null"/>）。</summary>
    private (double Width, double Height)[]? _items;

    /// <summary>直近の計算に使った余白と列数の上限（外から実体を渡した直後は <see langword="null"/>）。</summary>
    private (double RowSpace, double ColumnSpace, int ColumnLimit)? _configuration;

    /// <summary>直前に確定した幅の上限（DIP。 0 は未確定）。</summary>
    /// <remarks>
    /// <b>幅が確定しないパスがあるため保持する</b>: <c>ScrollViewer</c> は内容を「無限大の幅」と
    /// 「表示領域の幅」の両方で測ることがあり、無限大のパスで別の結果を返すと 2 つのレイアウトが交互に現れて確定しない。
    /// </remarks>
    private double _lastWidthLimit;

    /// <summary>直近に返した使用幅の表示値。</summary>
    private string? _lastUsedText;

    /// <summary>直近に返した最小高さの表示値。</summary>
    private string? _lastMinHeightText;

    /// <summary>直近に取得した列の区切り配列。</summary>
    private (int StartIndex, int EndIndex)[]? _lastSegments;

    /// <summary>直近に取得した列の区切りの文字列表現。</summary>
    private string? _lastSegmentsText;

    /// <summary>直近に取得した項目の座標配列。</summary>
    private IReadOnlyList<(double X, double Y, double Width, double Height)>? _lastLayouts;

    /// <summary>直近に取得した項目の Y 座標配列。</summary>
    private IReadOnlyList<double>? _lastItemY;

    /// <summary>直近の計算に使った配置の実体を取得または設定する（未計算は <see langword="null"/>）。</summary>
    /// <value>配置の実体。 <see langword="null"/> を設定すると破棄する（次の計算で作り直す）。</value>
    /// <remarks>
    /// <b>外から渡した実体はそのまま使う</b>: 次に計算するときは、渡した実体の項目と比較して作り直すかを決める。
    /// </remarks>
    internal ColumnPacker? Layout
    {
        get => _layout;
        set
        {
            _layout = value;
            _items = null;
            _configuration = null;
            _lastWidthLimit = 0;
            ClearLastResult();
        }
    }

    /// <summary>配置の実体を破棄する（次の計算で作り直す）。</summary>
    public void Reset()
    {
        _layout = null;
        _items = null;
        _configuration = null;
        _lastWidthLimit = 0;
        ClearLastResult();
    }

    /// <summary>幅の上限を決める（確定しないパスでは直前に確定した幅を使う）。</summary>
    /// <param name="availableWidth">親から提示された幅。</param>
    /// <returns>幅の上限。 まだ分からない場合は 0。</returns>
    public double ResolveWidthLimit(double availableWidth)
        => !double.IsInfinity(availableWidth) && availableWidth > 0 ? availableWidth : _lastWidthLimit;

    /// <summary>項目の寸法から配置を計算する。</summary>
    /// <param name="items">項目の寸法（幅・高さ。 DIP）。 空にできない。</param>
    /// <param name="availableWidth">親から提示された幅。</param>
    /// <param name="rowSpace">行間（DIP）。</param>
    /// <param name="columnSpace">列間（DIP）。</param>
    /// <param name="columnLimit">列の上限。</param>
    /// <param name="method">配置の方法。</param>
    /// <returns>計算結果。</returns>
    /// <exception cref="ArgumentException"><paramref name="items"/> が空の場合。</exception>
    /// <remarks>
    /// <b>幅が確定しないパスでは 1 列として扱う</b>: 幅の上限が 0 以下のときは列数の制約が無いものとして
    /// <see cref="ColumnPacker.SolveSingleColumnLayout"/> を使う。<br/>
    /// <b>項目や設定が変わったら実体を作り直す</b>: 項目の寸法または余白・列数の上限が前回と異なるときは作り直す。
    /// </remarks>
    public ColumnPackingLayoutResult Solve(
        ReadOnlySpan<(double Width, double Height)> items,
        double availableWidth,
        double rowSpace,
        double columnSpace,
        int columnLimit,
        ColumnPackingAlgorithm method)
    {
        if (items.IsEmpty)
        {
            throw new ArgumentException("項目が空です。", nameof(items));
        }

        var configuration = (rowSpace, columnSpace, columnLimit);
        if (_layout is null
            || (_items is { } known && (!Match(known, items) || _configuration != configuration)))
        {
            _items = items.ToArray();
            _configuration = configuration;
            _layout = new ColumnPacker(_items, (rowSpace, columnSpace), columnLimit);
        }
        else if (_items is null)
        {
            // 外から渡された実体をそのまま使う（次の計算から項目と設定を照合する）
            _items = items.ToArray();
            _configuration = configuration;
        }

        _layout.CurrentMethod = method;

        var widthLimit = ResolveWidthLimit(availableWidth);
        (double UsedWidth, double MinHeight) size;
        if (!(widthLimit > 0))
        {
            size = _layout.SolveSingleColumnLayout();
        }
        else
        {
            _lastWidthLimit = widthLimit;
            size = _layout.Solve(widthLimit);
        }

        return BuildResult(size, trackChange: true);
    }

    /// <summary>直近の計算結果を取得する（未計算は <see langword="null"/>）。</summary>
    /// <returns>直近の計算結果。 計算していない場合は <see langword="null"/>。</returns>
    public ColumnPackingLayoutResult? GetLastResult()
        => _layout is null || _items is null ? null : BuildResult(_layout.GetLastResult(), trackChange: false);

    /// <summary>項目の寸法が直近の計算に使ったものと同じかどうかを判定する。</summary>
    /// <param name="known">直近の計算に使った項目の寸法。</param>
    /// <param name="items">今回の項目の寸法。</param>
    /// <returns>同じ場合は <see langword="true"/>。</returns>
    private static bool Match((double Width, double Height)[] known, ReadOnlySpan<(double Width, double Height)> items)
    {
        if (known.Length != items.Length)
        {
            return false;
        }

        for (var i = 0; i < items.Length; i++)
        {
            if (known[i] != items[i])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>2 つの列の区切り配列が同じかどうかを判定する。</summary>
    private static bool MatchSegments(
        (int StartIndex, int EndIndex)[] known,
        (int StartIndex, int EndIndex)[] segments)
    {
        if (known.Length != segments.Length)
        {
            return false;
        }

        for (var i = 0; i < known.Length; i++)
        {
            if (known[i] != segments[i])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>直近の結果に保持した配列と表示値を破棄する。</summary>
    private void ClearLastResult()
    {
        _lastUsedText = null;
        _lastMinHeightText = null;
        _lastSegments = null;
        _lastSegmentsText = null;
        _lastLayouts = null;
        _lastItemY = null;
    }

    /// <summary>直近の計算結果を組み立てる。</summary>
    /// <param name="size">使用幅と最小の高さ。</param>
    /// <param name="trackChange">結果の変化を判定して表示値を更新する場合は <see langword="true"/>。</param>
    /// <returns>計算結果。</returns>
    private ColumnPackingLayoutResult BuildResult((double UsedWidth, double MinHeight) size, bool trackChange)
    {
        var layout = _layout!;
        var segments = layout.GetLastColumnSegments();
        var oldUsedText = _lastUsedText;
        var oldMinHeightText = _lastMinHeightText;
        var oldSegmentsText = _lastSegmentsText;
        string segmentsText;
        if (_lastSegments is not null
            && MatchSegments(_lastSegments, segments)
            && _lastSegmentsText is not null)
        {
            segmentsText = _lastSegmentsText;
        }
        else
        {
            segmentsText = BuildSegmentsText(segments);
            _lastSegments = segments;
            _lastSegmentsText = segmentsText;
        }

        var usedText = ColumnPackingLayoutResult.FormatValue(size.UsedWidth);
        var minHeightText = ColumnPackingLayoutResult.FormatValue(size.MinHeight);
        var changed = trackChange
            && (!string.Equals(usedText, oldUsedText, StringComparison.Ordinal)
                || !string.Equals(minHeightText, oldMinHeightText, StringComparison.Ordinal)
                || !string.Equals(segmentsText, oldSegmentsText, StringComparison.Ordinal));
        if (changed)
        {
            _lastUsedText = usedText;
            _lastMinHeightText = minHeightText;
            _lastSegmentsText = segmentsText;
        }

        IReadOnlyList<(double X, double Y, double Width, double Height)> layouts = layout.GetLastItemLayouts();
        IReadOnlyList<double> itemY;
        if (ReferenceEquals(layouts, _lastLayouts) && _lastItemY is not null)
        {
            itemY = _lastItemY;
        }
        else
        {
            var itemYArray = new double[layouts.Count];
            for (var i = 0; i < layouts.Count; i++)
            {
                itemYArray[i] = layouts[i].Y;
            }

            _lastLayouts = layouts;
            itemY = Array.AsReadOnly(itemYArray);
            _lastItemY = itemY;
        }

        return new ColumnPackingLayoutResult(
            size.UsedWidth, size.MinHeight, segments.Length, segmentsText, itemY, layouts, changed);
    }

    /// <summary>列の区切りを文字列へ組み立てる。</summary>
    private static string BuildSegmentsText((int StartIndex, int EndIndex)[] segments)
    {
        var builder = new StringBuilder(segments.Length * 4 + 2);
        builder.Append('[');
        for (var i = 0; i < segments.Length; i++)
        {
            if (i > 0)
            {
                builder.Append(',');
            }

            builder.Append(segments[i].EndIndex);
        }

        builder.Append(']');
        return builder.ToString();
    }
}