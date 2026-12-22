
namespace EsUtil.Feature.ColumnPacking.Core.Internal;

/// <summary><b>列メトリクス（幅と高さ）のキャッシュ機構</b></summary>
internal sealed class ColumnMetricsCache(Size[] items, Space space, int estimatedCapacity = 1000)
{
    internal readonly Dictionary<ColumnSegment, Size> _cache = new(estimatedCapacity);

    /// <summary><b>キャッシュをクリアします</b></summary>
    /// <remarks>
    /// キャッシュ内の全てのエントリを削除します。<br/>
    /// メモリ解放を目的として使用してください。<br/>
    /// </remarks>
    public void Clear()
        => _cache.Clear();

    /// <summary><b>列メトリクスをキャッシュに登録します</b></summary>
    /// <remarks>
    /// 指定されたキーが既に存在する場合、登録は行われません。<br/>
    /// 強制的に上書きしたい場合は、Dictionary の直接アクセスを検討してください。<br/>
    /// </remarks>
    /// <param name="key">列セグメント（キー）</param>
    /// <param name="metrics">列の幅と高さ</param>
    public void SetMetrics(ColumnSegment key, Size metrics)
        => _cache.TryAdd(key, metrics);

    /// <summary><b>列メトリクスを取得します（キャッシュ付き遅延計算）</b></summary>
    /// <param name="key">列セグメント</param>
    /// <returns>列の (幅, 高さ) タプル</returns>
    public Size GetMetrics(ColumnSegment key)
    {
        // キャッシュに該当キーが存在するかチェックする
        if (_cache.TryGetValue(key, out var metrics))
            return metrics;

        // 存在しない場合は遅延計算してキャッシュに登録する
        metrics = CalcMetrics(key);
        _cache[key] = metrics;
        return metrics;
    }

    /// <summary><b>指定の範囲のアイテムから列のメトリクス（幅と高さ）を計算します</b></summary>
    /// <param name="segment">列セグメント（範囲指定）</param>
    /// <returns>列の (幅, 高さ) タプル</returns>
    public Size CalcMetrics(ColumnSegment segment)
    {
        // セグメントの範囲が無効な場合はデフォルト値を返す
        if (segment.StartIndex > segment.EndIndex)
            return default;

        // 配列から ReadOnlySpan を切り出す（C# 14 の第一級 Span により、Span を通常の型と同様に扱える）
        int length = segment.EndIndex - segment.StartIndex + 1;
        ReadOnlySpan<Size> itemsSpan = items.AsSpan(segment.StartIndex, length);

        // 行間スペースの合計を初期値として設定
        double totalHeight = (length - 1) * space.Row;
        double maxWidth = 0.0;

        foreach (var (Width, Height) in itemsSpan)
        {
            totalHeight += Height;
            // 列の幅は最大アイテム幅
            if (Width > maxWidth)
                maxWidth = Width;
        }

        return new Size(maxWidth, totalHeight);
    }
}
