using EsUtil.Platform.Core.Common;
using EsUtil.Platform.Core.Logging;
using System.Globalization;
using Microsoft.Extensions.Logging;

namespace EsUtil.Feature.Thumbnail.Logging;

/// <summary>サムネイル一覧の LoggerMessage 定義（ソース生成ログ。 コアと提示層で共有する）。</summary>
/// <remarks>
/// <b>値を所有する層が記録する</b>: 選択はコア、計算に必要な設定（<see cref="ThumbnailOptions"/>）と外観（<see cref="ThumbnailAppearance"/>）は提示層が記録する<br/>
/// （UI 層に同値判定・差分検出を置かない。 [`.github/ログ規約.md`](../../../.github/ログ規約.md) §6）。<br/>
/// <b>出力の方針</b>: 設定と外観の変更（低頻度。 Information）と、提示層の生成（表示のたびに作られるため Debug）、<br/>
/// サムネイル画像の読み込みの失敗（回復して続行する障害。 Warning）。<br/>
/// 一覧の項目ごとに繰り返される画像の差し替えは UI 層が Trace で、テーマの変更は UI 層が Debug で記録する（<c>EsUtil.Feature.Thumbnail.*</c>）。
/// 毎フレーム呼ばれる解決メソッド（<see cref="ThumbnailPresenter.ResolveLayout"/> / <see cref="ThumbnailPresenter.ResolveDrawPlan"/>）は出力しない。<br/>
/// ログ基盤（ファイル出力・レベル制御）はホストアプリケーションが所有する（本クラスは定義のみ）。<br/>
/// 各メソッドは <see cref="ILogger"/> の拡張メソッド（<c>this ILogger</c> 第一引数）として定義し、呼び出し側では logger 引数を省略する。<br/>
/// <b>整形を伴う定義は、整形の前に <see cref="ILogger.IsEnabled"/> で有効かどうかを判定する</b>: 引数は呼び出し前に評価されるため、
/// 生成コードの判定では整形を省けない（規則は <c>.github/ログ規約.md</c> §5）。
/// </remarks>
internal static partial class ThumbnailLogMessage
{
    /// <summary>接頭辞の既定値（ホストが設定しない場合に使う）。</summary>
    internal const string DefaultPrefix = "[Thumbnail]";

    private static string ResolvePrefix(string? prefix)
        => string.IsNullOrWhiteSpace(prefix) ? DefaultPrefix : prefix;


    /// <summary>選択の変更を記録する（生成メソッド。 接頭辞は呼び出し側から受け取る）。</summary>
    /// <remarks>LogLevel: Debug<br/>出力書式: <c>[Thumbnail] 選択: {OldValue} → {NewValue}</c></remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="oldValue">変更前の添字（選択が無い場合は -1）。</param>
    /// <param name="newValue">変更後の添字（選択が無い場合は -1）。</param>
    [LoggerMessage(LogLevel.Debug, "{Prefix:l} 選択: {OldValue} → {NewValue}")]
    private static partial void LogSelectionChangedCore(this ILogger logger, string prefix, int oldValue, int newValue);

    /// <summary>選択の変更を記録する（同値の再設定では出力しない）。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="oldValue">変更前の添字（選択が無い場合は -1）。</param>
    /// <param name="newValue">変更後の添字（選択が無い場合は -1）。</param>
    /// <remarks>同値の判定は値を所有する側が行う（呼び出し側で前値を比較しない。 ログ規約 §6）。</remarks>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogSelectionChanged(this ILogger logger, int oldValue, int newValue, string? prefix = null)
    {
        if (oldValue == newValue)
        {
            return;
        }

        logger.LogSelectionChangedCore(ResolvePrefix(prefix), oldValue, newValue);
    }

    /// <summary>提示層の生成を記録する（生成メソッド）。</summary>
    /// <remarks>
    /// LogLevel: Debug<br/>出力書式:
    /// <c>[Thumbnail] 提示層を作成しました: 間隔=({RowSpace}, {ColumnSpace}) 影={ShowShadow} ホバー={ShowHoverBackground} 選択={ShowSelectionBackground}</c><br/>
    /// 一覧のページを開くたびに作られるため Debug で記録する（規則の所有者は <c>.github/ログ規約.md</c> §2・§6）。
    /// </remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="rowSpace">行間（整形済み）。</param>
    /// <param name="columnSpace">列間（整形済み）。</param>
    /// <param name="showShadow">影を描くかどうか。</param>
    /// <param name="showHoverBackground">ホバーの背景を描くかどうか。</param>
    /// <param name="showSelectionBackground">選択の背景を描くかどうか。</param>
    [LoggerMessage(
        LogLevel.Debug,
        "{Prefix:l} 提示層を作成しました: 間隔=({RowSpace:l}, {ColumnSpace:l}) 影={ShowShadow} ホバー={ShowHoverBackground} 選択={ShowSelectionBackground}")]
    private static partial void LogPresenterCreatedCore(
        this ILogger logger,
        string prefix,
        string rowSpace,
        string columnSpace,
        bool showShadow,
        bool showHoverBackground,
        bool showSelectionBackground);

    /// <summary>提示層の生成を記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="options">生成時の設定。</param>
    /// <param name="appearance">生成時の外観。</param>
    /// <remarks>生成時点では出力先が未設定のため、ロガーが設定された時点で 1 度だけ記録する。</remarks>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogPresenterCreated(
        this ILogger logger, ThumbnailOptions options, ThumbnailAppearance appearance, string? prefix = null)
    {
        if (!logger.IsEnabled(LogLevel.Debug))
        {
            return;
        }

        logger.LogPresenterCreatedCore(
            ResolvePrefix(prefix),
            NumberText.Format(options.RowSpace),
            NumberText.Format(options.ColumnSpace),
            appearance.ShowShadow,
            appearance.ShowHoverBackground,
            appearance.ShowSelectionBackground);
    }

    /// <summary>出力先（ロガー）の設定を記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Debug<br/>出力書式: <c>[Thumbnail] ロガーを接続しました: 接頭辞={AttachedPrefix}</c></remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="attachedPrefix">接続時点の接頭辞（整形済み）。</param>
    [LoggerMessage(LogLevel.Debug, "{Prefix:l} ロガーを接続しました: 接頭辞={AttachedPrefix:l}")]
    private static partial void LogLoggerAttachedCore(
        this ILogger logger, string prefix, string attachedPrefix);

    /// <summary>出力先（ロガー）の設定を記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <remarks>ロガーの設定を開始した契機を残す（以降の変更ログがどの時点から有効かを追えるようにする）。</remarks>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogLoggerAttached(this ILogger logger, string? prefix = null)
        => logger.LogLoggerAttachedCore(ResolvePrefix(prefix), ResolvePrefix(prefix));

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

    /// <summary>設定変更のログ（整形済みの値を渡す）。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="name">設定名。</param>
    /// <param name="oldValue">変更前の値（整形済み）。</param>
    /// <param name="newValue">変更後の値（整形済み）。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogSettingChanged(this ILogger logger, string name, string oldValue, string newValue, string? prefix = null)
        => logger.LogSettingChangedCore(ResolvePrefix(prefix), name, oldValue, newValue);

    /// <summary>整数設定値の変更ログ（同値の再設定では出力しない）。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="name">設定名。</param>
    /// <param name="oldValue">変更前の値。</param>
    /// <param name="newValue">変更後の値。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogSettingChanged(this ILogger logger, string name, int oldValue, int newValue, string? prefix = null)
        => logger.LogSettingChangedIfChanged(name, oldValue, newValue, prefix);

    /// <summary>実数設定値の変更ログ（同値の再設定では出力しない）。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="name">設定名。</param>
    /// <param name="oldValue">変更前の値。</param>
    /// <param name="newValue">変更後の値。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogSettingChanged(this ILogger logger, string name, double oldValue, double newValue, string? prefix = null)
        => logger.LogSettingChangedIfChanged(name, oldValue, newValue, prefix);

    /// <summary>真偽設定値の変更ログ（同値の再設定では出力しない）。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="name">設定名。</param>
    /// <param name="oldValue">変更前の値。</param>
    /// <param name="newValue">変更後の値。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogSettingChanged(this ILogger logger, string name, bool oldValue, bool newValue, string? prefix = null)
    {
        if (oldValue == newValue || !logger.IsEnabled(LogLevel.Information))
        {
            return;
        }

        logger.LogSettingChanged(name, oldValue.ToString(), newValue.ToString(), prefix: prefix);
    }

    /// <summary>色設定値（<c>0xAARRGGBB</c>）の変更ログ（同値の再設定では出力しない）。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="name">設定名。</param>
    /// <param name="oldValue">変更前の色。</param>
    /// <param name="newValue">変更後の色。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogSettingChanged(this ILogger logger, string name, uint oldValue, uint newValue, string? prefix = null)
    {
        if (oldValue == newValue || !logger.IsEnabled(LogLevel.Information))
        {
            return;
        }

        logger.LogSettingChanged(name, FormatColor(oldValue), FormatColor(newValue), prefix: prefix);
    }

    /// <summary>設定（<see cref="ThumbnailOptions"/>）の変更ログ（変化した項目だけを出力する）。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="oldValue">変更前の設定。</param>
    /// <param name="newValue">変更後の設定。</param>
    /// <remarks>
    /// 設定を 1 つの値へ統合しているため、変更された項目の判定（差分検出）を本メソッドが単一所有する<br/>
    /// （ホストは前後の値を渡さず、値を保持する提示層が変化を知るだけでよい）。
    /// </remarks>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogOptionsChanged(this ILogger logger, ThumbnailOptions oldValue, ThumbnailOptions newValue, string? prefix = null)
    {
        ArgumentNullException.ThrowIfNull(oldValue);
        ArgumentNullException.ThrowIfNull(newValue);

        logger.LogSettingChanged(nameof(ThumbnailOptions.RowSpace), oldValue.RowSpace, newValue.RowSpace, prefix: prefix);
        logger.LogSettingChanged(nameof(ThumbnailOptions.ColumnSpace), oldValue.ColumnSpace, newValue.ColumnSpace, prefix: prefix);
        logger.LogSettingChanged(
            nameof(ThumbnailOptions.LabelHorizontalPadding), oldValue.LabelHorizontalPadding, newValue.LabelHorizontalPadding, prefix: prefix);
        logger.LogSettingChanged(nameof(ThumbnailOptions.ContentPadding), oldValue.ContentPadding, newValue.ContentPadding, prefix: prefix);
        logger.LogSettingChanged(
            nameof(ThumbnailOptions.MinimumImageWidth), oldValue.MinimumImageWidth, newValue.MinimumImageWidth, prefix: prefix);
        logger.LogSettingChanged(
            nameof(ThumbnailOptions.MaximumColumns), oldValue.MaximumColumns, newValue.MaximumColumns, prefix: prefix);
    }

    /// <summary>外観（<see cref="ThumbnailAppearance"/>）の変更ログ（変化した項目だけを出力する）。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="oldValue">変更前の外観。</param>
    /// <param name="newValue">変更後の外観。</param>
    /// <remarks>外観を 1 つの値へ統合しているため、変更された項目の判定（差分検出）を本メソッドが単一所有する。</remarks>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogAppearanceChanged(this ILogger logger, ThumbnailAppearance oldValue, ThumbnailAppearance newValue, string? prefix = null)
    {
        ArgumentNullException.ThrowIfNull(oldValue);
        ArgumentNullException.ThrowIfNull(newValue);

        logger.LogSettingChanged(nameof(ThumbnailAppearance.LabelFontSize), oldValue.LabelFontSize, newValue.LabelFontSize, prefix: prefix);
        logger.LogSettingChanged(
            nameof(ThumbnailAppearance.LabelVerticalPadding), oldValue.LabelVerticalPadding, newValue.LabelVerticalPadding, prefix: prefix);
        logger.LogSettingChanged(
            nameof(ThumbnailAppearance.IsSelectedLabelBold), oldValue.IsSelectedLabelBold, newValue.IsSelectedLabelBold, prefix: prefix);
        logger.LogSettingChanged(
            nameof(ThumbnailAppearance.HoverHighlightOpacity),
            oldValue.HoverHighlightOpacity,
            newValue.HoverHighlightOpacity,
            prefix: prefix);
        logger.LogSettingChanged(
            nameof(ThumbnailAppearance.SelectionHighlightOpacity),
            oldValue.SelectionHighlightOpacity,
            newValue.SelectionHighlightOpacity,
            prefix: prefix);
        logger.LogSettingChanged(
            nameof(ThumbnailAppearance.HighlightedLabelArgb), oldValue.HighlightedLabelArgb, newValue.HighlightedLabelArgb, prefix: prefix);
        logger.LogSettingChanged(
            nameof(ThumbnailAppearance.ShowHoverBackground), oldValue.ShowHoverBackground, newValue.ShowHoverBackground, prefix: prefix);
        logger.LogSettingChanged(
            nameof(ThumbnailAppearance.ShowSelectionBackground),
            oldValue.ShowSelectionBackground,
            newValue.ShowSelectionBackground,
            prefix: prefix);
        if (logger.IsEnabled(LogLevel.Information))
        {
            var oldShadow = Describe(oldValue.Shadow);
            var newShadow = Describe(newValue.Shadow);
            if (!string.Equals(oldShadow, newShadow, StringComparison.Ordinal))
            {
                logger.LogSettingChanged(nameof(ThumbnailAppearance.Shadow), oldShadow, newShadow, prefix: prefix);
            }
        }
    }

    /// <summary>サムネイルの読み込みに失敗したことを記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Warning<br/>出力書式: <c>[Thumbnail] サムネイルを読み込めませんでした: {Path:l}</c></remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="exception">捕捉した例外。</param>
    /// <param name="path">読み込もうとしたパス。</param>
    [LoggerMessage(LogLevel.Warning, "{Prefix:l} サムネイルを読み込めませんでした: {Path:l}")]
    private static partial void LogLoadFailedCore(this ILogger logger, string prefix, Exception exception, string path);

    /// <summary>サムネイルの読み込みに失敗したことを記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="exception">捕捉した例外。</param>
    /// <param name="path">読み込もうとしたパス。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogLoadFailed(this ILogger logger, Exception exception, string path, string? prefix = null)
    {
        if (!logger.IsEnabled(LogLevel.Warning))
        {
            return;
        }

        logger.LogLoadFailedCore(ResolvePrefix(prefix), exception, LogText.ToPreview(path));
    }

    /// <summary>数値設定値の変更ログ（同値の再設定では出力しない）の本体。</summary>
    /// <typeparam name="T">数値の型（整数・実数）。</typeparam>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="name">設定名。</param>
    /// <param name="oldValue">変更前の値。</param>
    /// <param name="newValue">変更後の値。</param>
    /// <remarks>
    /// 「同値なら出力しない」判定と、カルチャに依存しない数値の文字列化を単一所有する<br/>
    /// （整数版・実数版が同じ規則を別々に持つと、片方だけ非カルチャ非依存のまま残る）。
    /// </remarks>
    /// <param name="prefix">ログの接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    private static void LogSettingChangedIfChanged<T>(this ILogger logger, string name, T oldValue, T newValue, string? prefix)
        where T : struct, IEquatable<T>, IFormattable
    {
        if (oldValue.Equals(newValue) || !logger.IsEnabled(LogLevel.Information))
        {
            return;
        }

        logger.LogSettingChanged(
            name,
            NumberText.Format(oldValue),
            NumberText.Format(newValue),
            prefix: prefix);
    }

    /// <summary>色（<c>0xAARRGGBB</c>）をログ用の文字列へ整形する。</summary>
    /// <param name="value">色。</param>
    /// <returns><c>0xAARRGGBB</c> 形式の文字列。</returns>
    private static string FormatColor(uint value) => "0x" + value.ToString("X8", CultureInfo.InvariantCulture);

    /// <summary>影の計画をログ用の文字列へ整形する。</summary>
    /// <param name="value">影の計画（null は「影なし」）。</param>
    /// <returns>実装の型名。 null は <c>null</c>。</returns>
    private static string Describe(IThumbnailShadowPlan? value) => value is null ? "null" : value.GetType().Name;
}
