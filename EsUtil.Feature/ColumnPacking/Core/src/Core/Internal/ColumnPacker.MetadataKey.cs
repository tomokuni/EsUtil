namespace EsUtil.Feature.ColumnPacking.Core.Internal;

internal partial class ColumnPacker
{

    /// <summary><b>戦略固有のメトリクスを指定するキー<br/></b></summary>
    public enum MetadataKey
    {
        /// <summary><b>使用したレイアウト戦略名</b></summary>
        StrategyName,

        /// <summary><b>BinarySearch の反復回数</b></summary>
        BinarySearchIterationCount
    }

}
