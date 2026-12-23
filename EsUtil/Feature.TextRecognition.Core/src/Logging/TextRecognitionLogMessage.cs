using Microsoft.Extensions.Logging;
using EsUtil.Platform.Core.Common;
using EsUtil.Platform.Core.Logging;

namespace EsUtil.Feature.TextRecognition.Core.Logging;

/// <summary>文字認識のログ定義（LoggerMessage ソース生成・拡張メソッド）。</summary>
/// <remarks>
/// <b>接頭辞は引数で受ける</b>: ホストが <c>TextRecognitionCore.LogPrefix</c> で設定する
/// （既定は <see cref="DefaultPrefix"/>）。<br/>
/// <b>成功は Debug・失敗は Warning / Error</b>（§2 のレベル規則）。
/// </remarks>
internal static partial class TextRecognitionLogMessage
{
    /// <summary>接頭辞の既定値（ホストが設定しない場合に使う）。</summary>
    internal const string DefaultPrefix = "[TextRecognition]";

    private static string ResolvePrefix(string? prefix)
        => string.IsNullOrWhiteSpace(prefix) ? DefaultPrefix : prefix;


    /// <summary>文字の認識に成功したことを記録する（生成メソッド。 接頭辞は呼び出し側から受け取る）。</summary>
    /// <remarks>LogLevel: Debug<br/>出力書式: <c>[TextRecognition] 文字を認識しました: エンジン=… 行数=… 言語=… 画像=…x…</c></remarks>
    /// <param name="logger">ロガー（拡張メソッドのレシーバー。 呼び出し側で省略できる）。</param>
    /// <param name="prefix">接頭辞。</param>
    /// <param name="engineName">実際に認識したエンジンの名前。</param>
    /// <param name="lineCount">認識した行の数。</param>
    /// <param name="languageTag">実際に使われた言語のタグ。</param>
    /// <param name="width">元画像の幅（ピクセル）。</param>
    /// <param name="height">元画像の高さ（ピクセル）。</param>
    [LoggerMessage(LogLevel.Debug, "{Prefix:l} 文字を認識しました: エンジン={EngineName:l} 行数={LineCount} 言語={LanguageTag:l} 画像={Width}x{Height}")]
    private static partial void LogRecognizedCore(
        this ILogger logger, string prefix, string engineName, int lineCount, string languageTag, int width, int height);

    /// <summary>文字の認識に成功したことを記録する。</summary>
    /// <param name="logger">ロガー（呼び出し側で省略できる）。</param>
    /// <param name="engineName">実際に認識したエンジンの名前。</param>
    /// <param name="lineCount">認識した行の数。</param>
    /// <param name="languageTag">実際に使われた言語のタグ。</param>
    /// <param name="width">元画像の幅（ピクセル）。</param>
    /// <param name="height">元画像の高さ（ピクセル）。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogRecognized(
        this ILogger logger, string engineName, int lineCount, string languageTag, int width, int height, string? prefix = null)
        => logger.LogRecognizedCore(ResolvePrefix(prefix), engineName, lineCount, languageTag, width, height);

    /// <summary>認識へ渡す画像を準備したことを記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Debug<br/>出力書式: <c>[TextRecognition] 認識用の画像を準備しました: 倍率=… 画像=…x…</c></remarks>
    /// <param name="logger">ロガー。</param>
    /// <param name="prefix">接頭辞。</param>
    /// <param name="scale">元画像から認識用の画像への倍率（整形済み）。</param>
    /// <param name="width">認識用の画像の幅（ピクセル）。</param>
    /// <param name="height">認識用の画像の高さ（ピクセル）。</param>
    [LoggerMessage(LogLevel.Debug, "{Prefix:l} 認識用の画像を準備しました: 倍率={Scale:l} 画像={Width}x{Height}")]
    private static partial void LogPreparedCore(this ILogger logger, string prefix, string scale, int width, int height);

    /// <summary>認識へ渡す画像を準備したことを記録する。</summary>
    /// <param name="logger">ロガー。</param>
    /// <param name="scale">元画像から認識用の画像への倍率（整形済み）。</param>
    /// <param name="width">認識用の画像の幅（ピクセル）。</param>
    /// <param name="height">認識用の画像の高さ（ピクセル）。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogPrepared(this ILogger logger, double scale, int width, int height, string? prefix = null)
    {
        if (!logger.IsEnabled(LogLevel.Debug))
        {
            return;
        }

        logger.LogPreparedCore(ResolvePrefix(prefix), NumberText.Format(scale), width, height);
    }

    /// <summary>文字認識の言語が無いことを記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Warning<br/>出力書式: <c>[TextRecognition] 文字認識の言語がありません: 理由={Reason}</c></remarks>
    /// <param name="logger">ロガー。</param>
    /// <param name="prefix">接頭辞。</param>
    /// <param name="reason">利用できない理由（先頭 100 文字だけを記録する）。</param>
    [LoggerMessage(LogLevel.Warning, "{Prefix:l} 文字認識の言語がありません: 理由={Reason:l}")]
    private static partial void LogUnavailableCore(this ILogger logger, string prefix, string reason);

    /// <summary>文字認識の言語が無いことを記録する。</summary>
    /// <param name="logger">ロガー。</param>
    /// <param name="reason">利用できない理由（null・空白の場合は理由が報告されていない旨を記録する）。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogUnavailable(this ILogger logger, string? reason, string? prefix = null)
    {
        if (!logger.IsEnabled(LogLevel.Warning))
        {
            return;
        }

        var text = string.IsNullOrWhiteSpace(reason) ? "理由は報告されていません" : LogText.ToPreview(reason);
        logger.LogUnavailableCore(ResolvePrefix(prefix), text);
    }

    /// <summary>認識の結果が得られなかったことを記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Warning<br/>出力書式: <c>[TextRecognition] 文字認識の結果が得られませんでした</c></remarks>
    /// <param name="logger">ロガー。</param>
    /// <param name="prefix">接頭辞。</param>
    [LoggerMessage(LogLevel.Warning, "{Prefix:l} 文字認識の結果が得られませんでした")]
    private static partial void LogNotRecognizedCore(this ILogger logger, string prefix);

    /// <summary>認識の結果が得られなかったことを記録する。</summary>
    /// <param name="logger">ロガー。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogNotRecognized(this ILogger logger, string? prefix = null) => logger.LogNotRecognizedCore(ResolvePrefix(prefix));

    /// <summary>文字認識に失敗したことを記録する（生成メソッド。 例外はスタックトレース込みで出る）。</summary>
    /// <remarks>LogLevel: Error<br/>出力書式: <c>[TextRecognition] 文字認識に失敗しました: エンジン=… 画像=…x…</c></remarks>
    /// <param name="logger">ロガー。</param>
    /// <param name="prefix">接頭辞。</param>
    /// <param name="exception">捕捉した例外。</param>
    /// <param name="engineName">失敗したエンジンの名前。</param>
    /// <param name="width">元画像の幅（ピクセル）。</param>
    /// <param name="height">元画像の高さ（ピクセル）。</param>
    [LoggerMessage(LogLevel.Error, "{Prefix:l} 文字認識に失敗しました: エンジン={EngineName:l} 画像={Width}x{Height}")]
    private static partial void LogFailedCore(
        this ILogger logger, string prefix, Exception exception, string engineName, int width, int height);

    /// <summary>文字認識に失敗したことを記録する。</summary>
    /// <param name="logger">ロガー。</param>
    /// <param name="exception">捕捉した例外。</param>
    /// <param name="engineName">失敗したエンジンの名前。</param>
    /// <param name="width">元画像の幅（ピクセル）。</param>
    /// <param name="height">元画像の高さ（ピクセル）。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogFailed(
        this ILogger logger, Exception exception, string engineName, int width, int height, string? prefix = null)
        => logger.LogFailedCore(ResolvePrefix(prefix), exception, engineName, width, height);

    /// <summary>エンジンが利用できずに飛ばしたことを記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Debug<br/>出力書式: <c>[TextRecognition] エンジンを飛ばしました: エンジン=…</c></remarks>
    /// <param name="logger">ロガー。</param>
    /// <param name="prefix">接頭辞。</param>
    /// <param name="engineId">飛ばしたエンジンの識別子。</param>
    [LoggerMessage(LogLevel.Debug, "{Prefix:l} エンジンを飛ばしました: エンジン={EngineId:l}")]
    private static partial void LogEngineSkippedCore(this ILogger logger, string prefix, string engineId);

    /// <summary>エンジンが利用できずに飛ばしたことを記録する。</summary>
    /// <param name="logger">ロガー。</param>
    /// <param name="engineId">飛ばしたエンジンの識別子。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogEngineSkipped(this ILogger logger, string engineId, string? prefix = null)
        => logger.LogEngineSkippedCore(ResolvePrefix(prefix), engineId);

    /// <summary>エンジンを利用できないことを記録する（生成メソッド。 初回の判定時だけ出す）。</summary>
    /// <remarks>LogLevel: Warning<br/>出力書式: <c>[TextRecognition] エンジンを利用できません: エンジン=… 理由=…</c></remarks>
    /// <param name="logger">ロガー。</param>
    /// <param name="prefix">接頭辞。</param>
    /// <param name="engineId">利用できないエンジンの識別子。</param>
    /// <param name="reason">利用できない理由。</param>
    [LoggerMessage(LogLevel.Warning, "{Prefix:l} エンジンを利用できません: エンジン={EngineId:l} 理由={Reason:l}")]
    private static partial void LogEngineUnavailableCore(
        this ILogger logger, string prefix, string engineId, string reason);

    /// <summary>エンジンを利用できないことを記録する。</summary>
    /// <param name="logger">ロガー。</param>
    /// <param name="engineId">利用できないエンジンの識別子。</param>
    /// <param name="reason">利用できない理由。</param>
    /// <param name="prefix">ログの接頭辞。未指定または空白の場合は既定値を使う。</param>
    /// <returns>記録した場合は <see langword="true"/>。 ログのレベルが無効で記録しなかった場合は <see langword="false"/>。</returns>
    /// <remarks>ログのレベルが無効で記録しなかった場合に呼び出し側が「記録済み」にしないよう、記録の成否を返す。</remarks>
    internal static bool TryLogEngineUnavailable(
        this ILogger logger,
        string engineId,
        string reason,
        string? prefix = null)
    {
        if (!logger.IsEnabled(LogLevel.Warning))
        {
            return false;
        }

        logger.LogEngineUnavailableCore(ResolvePrefix(prefix), engineId, reason);
        return true;
    }

    /// <summary>エンジンで文字が取れずに次へ進んだことを記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Debug<br/>出力書式: <c>[TextRecognition] エンジンの結果に文字がありません: エンジン=…</c></remarks>
    /// <param name="logger">ロガー。</param>
    /// <param name="prefix">接頭辞。</param>
    /// <param name="engineId">文字が取れなかったエンジンの識別子。</param>
    [LoggerMessage(LogLevel.Debug, "{Prefix:l} エンジンの結果に文字がありません: エンジン={EngineId:l}")]
    private static partial void LogEngineNoTextCore(this ILogger logger, string prefix, string engineId);

    /// <summary>エンジンで文字が取れずに次へ進んだことを記録する。</summary>
    /// <param name="logger">ロガー。</param>
    /// <param name="engineId">文字が取れなかったエンジンの識別子。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogEngineNoText(this ILogger logger, string engineId, string? prefix = null)
        => logger.LogEngineNoTextCore(ResolvePrefix(prefix), engineId);

    /// <summary>エンジンが失敗して次へ進んだことを記録する（生成メソッド。 例外はスタックトレース込みで出る）。</summary>
    /// <remarks>LogLevel: Warning<br/>出力書式: <c>[TextRecognition] エンジンで認識できませんでした: エンジン=…</c></remarks>
    /// <param name="logger">ロガー。</param>
    /// <param name="prefix">接頭辞。</param>
    /// <param name="exception">捕捉した例外。</param>
    /// <param name="engineId">失敗したエンジンの識別子。</param>
    [LoggerMessage(LogLevel.Warning, "{Prefix:l} エンジンで認識できませんでした: エンジン={EngineId:l}")]
    private static partial void LogEngineFailedCore(this ILogger logger, string prefix, Exception exception, string engineId);

    /// <summary>エンジンが失敗して次へ進んだことを記録する。</summary>
    /// <param name="logger">ロガー。</param>
    /// <param name="exception">捕捉した例外。</param>
    /// <param name="engineId">失敗したエンジンの識別子。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogEngineFailed(this ILogger logger, Exception exception, string engineId, string? prefix = null)
        => logger.LogEngineFailedCore(ResolvePrefix(prefix), exception, engineId);

    /// <summary>認識結果の読み込みに失敗したことを記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Warning<br/>出力書式: <c>[TextRecognition] 文字認識の結果を読み込めませんでした: {Path}</c></remarks>
    /// <param name="logger">ロガー。</param>
    /// <param name="prefix">接頭辞。</param>
    /// <param name="exception">捕捉した例外。</param>
    /// <param name="path">読み込もうとしたパス。</param>
    [LoggerMessage(LogLevel.Warning, "{Prefix:l} 文字認識の結果を読み込めませんでした: {Path:l}")]
    private static partial void LogLoadFailedCore(this ILogger logger, string prefix, Exception exception, string path);

    /// <summary>認識結果の読み込みに失敗したことを記録する。</summary>
    /// <param name="logger">ロガー。</param>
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

    /// <summary>認識結果を読み込んだことを記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Information<br/>出力書式: <c>[TextRecognition] 文字認識の結果を読み込みました: {Path}</c></remarks>
    /// <param name="logger">ロガー。</param>
    /// <param name="prefix">接頭辞。</param>
    /// <param name="path">読み込んだパス。</param>
    [LoggerMessage(LogLevel.Information, "{Prefix:l} 文字認識の結果を読み込みました: {Path:l}")]
    private static partial void LogLoadedCore(this ILogger logger, string prefix, string path);

    /// <summary>認識結果を読み込んだことを記録する。</summary>
    /// <param name="logger">ロガー。</param>
    /// <param name="path">読み込んだパス。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogLoaded(this ILogger logger, string path, string? prefix = null)
    {
        if (!logger.IsEnabled(LogLevel.Information))
        {
            return;
        }

        logger.LogLoadedCore(ResolvePrefix(prefix), LogText.ToPreview(path));
    }
    /// <summary>認識結果の保存に失敗したことを記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Warning<br/>出力書式: <c>[TextRecognition] 文字認識の結果を保存できませんでした: {Path}</c></remarks>
    /// <param name="logger">ロガー。</param>
    /// <param name="prefix">接頭辞。</param>
    /// <param name="exception">捕捉した例外。</param>
    /// <param name="path">書き込もうとしたパス。</param>
    [LoggerMessage(LogLevel.Warning, "{Prefix:l} 文字認識の結果を保存できませんでした: {Path:l}")]
    private static partial void LogSaveFailedCore(this ILogger logger, string prefix, Exception exception, string path);

    /// <summary>認識結果の保存に失敗したことを記録する。</summary>
    /// <param name="logger">ロガー。</param>
    /// <param name="exception">捕捉した例外。</param>
    /// <param name="path">書き込もうとしたパス。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogSaveFailed(this ILogger logger, Exception exception, string path, string? prefix = null)
    {
        if (!logger.IsEnabled(LogLevel.Warning))
        {
            return;
        }

        logger.LogSaveFailedCore(ResolvePrefix(prefix), exception, LogText.ToPreview(path));
    }

    /// <summary>認識結果を保存したことを記録する（生成メソッド）。</summary>
    /// <remarks>LogLevel: Information<br/>出力書式: <c>[TextRecognition] 文字認識の結果を保存しました: {Path}</c></remarks>
    /// <param name="logger">ロガー。</param>
    /// <param name="prefix">接頭辞。</param>
    /// <param name="path">書き込んだパス。</param>
    [LoggerMessage(LogLevel.Information, "{Prefix:l} 文字認識の結果を保存しました: {Path:l}")]
    private static partial void LogSavedCore(this ILogger logger, string prefix, string path);

    /// <summary>認識結果を保存したことを記録する。</summary>
    /// <param name="logger">ロガー。</param>
    /// <param name="path">書き込んだパス。</param>
    /// <param name="prefix">接頭辞。未指定または空白の場合は定義クラスの既定値を使う。</param>
    internal static void LogSaved(this ILogger logger, string path, string? prefix = null)
    {
        if (!logger.IsEnabled(LogLevel.Information))
        {
            return;
        }

        logger.LogSavedCore(ResolvePrefix(prefix), LogText.ToPreview(path));
    }
}
