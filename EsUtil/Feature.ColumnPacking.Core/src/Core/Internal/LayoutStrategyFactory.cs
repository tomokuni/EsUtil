using static EsUtil.Feature.ColumnPacking.Core.Internal.ColumnPacker;

namespace EsUtil.Feature.ColumnPacking.Core.Internal;

/// <summary><b>Layout Strategy インスタンスを生成する Factory クラス</b></summary>
/// <param name="items">アイテム配列。</param>
/// <param name="space">行間・列間スペース。</param>
/// <param name="columnLimit">列数上限。</param>
/// <param name="metricsCache">全 Strategy で共有するメトリクスキャッシュ。</param>
internal sealed class LayoutStrategyFactory(
    Size[] items,
    Space space,
    int columnLimit,
    ColumnMetricsCache metricsCache)
{
    internal DPLayoutStrategy? _dpStrategy;
    internal GreedyLayoutStrategy? _greedyStrategy;
    internal BinarySearchLayoutStrategy? _binarySearchStrategy;
    internal BinarySearchOptions? _bSearchOptions;

    /// <summary><b>使用するレイアウト計算アルゴリズムを取得または設定します</b></summary>
    /// <remarks>
    /// GetStrategy() で使用するアルゴリズムを指定します。<br/>
    /// デフォルトは BinarySearch です。<br/>
    /// </remarks>
    public ColumnPackingAlgorithm CurrentMethod { get; set; } = ColumnPackingAlgorithm.BinarySearch;

    /// <summary><b>BinarySearch 用のオプションを取得または設定します（遅延初期化）</b></summary>
    public BinarySearchOptions CurrentBinarySearchOptions
    {
        get
        {
            // BinarySearchOptions が未初期化の場合、デフォルト値を設定する
            _bSearchOptions ??= ColumnPacker.BinarySearchOptions.Default;
            return _bSearchOptions.Value;
        }
        set
        {
            // 新しいオプションを設定し、BinarySearch Strategy をリセットする
            _bSearchOptions = value;
            value.Validate();

            // BinarySearchLayoutStrategy をリセット（新しい Options を反映させる）
            _binarySearchStrategy = null;
        }
    }

    /// <summary><b>指定のメソッドに対応した Strategy インスタンスを取得します</b></summary>
    /// <returns>対応する Strategy インスタンス。</returns>
    /// <exception cref="ArgumentException">不正なメソッド指定時に発生。</exception>
    public ILayoutStrategy GetStrategy()
    {
        // CurrentMethod に応じて対応する Strategy を取得または作成する
        return CurrentMethod switch
        {
            ColumnPackingAlgorithm.DynamicProgramming => GetOrCreateDPStrategy(),
            ColumnPackingAlgorithm.Greedy => GetOrCreateGreedyStrategy(),
            ColumnPackingAlgorithm.BinarySearch => GetOrCreateBinarySearchStrategy(),
            _ => throw new ArgumentException($"Invalid method: {CurrentMethod}", nameof(CurrentMethod))
        };
    }

    /// <summary><b>DP Strategy インスタンスを取得または作成します（遅延初期化）</b></summary>
    /// <returns>DPLayoutStrategy インスタンス。</returns>
    private ILayoutStrategy GetOrCreateDPStrategy() => _dpStrategy
        ??= new DPLayoutStrategy(items, space, columnLimit, metricsCache);

    /// <summary><b>Greedy Strategy インスタンスを取得または作成します（遅延初期化）</b></summary>
    /// <returns>GreedyLayoutStrategy インスタンス。</returns>
    private ILayoutStrategy GetOrCreateGreedyStrategy() => _greedyStrategy
        ??= new GreedyLayoutStrategy(items, space, columnLimit, metricsCache);

    /// <summary><b>BinarySearch Strategy インスタンスを取得または作成します（遅延初期化）</b></summary>
    /// <returns>BinarySearchLayoutStrategy インスタンス。</returns>
    private ILayoutStrategy GetOrCreateBinarySearchStrategy() => _binarySearchStrategy
        ??= new BinarySearchLayoutStrategy(items, space, columnLimit, CurrentBinarySearchOptions, metricsCache);

    /// <summary><b>Factory の遅延初期化キャッシュをクリアします</b></summary>
    public void ClearStrategyCache()
    {
        // 全 Strategy インスタンスを null に設定してリセットする
        _dpStrategy = null;
        _greedyStrategy = null;
        _binarySearchStrategy = null;
    }

    /// <summary><b>メトリクスキャッシュを直接クリアします</b></summary>
    public void ClearMetricsCache()
    {
        // 共有メトリクスキャッシュをクリアする
        metricsCache.Clear();
    }

}
