using EsUtil.Feature.ColumnPacking.Core.Internal;

namespace EsUtil.Feature.ColumnPacking;

/// <summary><b>垂直マルチカラムレイアウト最適化クラス</b></summary>
public partial class ColumnPacker
{

    /// <summary><b>フィールド変数：Strategy Factory（遅延初期化）</b></summary>
    internal LayoutStrategyFactory? _strategyFactory;

    /// <summary><b>Strategy Factory を遅延初期化して返却します</b></summary>
    internal LayoutStrategyFactory StrategyFactory =>
        _strategyFactory ??= new LayoutStrategyFactory(
            _items, _space, _columnLimit, _metricsCache);

    /// <summary><b>抽象メソッド：具体的なレイアウト計算ロジックを実装します</b></summary>
    /// <param name="widthLimit">幅の制限値</param>
    /// <returns>計算されたレイアウト結果</returns>
    /// <exception cref="NotImplementedException">実装されていない場合</exception>
    internal StrategyResult SolveCore(double widthLimit)
    {
        // Strategy を取得して Solve を呼び出す
        var strategy = StrategyFactory.GetStrategy();
        return strategy.Solve(widthLimit);
    }


    /// <summary><b>BinarySearch 用のオプションを取得または設定します</b></summary>
    public BinarySearchOptions CurrentBinarySearchOptions
    {
        get => StrategyFactory.CurrentBinarySearchOptions;
        set => StrategyFactory.CurrentBinarySearchOptions = value;
    }

    /// <summary><b>使用するレイアウト計算アルゴリズムを取得または設定します</b></summary>
    public Method CurrentMethod
    {
        get => StrategyFactory.CurrentMethod;
        set => StrategyFactory.CurrentMethod = value;
    }


    /// <summary><b>現在アクティブな戦略の名前を取得します</b></summary>
    /// <remarks>
    /// このメソッドを使用して、現在使用中の戦略を特定します。<br/>
    /// 特に、複数の戦略が利用可能または実行時に設定可能な場合に有効です。<br/>
    /// </remarks>
    /// <returns>現在の戦略の型名を含む文字列。値は、戦略の実装で定義された名称になります。</returns>
    internal string GetCurrentStrategyName()
    {
        var strategy = StrategyFactory.GetStrategy();
        return strategy.GetType().Name;
    }


    /// <summary><b>最後の BinarySearch Solve() 実行時の反復回数を取得します</b></summary>
    /// <returns>最後の BinarySearch 実行時の反復回数</returns>
    internal int? GetBinarySearchIterationCount()
    {
        // C# 14 の null 条件付き代入：_strategyFactory が null の場合、代入自体が実行されない
        _strategyFactory?.CurrentMethod = Method.BinarySearch;

        // null 条件付きアクセス：_strategyFactory が null の場合は null が返却される
        return _strategyFactory?.GetStrategy()
            .GetMetadata<int>(MetadataKey.BinarySearchIterationCount);
    }
}
