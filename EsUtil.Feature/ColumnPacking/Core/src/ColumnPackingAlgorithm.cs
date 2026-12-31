namespace EsUtil.Feature.ColumnPacking;

/// <summary>複数列の配置で使用する計算アルゴリズム。</summary>
public enum ColumnPackingAlgorithm
{
    /// <summary>動的計画法（最適解を保証）。</summary>
    DynamicProgramming,

    /// <summary>貪欲法（高速な近似解）。</summary>
    Greedy,

    /// <summary>二分探索（バランス型）。</summary>
    BinarySearch
}
