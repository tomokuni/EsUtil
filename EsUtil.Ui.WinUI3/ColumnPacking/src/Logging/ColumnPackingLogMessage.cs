using System.Globalization;
using EsUtil.Feature.ColumnPacking;
using EsUtil.Platform.Core.Logging;
using Microsoft.Extensions.Logging;

namespace EsUtil.Ui.WinUI3.ColumnPacking;

/// <summary>複数列の配置（WinUI 3 版）が出力する LoggerMessage 定義（ソース生成ログ）。</summary>
/// <remarks>
/// <b>本アセンブリが単一所有する値</b>: パネルのプロパティ（列の上限・行間・列間・配置の方法）と、<br/>
/// レイアウト結果（使用幅・最小の高さ・列数・列の区切り）はコントロール固有の概念であり、変化を知っているのは本層だけである<br/>
/// （記録も同じ層が担う。 <c>.github/ログ規約.md</c> §6）。<br/>
/// <b>頻度でレベルを分ける</b>: プロパティの変更（利用者が設定パネルで変える操作）は <c>Information</c>、<br/>
/// レイアウト結果の変化（設定・サイズの結果として変わる状態）は <c>Debug</c>、項目ごとの座標は <c>Trace</c> とする。<br/>
/// ログ基盤（出力先・レベルの制御）はホストが所有する（本クラスは定義のみ）。
/// </remarks>
internal static partial class ColumnPackingLogMessage
{
    /// <summary>接頭辞の既定値（ホストが設定しない場合に使う）。</summary>
    internal const string DefaultPrefix = "[ColumnPacking]";

    private static string ResolvePrefix(string? prefix)
        => string.IsNullOrWhiteSpace(prefix) ? DefaultPrefix : prefix;


    /// <summary>生成（初期設定）を記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Debug<br/>出力書式: <c>[ColumnPacking] コントロールを作成しました: ColumnLimit={ColumnLimit}, RowSpace={RowSpace:0.#}, ColumnSpace={ColumnSpace:0.#}, Algorithm={Algorithm:l}</c></remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="columnLimit">列の上限。</param>
    /// <param name="rowSpace">行間（DIP。 整形済み）。</param>
    /// <param name="columnSpace">列間（DIP。 整形済み）。</param>
    /// <param name="algorithm">配置のアルゴリズム。</param>
    [LoggerMessage(LogLevel.Debug, "{Prefix:l} コントロールを作成しました: ColumnLimit={ColumnLimit}, RowSpace={RowSpace:l}, ColumnSpace={ColumnSpace:l}, Algorithm={Algorithm:l}")]
    private static partial void LogControlCreatedCore(
        this ILogger logger, string prefix, int columnLimit, string rowSpace, string columnSpace, string algorithm);

    /// <summary>生成（初期設定）を記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="columnLimit">列の上限。</param>
    /// <param name="rowSpace">行間（DIP。 整形済み）。</param>
    /// <param name="columnSpace">列間（DIP。 整形済み）。</param>
    /// <param name="algorithm">配置のアルゴリズム。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogControlCreated(this ILogger logger, int columnLimit, double rowSpace, double columnSpace, string algorithm, string? prefix = null)
    {
        if (!logger.IsEnabled(LogLevel.Debug))
        {
            return;
        }

        logger.LogControlCreatedCore(ResolvePrefix(prefix), columnLimit, Format(rowSpace), Format(columnSpace), algorithm);
    }

    /// <summary>プロパティの変更を記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Information<br/>出力書式: <c>[ColumnPacking] 設定: {Name:l} {OldValue:l} → {NewValue:l}</c></remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="name">プロパティ名。</param>
    /// <param name="oldValue">変更前の値（整形済み）。</param>
    /// <param name="newValue">変更後の値（整形済み）。</param>
    [LoggerMessage(LogLevel.Information, "{Prefix:l} 設定: {Name:l} {OldValue:l} → {NewValue:l}")]
    private static partial void LogSettingChangedCore(
        this ILogger logger, string prefix, string name, string oldValue, string newValue);

    /// <summary>プロパティの変更を記録する（同値では出力しない）。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="name">プロパティ名。</param>
    /// <param name="oldValue">変更前の値（整形済み）。</param>
    /// <param name="newValue">変更後の値（整形済み）。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogSettingChanged(this ILogger logger, string name, string oldValue, string newValue, string? prefix = null)
    {
        if (string.Equals(oldValue, newValue, StringComparison.Ordinal))
        {
            return;
        }

        logger.LogSettingChangedCore(ResolvePrefix(prefix), name, oldValue, newValue);
    }

    /// <summary>プロパティの変更を記録する（同値では出力しない。 値の型は問わない）。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="name">プロパティ名。</param>
    /// <param name="oldValue">変更前の値。</param>
    /// <param name="newValue">変更後の値。</param>
    /// <remarks>
    /// <b>整形は本メソッドが行う</b>: 呼び出し側（UI）に整形と無効なレベルの判定を書かせない
    /// （規則は <c>.github/ログ規約.md</c> §5）。 同値の判定は値の <c>Equals</c> で行う。
    /// </remarks>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogSettingChanged(this ILogger logger, string name, object? oldValue, object? newValue, string? prefix = null)
    {
        if (Equals(oldValue, newValue) || !logger.IsEnabled(LogLevel.Information))
        {
            return;
        }

        logger.LogSettingChangedCore(ResolvePrefix(prefix), name, FormatSettingValue(oldValue), FormatSettingValue(newValue));
    }

    /// <summary>プロパティの値をログ用の文字列へ整形する。</summary>
    /// <param name="value">整形する値。</param>
    /// <returns>不変カルチャの文字列。</returns>
    private static string FormatSettingValue(object? value) => value switch
    {
        null => "null",
        double number => Format(number),
        IFormattable formattable => formattable.ToString(format: null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? "null",
    };

    /// <summary>レイアウト結果の変化を記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Debug<br/>出力書式: <c>[ColumnPacking] レイアウト: 使用幅={UsedWidth:0.#} 最小高={MinHeight:0.#} 列数={Columns} セグメント={Segments:l}</c></remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="usedWidth">使用幅（整形済み）。</param>
    /// <param name="minHeight">最小の高さ（整形済み）。</param>
    /// <param name="columns">列数。</param>
    /// <param name="segments">列の区切り。</param>
    [LoggerMessage(LogLevel.Debug, "{Prefix:l} レイアウト: 使用幅={UsedWidth:l} 最小高={MinHeight:l} 列数={Columns} セグメント={Segments:l}")]
    private static partial void LogLayoutChangedCore(
        this ILogger logger, string prefix, string usedWidth, string minHeight, int columns, string segments);

    /// <summary>レイアウト結果の変化を記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="usedWidth">使用幅（整形済み）。</param>
    /// <param name="minHeight">最小の高さ（整形済み）。</param>
    /// <param name="columns">列数。</param>
    /// <param name="segments">列の区切り。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogLayoutChanged(this ILogger logger, double usedWidth, double minHeight, int columns, string segments, string? prefix = null)
    {
        if (!logger.IsEnabled(LogLevel.Debug))
        {
            return;
        }

        logger.LogLayoutChangedCore(ResolvePrefix(prefix), Format(usedWidth), Format(minHeight), columns, LogText.ToPreview(segments));
    }

    /// <summary>項目ごとの配置を記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Trace<br/>出力書式: <c>[ColumnPacking] レイアウト項目: Y={Y:l}</c></remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="y">項目ごとの Y 座標（整形済み）。</param>
    [LoggerMessage(LogLevel.Trace, "{Prefix:l} レイアウト項目: Y={Y:l}")]
    private static partial void LogLayoutItemsCore(this ILogger logger, string prefix, string y);

    /// <summary>項目ごとの配置を記録する（整形は本メソッドが行う）。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="itemY">項目ごとの Y 座標。</param>
    /// <remarks>
    /// <b>整形（文字列化）は本メソッドが <c>IsEnabled</c> でゲートしてから行う</b>: 引数は呼び出し前に評価されるため、<br/>
    /// 呼び出し側で整形すると Trace が無効でも費用がかかる（呼び出し側に <c>IsEnabled</c> を書かない規則。 ログ規約 §5）。
    /// </remarks>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogLayoutItems(this ILogger logger, IReadOnlyList<double> itemY, string? prefix = null)
    {
        if (!logger.IsEnabled(LogLevel.Trace))
        {
            return;
        }

        logger.LogLayoutItemsCore(
            ResolvePrefix(prefix),
            LogText.ToPreview(string.Join(", ", itemY.Select(static value => Format(value)))));
    }


    /// <summary>数値をログ用の文字列（自然な小数表記）へ整形する。</summary>
    /// <param name="value">整形する値。</param>
    /// <returns>不変カルチャの文字列。</returns>
    internal static string Format(double value) => ColumnPackingLayoutResult.FormatValue(value);
}
