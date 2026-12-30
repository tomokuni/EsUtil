using Microsoft.Extensions.Logging;

namespace EsUtil.Feature.ColorSelector.AvaloniaUI.Logging;

/// <summary>ColorSelectorControl の LoggerMessage 定義（ソース生成ログ）。</summary>
/// <remarks>
/// 色選択・Flyout 開閉・入力イベント・設定変更をログ出力する。<br/>
/// ログ基盤はホストアプリケーションが所有する（本クラスは定義のみ）。
/// </remarks>
internal static partial class ColorSelectorLogMessage
{
    /// <summary>接頭辞の既定値（ホストが設定しない場合に使う）。</summary>
    internal const string DefaultPrefix = "[ColorSelector]";

    private static string ResolvePrefix(string? prefix)
        => string.IsNullOrWhiteSpace(prefix) ? DefaultPrefix : prefix;


    /// <summary>一覧（▼）を開いたログ。</summary>
    /// <remarks>
    /// LogLevel: Debug <br/>
    /// 出力書式: <c>[ColorSelector] 一覧を開きました: 色={Color:l}</c><br/>
    /// 一覧とピッカーは別の操作であるため、開いたことを別のメッセージで残す（他 UI と書式を揃える）。
    /// </remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="color">現在の選択色。</param>
    [LoggerMessage(LogLevel.Debug, "{Prefix:l} 一覧を開きました: 色={Color:l}")]
    private static partial void LogOpenListCore(this ILogger logger, string prefix, string color);

    /// <summary>一覧を開いたことを記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="color">現在の選択色。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogOpenList(this ILogger logger, string color, string? prefix = null)
        => logger.LogOpenListCore(ResolvePrefix(prefix), color);

    /// <summary>設定値の変更のログ（変更前後）。</summary>
    /// <remarks>
    /// LogLevel: Information <br/>
    /// 出力書式: <c>[ColorSelector] 設定: {Name} {OldValue} → {NewValue}</c>
    /// </remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="name">設定の名前（<c>nameof</c> で渡す）。</param>
    /// <param name="oldValue">変更前の値。</param>
    /// <param name="newValue">変更後の値。</param>
    [LoggerMessage(LogLevel.Information, "{Prefix:l} 設定: {Name:l} {OldValue:l} → {NewValue:l}")]
    private static partial void LogSettingChangedCore(this ILogger logger, string prefix, string name, string oldValue, string newValue);

    /// <summary>設定値が変わったことを記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="name">設定の名前（<c>nameof</c> で渡す）。</param>
    /// <param name="oldValue">変更前の値。 null は <c>null</c> と記録する。</param>
    /// <param name="newValue">変更後の値。 null は <c>null</c> と記録する。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogSettingChanged(this ILogger logger, string name, string? oldValue, string? newValue, string? prefix = null)
        => logger.LogSettingChangedCore(ResolvePrefix(prefix), name, oldValue ?? "null", newValue ?? "null");

    /// <summary>カラーピッカー Flyout を開くボタンのクリックログ。</summary>
    /// <remarks>
    /// LogLevel: Debug <br/>
    /// 出力書式: <c>[ColorSelector] 色の選択を開きました: 色={Color:l}</c><br/>
    /// 一覧とピッカーは別の操作であるため、開いたことを別のメッセージで残す（他 UI と書式を揃える）。
    /// </remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="color">現在の選択色。</param>
    [LoggerMessage(LogLevel.Debug, "{Prefix:l} 色の選択を開きました: 色={Color:l}")]
    private static partial void LogOpenPickerCore(this ILogger logger, string prefix, string color);

    /// <summary>カラーピッカーを開いたことを記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="color">現在の選択色。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogOpenPicker(this ILogger logger, string color, string? prefix = null)
        => logger.LogOpenPickerCore(ResolvePrefix(prefix), color);

    /// <summary>フォーカス喪失時のログ（無効色の復帰等）。</summary>
    /// <remarks>
    /// LogLevel: Trace <br/>
    /// 出力書式: <c>[ColorSelector] フォーカスを失いました: 色={Color:l} 有効={Valid}</c>
    /// </remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="color">現在の色。</param>
    /// <param name="valid">色が有効かどうか。</param>
    [LoggerMessage(LogLevel.Trace, "{Prefix:l} フォーカスを失いました: 色={Color:l} 有効={Valid}")]
    private static partial void LogLostFocusCore(this ILogger logger, string prefix, string color, bool valid);

    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    /// <param name="logger">ロガー。</param>
    /// <param name="color">パラメーター。</param>
    /// <param name="valid">パラメーター。</param>
    internal static void LogLostFocus(this ILogger logger, string color, bool valid, string? prefix = null)
        => logger.LogLostFocusCore(ResolvePrefix(prefix), color, valid);
}
