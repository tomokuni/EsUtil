using static EsUtil.Feature.ColumnPacking.ColumnPacker;

namespace EsUtil.Feature.ColumnPacking;

/// <summary><b>ColumnPacker の状態参照とアルゴリズム指定を拡張メンバーで提供します</b></summary>
public static class ColumnPackerExtensions
{
    extension(ColumnPacker engine)
    {
        /// <summary><b>指定したアルゴリズムで 1 回だけレイアウトを計算します</b></summary>
        /// <param name="widthLimit">使用可能な幅の上限（正の値）</param>
        /// <param name="method">使用するアルゴリズム</param>
        /// <returns>(UsedWidth, MinHeight) タプル</returns>
        /// <exception cref="ArgumentException">widthLimit が無効な場合</exception>
        /// <exception cref="InvalidOperationException">出力値の検証に失敗した場合</exception>
        public (double UsedWidth, double MinHeight) Solve(double widthLimit, Method method)
        {
            // 呼び出し前のアルゴリズムを退避する（呼び出し後に元へ戻すため）
            var previousMethod = engine.CurrentMethod;

            try
            {
                engine.CurrentMethod = method;
                return engine.Solve(widthLimit);
            }
            finally
            {
                // 例外時も含めて、元のアルゴリズムへ戻す
                engine.CurrentMethod = previousMethod;
            }
        }

        /// <summary><b>登録されているアイテム数を取得します</b></summary>
        public int ItemCount => engine._items.Length;

        /// <summary><b>最後の Solve() 実行時の列数を取得します</b></summary>
        public int ColumnCount => engine.GetLastColumnSegments().Length;

        /// <summary><b>最後の BinarySearch 実行時の反復回数を取得します</b></summary>
        public int IterationCount => engine.GetBinarySearchIterationCount() ?? 0;
    }
}
