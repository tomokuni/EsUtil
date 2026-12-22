using EsUtil.Feature.ColumnPacking.Core.Internal;

namespace EsUtil.Feature.ColumnPacking;

public partial class ColumnPacker
{

    /// <summary><b>バイナリサーチアルゴリズムの動作制御オプション</b></summary>
    public readonly record struct BinarySearchOptions(
        double Epsilon = 1e-3,
        int MaxIterations = 100,
        double LowerBoundRatio = 0.95)
    {

        /// <summary><b>コンストラクタ（デフォルト値）</b></summary>
        public BinarySearchOptions() : this(1e-3, 100, 0.95) { }

        /// <summary><b>デフォルトのオプション値</b></summary>
        public static readonly BinarySearchOptions Default = new(1e-3, 100, 0.95);

        /// <summary><b>オプション設定の妥当性を検証します</b></summary>
        /// <exception cref="ArgumentOutOfRangeException">オプションが正の有限値でない場合</exception>
        public void Validate()
        {
            // オプション設定の妥当性
            if (!Helper.IsPositiveFinite(Epsilon))
                throw new ArgumentOutOfRangeException(nameof(Epsilon), Epsilon, "CurrentBinarySearchOptions.Epsilon must be positive.");
            if (!Helper.IsPositiveFinite(MaxIterations))
                throw new ArgumentOutOfRangeException(nameof(MaxIterations), MaxIterations, "CurrentBinarySearchOptions.MaxIterations must be positive.");
            if (!Helper.IsPositiveFinite(LowerBoundRatio))
                throw new ArgumentOutOfRangeException(nameof(LowerBoundRatio), LowerBoundRatio, "CurrentBinarySearchOptions.LowerBoundRatio must be positive.");
        }

    }

}
