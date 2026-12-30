using EsUtil.Platform.Core.Imaging;
using System.Globalization;
using Microsoft.Extensions.Logging;

namespace EsUtil.Feature.Thumbnail.WinUI3.Logging;

/// <summary>サムネイル一覧（WinUI 3 版）が出力する LoggerMessage 定義（ソース生成ログ）。</summary>
/// <remarks>
/// <b>本アセンブリが単一所有する値</b>: 一覧へ渡された画像（<see cref="ThumbnailControl.SetImage"/>）・項目数・テーマと、<br/>
/// 文字の実寸を測るテキストエンジンを使えるかどうかはコントロール固有の概念であり、変化や失敗を知っているのは本層だけである（記録も同じ層が担う。 ログ規約 §6）。<br/>
/// 選択の変更はコア（<c>EsUtil.Feature.Thumbnail.Core</c> の <c>ThumbnailSelection</c>）が記録する（本層は重複して記録しない）。<br/>
/// 設定（<c>Options</c>）と外観（<c>Appearance</c>）の変更は提示層が記録する。<br/>
/// ログ基盤（ファイル出力・レベル制御）はホストアプリケーションが所有する（本クラスは定義のみ）。<br/>
/// 各メソッドは <see cref="ILogger"/> の拡張メソッド（<c>this ILogger</c> 第一引数）として定義し、呼び出し側では logger 引数を省略する。
/// </remarks>
internal static partial class ThumbnailLogMessage
{
    /// <summary>接頭辞の既定値（ホストが設定しない場合に使う）。</summary>
    internal const string DefaultPrefix = "[Thumbnail]";

    private static string ResolvePrefix(string? prefix)
        => string.IsNullOrWhiteSpace(prefix) ? DefaultPrefix : prefix;


    /// <summary>設定変更のログ（生成メソッド）。</summary>
    /// <remarks>LogLevel: Information<br/>出力書式: <c>[Thumbnail] 設定: {Name:l} {OldValue:l} → {NewValue:l}</c></remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="name">設定名。</param>
    /// <param name="oldValue">変更前の値（整形済み）。</param>
    /// <param name="newValue">変更後の値（整形済み）。</param>
    [LoggerMessage(LogLevel.Information, "{Prefix:l} 設定: {Name:l} {OldValue:l} → {NewValue:l}")]
    private static partial void LogSettingChangedCore(
        this ILogger logger, string prefix, string name, string oldValue, string newValue);

    /// <summary>高頻度の設定変更のログ（生成メソッド）。</summary>
    /// <remarks>LogLevel: Trace<br/>出力書式: <c>[Thumbnail] 設定: {Name:l} {OldValue:l} → {NewValue:l}</c></remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="name">設定名。</param>
    /// <param name="oldValue">変更前の値（整形済み）。</param>
    /// <param name="newValue">変更後の値（整形済み）。</param>
    [LoggerMessage(LogLevel.Trace, "{Prefix:l} 設定: {Name:l} {OldValue:l} → {NewValue:l}")]
    private static partial void LogSettingChangedTraceCore(
        this ILogger logger, string prefix, string name, string oldValue, string newValue);

    /// <summary>高頻度の設定変更のログ（整形済みの値を渡す）。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="name">設定名。</param>
    /// <param name="oldValue">変更前の値（整形済み）。</param>
    /// <param name="newValue">変更後の値（整形済み）。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogSettingChangedTrace(this ILogger logger, string name, string oldValue, string newValue, string? prefix = null)
        => logger.LogSettingChangedTraceCore(ResolvePrefix(prefix), name, oldValue, newValue);

    /// <summary>設定変更のログ（整形済みの値を渡す）。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="name">設定名。</param>
    /// <param name="oldValue">変更前の値（整形済み）。</param>
    /// <param name="newValue">変更後の値（整形済み）。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogSettingChanged(this ILogger logger, string name, string oldValue, string newValue, string? prefix = null)
        => logger.LogSettingChangedCore(ResolvePrefix(prefix), name, oldValue, newValue);

    /// <summary>画像の差し替えを記録する（同じインスタンスの再設定では出力しない）。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="name">設定名（項目の位置を含む名前）。</param>
    /// <param name="oldValue">変更前の画像（未設定は null）。</param>
    /// <param name="newValue">変更後の画像（未設定は null）。</param>
    /// <remarks>
    /// LogLevel: Trace（一覧の項目ごとに繰り返されるため。 規則の所有者は <c>.github/ログ規約.md</c> §2）。<br/>
    /// 「別のインスタンスに差し替わったか」の判断（参照の同一性）を本メソッドが単一所有する。<br/>
    /// 寸法はコアの画像（<see cref="EsReadOnlyBitmap"/>）が破棄済みでも取得できる（幾何は破棄で失われない）。
    /// </remarks>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogImageChanged(this ILogger logger, string name, EsReadOnlyBitmap? oldValue, EsReadOnlyBitmap? newValue, string? prefix = null)
    {
        if (ReferenceEquals(oldValue, newValue) || !logger.IsEnabled(LogLevel.Trace))
        {
            return;
        }

        logger.LogSettingChangedTrace(
            name,
            oldValue?.ToSizeText() ?? "null",
            newValue?.ToSizeText() ?? "null",
            prefix: prefix);
    }

    /// <summary>項目の活性化（ダブルクリック）を記録する。</summary>
    /// <remarks>LogLevel: Information<br/>出力書式: <c>[Thumbnail] 活性化: 添字={Index} タグ={Tag:l}</c></remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="index">活性化した項目の添字。</param>
    /// <param name="tag">項目のタグ（未設定は null）。</param>
    [LoggerMessage(LogLevel.Information, "{Prefix:l} 活性化: 添字={Index} タグ={Tag:l}")]
    private static partial void LogItemActivatedCore(this ILogger logger, string prefix, int index, string? tag);

    /// <summary>項目の活性化（ダブルクリック）を記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="index">活性化した項目の添字。</param>
    /// <param name="tag">項目のタグ（未設定は null）。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogItemActivated(this ILogger logger, int index, object? tag, string? prefix = null)
        => logger.LogItemActivatedCore(ResolvePrefix(prefix), index, tag?.ToString() ?? "null");

    /// <summary>項目数の変更を記録する（同数では出力しない）。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="oldValue">変更前の項目数。</param>
    /// <param name="newValue">変更後の項目数。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogItemCountChanged(this ILogger logger, int oldValue, int newValue, string? prefix = null)
    {
        if (oldValue == newValue)
        {
            return;
        }

        // 1 件ずつの追加は一覧の読み込みで件数分出力される（高頻度）ため Trace へ落とす。
        // 一括のクリアや差し替え（件数が減る・複数変わる）は低頻度のため Information にする
        var level = newValue == oldValue + 1 ? LogLevel.Trace : LogLevel.Information;
        if (!logger.IsEnabled(level))
        {
            return;
        }

        var name = "ItemCount";
        var oldText = oldValue.ToString(CultureInfo.InvariantCulture);
        var newText = newValue.ToString(CultureInfo.InvariantCulture);
        if (level == LogLevel.Trace)
        {
            logger.LogSettingChangedTrace(name, oldText, newText, prefix: prefix);
            return;
        }

        logger.LogSettingChanged(name, oldText, newText, prefix: prefix);
    }

    /// <summary>表示テーマの切り替えを記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Debug<br/>出力書式: <c>[Thumbnail] テーマが変わりました: 暗色={IsDark}</c></remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="isDark">切り替え後のテーマが暗色かどうか。</param>
    [LoggerMessage(LogLevel.Debug, "{Prefix:l} テーマが変わりました: 暗色={IsDark}")]
    private static partial void LogThemeChangedCore(this ILogger logger, string prefix, bool isDark);

    /// <summary>表示テーマの切り替えを記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="isDark">切り替え後のテーマが暗色かどうか。</param>
    /// <remarks>
    /// テーマはコントロールの設定ではなくフレームワークの状態である（<see cref="LogSettingChanged"/> では記録しない）。<br/>
    /// 明暗が変わると背景・ホバー・選択の色が変わるため、切り替わったことを残す。
    /// </remarks>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogThemeChanged(this ILogger logger, bool isDark, string? prefix = null)
        => logger.LogThemeChangedCore(ResolvePrefix(prefix), isDark);
    /// <summary>文字の実寸をテキストエンジンで測れず、近似値へ切り替えたことを記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Warning<br/>出力書式: <c>[Thumbnail] 文字の実寸を測れませんでした: 文字数=… 近似値を使います</c>（例外スタックトレース付き）</remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="exception">発生した例外。</param>
    /// <param name="length">測ろうとした文字数。</param>
    [LoggerMessage(LogLevel.Warning, "{Prefix:l} 文字の実寸を測れませんでした: 文字数={Length} 近似値を使います")]
    private static partial void LogMeasureFallbackCore(this ILogger logger, string prefix, Exception exception, int length);

    /// <summary>文字の実寸をテキストエンジンで測れず、近似値へ切り替えたことを記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="exception">発生した例外。</param>
    /// <param name="length">測ろうとした文字数。</param>
    /// <remarks>近似への切り替えは最初の 1 回だけ通知される（呼び出し側は通知されたときだけ記録する）。</remarks>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogMeasureFallback(this ILogger logger, Exception exception, int length, string? prefix = null)
        => logger.LogMeasureFallbackCore(ResolvePrefix(prefix), exception, length);
}
