namespace EsUtil.Feature.ColumnPacking.Core.Internal;

/// <summary>垂直方向の複数列レイアウトを計算する。</summary>
internal partial class ColumnPacker
{
    internal LayoutStrategyFactory? _strategyFactory;

    /// <summary>Strategy Factory を取得します。</summary>
    internal LayoutStrategyFactory StrategyFactory =>
        _strategyFactory ??= new LayoutStrategyFactory(
            _items, _space, _columnLimit, _metricsCache);

    /// <summary>現在のレイアウト戦略へ計算を委譲する。</summary>
    /// <param name="widthLimit">幅の制限値</param>
    /// <returns>計算されたレイアウト結果</returns>
    internal StrategyResult SolveCore(double widthLimit)
    {
        // Strategy を取得して Solve を呼び出す
        var strategy = StrategyFactory.GetStrategy();
        return strategy.Solve(widthLimit);
    }


    /// <summary>BinarySearch 用のオプションを取得または設定します。</summary>
    public BinarySearchOptions CurrentBinarySearchOptions
    {
        get => StrategyFactory.CurrentBinarySearchOptions;
        set => StrategyFactory.CurrentBinarySearchOptions = value;
    }

    /// <summary>使用するレイアウト計算アルゴリズムを取得または設定します。</summary>
    public ColumnPackingAlgorithm CurrentMethod
    {
        get => StrategyFactory.CurrentMethod;
        set => StrategyFactory.CurrentMethod = value;
    }


    /// <summary>現在使用中の戦略の型名を取得します。</summary>
    /// <returns>現在の戦略の型名を含む文字列。値は、戦略の実装で定義された名称になります。</returns>
    internal string GetCurrentStrategyName()
    {
        var strategy = StrategyFactory.GetStrategy();
        return strategy.GetType().Name;
    }


    /// <summary>最後の BinarySearch 実行時の反復回数を取得します。</summary>
    /// <returns>最後の BinarySearch 実行時の反復回数</returns>
    internal int? GetBinarySearchIterationCount()
    {
        // C# 14 の null 条件付き代入：_strategyFactory が null の場合、代入自体が実行されない
        _strategyFactory?.CurrentMethod = ColumnPackingAlgorithm.BinarySearch;

        // null 条件付きアクセス：_strategyFactory が null の場合は null が返却される
        return _strategyFactory?.GetStrategy()
            .GetMetadata<int>(MetadataKey.BinarySearchIterationCount);
    }
}
