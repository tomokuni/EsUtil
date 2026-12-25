using static EsUtil.Feature.ColumnPacking.Core.Internal.ColumnPacker;

namespace EsUtil.Feature.ColumnPacking.Core.Internal;

/// <summary><b>レイアウト計算戦略の共通インターフェース</b></summary>
internal interface ILayoutStrategy
{
    /// <summary><b>指定の条件でレイアウトを計算します</b></summary>
    /// <param name="widthLimit">使用可能な幅の上限</param>
    /// <returns>計算されたレイアウト結果</returns>
    public StrategyResult Solve(double widthLimit);

    /// <summary><b>戦略固有のメトリクス情報を取得します（型安全、値型のみ）</b></summary>
    /// <typeparam name="T">取得するメタデータの型（struct のみ）</typeparam>
    /// <param name="key">メトリクスキー</param>
    /// <returns>メタデータ値、または null</returns>
    T? GetMetadata<T>(MetadataKey key) where T : IEquatable<T>;

}
