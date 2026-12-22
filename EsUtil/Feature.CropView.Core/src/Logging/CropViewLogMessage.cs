using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Common;
using Microsoft.Extensions.Logging;

namespace EsUtil.Feature.CropView.Logging;

/// <summary>CropView 複合コントロールのログ定義（接頭辞の単一所有）。</summary>
/// <remarks>
/// 内部手順（UI 層の公開操作の例外）は各 UI のログ定義が記録する（接頭辞だけを揃える）。<br/>
/// ログ基盤（ファイル出力・レベル制御）はホストアプリケーションが所有する（本クラスは定義のみ）。
/// </remarks>
internal static partial class CropViewLogMessage
{
    /// <summary>接頭辞の既定値（ホストが設定しない場合に使う）。</summary>
    internal const string DefaultPrefix = "[CropView]";

    /// <summary>適用する接頭辞（ホストが <c>LogPrefix</c> で設定する）。</summary>
    internal static string Prefix { get; set; } = DefaultPrefix;

    /// <summary>接頭辞を設定する（null または空白の場合は既定値へ戻す）。</summary>
    /// <param name="value">設定する接頭辞。</param>
    /// <remarks>空白の扱いを単一所有する（UI ごとに同じ三項演算を書くと規則がずれる）。</remarks>
    internal static void SetPrefix(string? value)
        => Prefix = string.IsNullOrWhiteSpace(value) ? DefaultPrefix : value;

    /// <summary>設定を記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Information<br/>出力書式: <c>[CropView] 設定: {Name:l} {OldValue:l} → {NewValue:l}</c></remarks>
    [LoggerMessage(LogLevel.Information, "{Prefix:l} 設定: {Name:l} {OldValue:l} → {NewValue:l}")]
    private static partial void LogSettingChangedCore(
        this ILogger logger, string prefix, string name, string oldValue, string newValue);

    /// <summary>設定を記録する。</summary>
    internal static void LogSettingChanged(
        this ILogger logger, string name, string oldValue, string newValue)
    {
        if (string.Equals(oldValue, newValue, StringComparison.Ordinal)
            || !logger.IsEnabled(LogLevel.Information))
        {
            return;
        }

        logger.LogSettingChangedCore(Prefix, name, oldValue, newValue);
    }

    /// <summary>表示する画像のサイズが変わったことを記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Information<br/>出力書式: <c>[CropView] 設定: Source {OldSize:l} → {NewSize:l}</c></remarks>
    [LoggerMessage(LogLevel.Information, "{Prefix:l} 設定: Source {OldSize:l} → {NewSize:l}")]
    private static partial void LogSourceChangedCore(
        this ILogger logger, string prefix, string oldSize, string newSize);

    /// <summary>表示する画像のサイズが変わったことを記録する。</summary>
    internal static void LogSourceChanged(this ILogger logger, EsSize oldSize, EsSize newSize)
    {
        if (oldSize == newSize || !logger.IsEnabled(LogLevel.Information))
        {
            return;
        }

        logger.LogSourceChangedCore(Prefix, FormatSize(oldSize), FormatSize(newSize));
    }

    private static string FormatSize(EsSize size)
        => size.Width <= 0 || size.Height <= 0
            ? "null"
            : $"{NumberText.Format(size.Width)}x{NumberText.Format(size.Height)}";
}