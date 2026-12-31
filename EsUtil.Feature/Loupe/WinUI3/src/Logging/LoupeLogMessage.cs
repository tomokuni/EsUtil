using EsUtil.Platform.Core.Common;
using EsUtil.Platform.Core.Imaging;
using Microsoft.Extensions.Logging;

namespace EsUtil.Feature.Loupe.WinUI3.Logging;

/// <summary>ルーペ（WinUI 3 版）が出力する LoggerMessage 定義（ソース生成ログ）。</summary>
/// <remarks>
/// <b>本プロジェクトが単一所有する理由</b>: 拡大元画像（<see cref="LoupeControl.Source"/>）はコントロール固有の概念である<br/>
/// （コアのファサード <c>LoupeCore</c> は画像を保持せず、描画のたびに引数で受け取る）。<br/>
/// したがって「画像が差し替わった」こと、テキストエンジンを使えず文字計測を近似へ切り替えたこと（<c>LogMeasureFallback</c>）、描画の例外（<c>LogUpdateError</c>）を知っているのは画像を所有する UI 層だけであり、記録も同じ層が担う。<br/>
/// 他の UI 版は別アセンブリのため定義を共有できない（接頭辞だけを揃える）。<br/>
/// ログ基盤（ファイル出力・レベル制御）はホストアプリケーションが所有する（本クラスは定義のみ）。<br/>
/// 各メソッドは <see cref="ILogger"/> の拡張メソッド（<c>this ILogger</c> 第一引数）として定義し、呼び出し側では logger 引数を省略する。
/// </remarks>
internal static partial class LoupeLogMessage
{
    /// <summary>接頭辞の既定値（ホストが設定しない場合に使う）。</summary>
    internal const string DefaultPrefix = "[Loupe]";

    private static string ResolvePrefix(string? prefix)
        => string.IsNullOrWhiteSpace(prefix) ? DefaultPrefix : prefix;


    /// <summary>公開ファサードの操作で例外が発生したことを記録する（生成メソッド）。</summary>
    /// <remarks>
    /// LogLevel: Error<br/>
    /// 出力書式: <c>[Loupe] {Operation:l} で例外が発生</c>（例外スタックトレース付き）<br/>
    /// 接頭辞は既定値が <c>[Loupe]</c> であり、<c>ResolvePrefix(prefix)</c> で設定できる。<br/>
    /// </remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="exception">発生した例外。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="operation">操作名（<c>nameof(操作)</c>）。</param>
    [LoggerMessage(LogLevel.Error, "{Prefix:l} {Operation:l} で例外が発生")]
    private static partial void LogOperationErrorCore(this ILogger logger, string prefix, Exception exception, string operation);

    /// <summary>公開ファサードの操作で例外が発生したことを記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="exception">発生した例外。</param>
    /// <param name="operation">操作名（<c>nameof(操作)</c>）。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogOperationError(this ILogger logger, Exception exception, string operation, string? prefix = null)
        => logger.LogOperationErrorCore(ResolvePrefix(prefix), exception, operation);

    /// <summary>表示の寸法（割り当て・面・倍率）を記録する。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="displayWidth">割り当てられた幅（DIP。 整形済み）。</param>
    /// <param name="displayHeight">割り当てられた高さ（DIP。 整形済み）。</param>
    /// <param name="pixelSize">描画に使う一辺（物理ピクセル）。</param>
    /// <param name="scaling">表示 DIP → 物理ピクセルの倍率（整形済み）。</param>
    /// <remarks>
    /// LogLevel: Trace<br/>
    /// 出力書式: <c>[Loupe] ジオメトリ: 表示={DisplayWidth}x{DisplayHeight} (DIP) / 画素={PixelSize} / 倍率={Scaling}</c><br/>
    /// 接頭辞は既定値が <c>[Loupe]</c> であり、<c>ResolvePrefix(prefix)</c> で設定できる。<br/>
    /// <b>割り当て（DIP）と面（物理ピクセル）の対応を 1 行で残す</b>ため、DPI の解釈がずれたときに<br/>
    /// ログだけで原因を特定できる。
    /// </remarks>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    public static void LogGeometry(this ILogger logger, double displayWidth, double displayHeight, int pixelSize, double scaling, string? prefix = null)
    {
        if (!logger.IsEnabled(LogLevel.Trace))
        {
            return;
        }

        logger.LogGeometryCore(
            ResolvePrefix(prefix),
            NumberText.Format(displayWidth),
            NumberText.Format(displayHeight),
            pixelSize,
            NumberText.Format(scaling));
    }

    /// <summary>表示の寸法を記録する（生成メソッド）。</summary>
    /// <remarks>
    /// LogLevel: Trace<br/>
    /// 出力書式: <c>[Loupe] ジオメトリ: 表示={DisplayWidth}x{DisplayHeight} (DIP) / 画素={PixelSize} / 倍率={Scaling}</c><br/>
    /// </remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="displayWidth">割り当てられた幅（DIP。 整形済み）。</param>
    /// <param name="displayHeight">割り当てられた高さ（DIP。 整形済み）。</param>
    /// <param name="pixelSize">描画に使う一辺（物理ピクセル）。</param>
    /// <param name="scaling">表示 DIP → 物理ピクセルの倍率（整形済み）。</param>
    [LoggerMessage(LogLevel.Trace, "{Prefix:l} ジオメトリ: 表示={DisplayWidth:l}x{DisplayHeight:l} (DIP) / 画素={PixelSize} / 倍率={Scaling:l}")]
    private static partial void LogGeometryCore(this ILogger logger, string prefix, string displayWidth, string displayHeight, int pixelSize, string scaling);

    /// <summary>拡大元画像の変更ログ（同値の再設定では出力しない）。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="oldValue">変更前の拡大元画像（未設定は null）。</param>
    /// <param name="newValue">変更後の拡大元画像（未設定は null）。</param>
    /// <remarks>
    /// LogLevel: Information<br/>
    /// 出力書式: <c>[Loupe] 設定: Source {OldValue} → {NewValue}</c><br/>
    /// 接頭辞は既定値が <c>[Loupe]</c> であり、<c>ResolvePrefix(prefix)</c> で設定できる。<br/>
    /// 「別のインスタンスに差し替わったか」の判断（参照の同一性）を本メソッドが単一所有する<br/>
    /// （寸法が同じ別画像への差し替えは変更として記録する）。<br/>
    /// 寸法の書式は読み取りの面（<see cref="EsReadOnlyBitmap.ToSizeText"/>）が単一所有し、<br/>
    /// <b>未設定（null）の表記は記録する側が決める</b>（面は null を受け取れない）。
    /// </remarks>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    public static void LogSourceChanged(this ILogger logger, EsReadOnlyBitmap? oldValue, EsReadOnlyBitmap? newValue, string? prefix = null)
    {
        if (ReferenceEquals(oldValue, newValue))
        {
            return;
        }

        if (!logger.IsEnabled(LogLevel.Information))
        {
            return;
        }

        logger.LogSettingChanged(
            "Source",
            oldValue?.ToSizeText() ?? "null",
            newValue?.ToSizeText() ?? "null",
            prefix: prefix);
    }

    /// <summary>設定変更のログ（生成メソッド）。</summary>
    /// <remarks>
    /// LogLevel: Information<br/>
    /// 出力書式: <c>[Loupe] 設定: {Name:l} {OldValue:l} → {NewValue:l}</c><br/>
    /// 接頭辞は既定値が <c>[Loupe]</c> であり、<c>ResolvePrefix(prefix)</c> で設定できる。<br/>
    /// </remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="name">設定名。</param>
    /// <param name="oldValue">変更前の値（整形済み）。</param>
    /// <param name="newValue">変更後の値（整形済み）。</param>
    [LoggerMessage(LogLevel.Information, "{Prefix:l} 設定: {Name:l} {OldValue:l} → {NewValue:l}")]
    private static partial void LogSettingChangedCore(this ILogger logger, string prefix, string name, string oldValue, string newValue);

    /// <summary>設定変更のログ（整形済みの値を渡す）。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="name">設定名。</param>
    /// <param name="oldValue">変更前の値（整形済み）。</param>
    /// <param name="newValue">変更後の値（整形済み）。</param>
    /// <remarks>本文の書式はコアの設定変更ログと揃える（接頭辞だけが本プロジェクトを表す）。</remarks>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogSettingChanged(this ILogger logger, string name, string oldValue, string newValue, string? prefix = null)
        => logger.LogSettingChangedCore(ResolvePrefix(prefix), name, oldValue, newValue);

    /// <summary>ルーペ描画の例外エラーログ（生成メソッド）。</summary>
    /// <remarks>
    /// LogLevel: Warning<br/>
    /// 出力書式: <c>[Loupe] 描画の更新で例外が発生</c>（例外スタックトレース付き）<br/>
    /// 接頭辞は既定値が <c>[Loupe]</c> であり、<c>ResolvePrefix(prefix)</c> で設定できる。<br/>
    /// </remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞（公開ラッパーが <c>prefix</c> を渡す）。</param>
    /// <param name="exception">発生した例外。</param>
    [LoggerMessage(LogLevel.Warning, "{Prefix:l} 描画の更新で例外が発生")]
    private static partial void LogUpdateErrorCore(this ILogger logger, string prefix, Exception exception);

    /// <summary>ルーペ描画の例外エラーログ。</summary>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="exception">発生した例外。</param>
    /// <remarks>
    /// LogLevel: Warning<br/>
    /// 出力書式: <c>[Loupe] 描画の更新で例外が発生</c>（例外スタックトレース付き）<br/>
    /// 例外の記録は描画を実行する UI が行う（コアは描画 API を持たず例外を検知しない）。
    /// </remarks>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    public static void LogUpdateError(this ILogger logger, Exception exception, string? prefix = null)
        => logger.LogUpdateErrorCore(ResolvePrefix(prefix), exception);

    /// <summary>文字の実寸をテキストエンジンで測れず、近似値へ切り替えたことを記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Warning<br/>出力書式: <c>[Loupe] 文字の実寸を測れませんでした: 文字数=… 近似値を使います</c>（例外スタックトレース付き）</remarks>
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
