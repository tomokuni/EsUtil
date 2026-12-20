using System.Globalization;

namespace EsUtil.Feature.ColumnPacking.Core.Layout;

/// <summary>複数列の配置の計算結果（使用幅・最小の高さ・列数・列の区切り・項目の座標）。</summary>
/// <param name="UsedWidth">レイアウトが使った幅（DIP）。</param>
/// <param name="MinHeight">レイアウトに必要な最小の高さ（DIP）。</param>
/// <param name="ColumnCount">列の数。</param>
/// <param name="SegmentsText">列の区切り（各列の末尾の項目の添字を <c>[a,b,c]</c> の形にしたもの）。</param>
/// <param name="ItemY">項目ごとの Y 座標（DIP。 ログの <c>Trace</c> で使う）。</param>
/// <param name="ItemLayouts">項目ごとの矩形（配置の座標。 パネルの左上を原点とする DIP）。</param>
/// <param name="HasChanged">直前に計算した結果から変わったかどうか。</param>
public readonly record struct ColumnPackingLayoutResult(
    double UsedWidth,
    double MinHeight,
    int ColumnCount,
    string SegmentsText,
    IReadOnlyList<double> ItemY,
    IReadOnlyList<(double X, double Y, double Width, double Height)> ItemLayouts,
    bool HasChanged)
{
    /// <summary>数値をログ用の文字列（自然な小数表記）へ整形する。</summary>
    /// <param name="value">整形する値。</param>
    /// <returns>不変カルチャの文字列。</returns>
    /// <remarks>
    /// <b>丸めた値で結果の変化を判定する</b>: レイアウトの再計算で同じ結果が繰り返し届くため、値の書式を
    /// 判定とログの両方で同じ規則にする（<c>0.#</c>）。
    /// </remarks>
    public static string FormatValue(double value) => value.ToString("0.#", CultureInfo.InvariantCulture);
}
