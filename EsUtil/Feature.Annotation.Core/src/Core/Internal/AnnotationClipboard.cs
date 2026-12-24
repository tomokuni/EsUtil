using EsUtil.Feature.Annotation.Logging;
using EsUtil.Feature.StyledText;
using Microsoft.Extensions.Logging;

namespace EsUtil.Feature.Annotation.Core.Internal;

/// <summary>注釈の本文のクリップボード操作（コピー・切り取り・貼り付け）のログを記録する。</summary>
/// <remarks>
/// <b>操作の名前と記録の項目を 1 か所に置く</b>: UI 層はクリップボードの読み書きだけを行い、記録する値
/// （キャレット・選択の範囲・対象の文字列）の集め方を UI ごとに書き写さない。<br/>
/// <b>クリップボードへの読み書きは UI 層の仕事である</b>: クリップボードの API は UI フレームワークごとに異なる。
/// </remarks>
internal static class AnnotationClipboard
{
    /// <summary>選択中の文字列をコピーし、操作の結果を記録する。</summary>
    /// <param name="logger">ロガー。 null 不可。</param>
    /// <param name="editor">本文の編集状態。 null 不可。</param>
    /// <param name="copy">選択中の文字列をクリップボードへ書き込む処理。 null 不可。</param>
    /// <param name="logPrefix">ログの接頭辞。未指定または空白の場合は既定値を使う。</param>
    /// <returns>書き込めた場合は <see langword="true"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="logger"/>・<paramref name="editor"/>・<paramref name="copy"/> が null の場合。</exception>
    /// <remarks>
    /// <b>操作の前後を 1 か所で記録する</b>: 開始時の選択範囲と文字列を先に控え、成功時は操作の記録、
    /// クリップボードが書き込みを受け付けなかった場合は <c>Warning</c> を記録する。
    /// </remarks>
    public static async Task<bool> TryCopyAsync(
        ILogger logger,
        TextEditor editor,
        Func<Task<bool>> copy,
        string? logPrefix = null)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(copy);

        var text = editor.GetSelectedText();
        if (text.Length == 0)
        {
            return false;
        }

        var caret = editor.CaretIndex;
        var selectionStart = editor.SelectionStart;
        var selectionLength = editor.SelectionLength;
        var copied = await copy().ConfigureAwait(true);
        if (copied)
        {
            LogCopy(logger, editor, text, caret, selectionStart, selectionLength, logPrefix);
        }
        else
        {
            LogCopyFailed(logger, logPrefix);
        }

        return copied;
    }

    /// <summary>選択中の文字列を切り取り、操作の結果を記録する。</summary>
    /// <param name="logger">ロガー。 null 不可。</param>
    /// <param name="editor">本文の編集状態。 null 不可。</param>
    /// <param name="cut">選択中の文字列をクリップボードへ書き込む処理。 null 不可。</param>
    /// <param name="logPrefix">ログの接頭辞。未指定または空白の場合は既定値を使う。</param>
    /// <returns>書き込めて選択範囲を削除できた場合は <see langword="true"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="logger"/>・<paramref name="editor"/>・<paramref name="cut"/> が null の場合。</exception>
    /// <remarks>
    /// <b>操作の前後を 1 か所で記録する</b>: 開始時の本文と選択範囲を先に控え、成功時は操作の記録、
    /// クリップボードが書き込みを受け付けなかった場合は <c>Warning</c> を記録する。
    /// 待機中に本文または選択が変わった場合は、書き込みの失敗と区別して警告を出さない。
    /// </remarks>
    public static async Task<bool> TryCutAsync(
        ILogger logger,
        TextEditor editor,
        Func<Task<bool>> cut,
        string? logPrefix = null)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(cut);

        var text = editor.GetSelectedText();
        if (text.Length == 0)
        {
            return false;
        }

        var textSnapshot = editor.Text.PlainText;
        var caret = editor.CaretIndex;
        var selectionStart = editor.SelectionStart;
        var selectionLength = editor.SelectionLength;
        var cutCompleted = await cut().ConfigureAwait(true);
        if (cutCompleted)
        {
            LogCut(logger, editor, text, caret, selectionStart, selectionLength, logPrefix);
            return true;
        }

        if (string.Equals(editor.Text.PlainText, textSnapshot, StringComparison.Ordinal)
            && editor.CaretIndex == caret
            && editor.SelectionStart == selectionStart
            && editor.SelectionLength == selectionLength)
        {
            LogCutFailed(logger, logPrefix);
        }

        return false;
    }

    /// <summary>クリップボードの文字列を貼り付け、操作の結果を記録する。</summary>
    /// <param name="logger">ロガー。 null 不可。</param>
    /// <param name="editor">本文の編集状態。 null 不可。</param>
    /// <param name="paste">クリップボードから読み込んで本文へ挿入する処理。 null 不可。</param>
    /// <param name="logPrefix">ログの接頭辞。未指定または空白の場合は既定値を使う。</param>
    /// <returns>挿入した文字列（貼り付ける文字列が無い場合は <see langword="null"/>）。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="logger"/>・<paramref name="editor"/>・<paramref name="paste"/> が null の場合。</exception>
    public static async Task<string?> PasteAsync(
        ILogger logger,
        TextEditor editor,
        Func<Task<string?>> paste,
        string? logPrefix = null)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(paste);

        var inserted = await paste().ConfigureAwait(true);
        if (inserted is null)
        {
            return null;
        }

        LogPaste(logger, editor, inserted, logPrefix);
        return inserted;
    }

    /// <summary>コピーしたことを記録する。</summary>
    /// <param name="logger">ロガー。 null 不可。</param>
    /// <param name="editor">本文の編集状態（操作の後の値）。 null 不可。</param>
    /// <param name="logPrefix">ログの接頭辞。未指定または空白の場合は既定値を使う。</param>
    /// <exception cref="ArgumentNullException"><paramref name="logger"/> または <paramref name="editor"/> が null の場合。</exception>
    public static void LogCopy(ILogger logger, TextEditor editor, string? logPrefix = null)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(editor);
        LogCopy(
            logger,
            editor,
            editor.GetSelectedText(),
            editor.CaretIndex,
            editor.SelectionStart,
            editor.SelectionLength,
            logPrefix);
    }

    /// <summary>コピーしたことを操作開始時の値で記録する。</summary>
    /// <param name="logger">ロガー。 null 不可。</param>
    /// <param name="editor">本文の編集状態。 null 不可。</param>
    /// <param name="text">コピーした文字列。 null 不可。</param>
    /// <param name="caret">操作開始時のキャレット位置。</param>
    /// <param name="selectionStart">操作開始時の選択開始位置。</param>
    /// <param name="selectionLength">操作開始時の選択長。</param>
    /// <param name="logPrefix">ログの接頭辞。未指定または空白の場合は既定値を使う。</param>
    /// <exception cref="ArgumentNullException"><paramref name="logger"/>・<paramref name="editor"/>・<paramref name="text"/> が null の場合。</exception>
    public static void LogCopy(
        ILogger logger,
        TextEditor editor,
        string text,
        int caret,
        int selectionStart,
        int selectionLength,
        string? logPrefix = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(editor);
        logger.LogTextOperation("コピー", caret, selectionStart, selectionLength, text, prefix: logPrefix);
    }

    /// <summary>切り取ったことを記録する。</summary>
    /// <param name="logger">ロガー。 null 不可。</param>
    /// <param name="editor">本文の編集状態（切り取る前の値）。 null 不可。</param>
    /// <param name="text">切り取った文字列。 null 不可。</param>
    /// <param name="logPrefix">ログの接頭辞。未指定または空白の場合は既定値を使う。</param>
    /// <exception cref="ArgumentNullException"><paramref name="logger"/>・<paramref name="editor"/>・<paramref name="text"/> が null の場合。</exception>
    public static void LogCut(ILogger logger, TextEditor editor, string text, string? logPrefix = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(editor);
        LogCut(
            logger,
            editor,
            text,
            editor.CaretIndex,
            editor.SelectionStart,
            editor.SelectionLength,
            logPrefix);
    }

    /// <summary>切り取ったことを操作開始時の値で記録する。</summary>
    /// <param name="logger">ロガー。 null 不可。</param>
    /// <param name="editor">本文の編集状態。 null 不可。</param>
    /// <param name="text">切り取った文字列。 null 不可。</param>
    /// <param name="caret">操作開始時のキャレット位置。</param>
    /// <param name="selectionStart">操作開始時の選択開始位置。</param>
    /// <param name="selectionLength">操作開始時の選択長。</param>
    /// <param name="logPrefix">ログの接頭辞。未指定または空白の場合は既定値を使う。</param>
    /// <exception cref="ArgumentNullException"><paramref name="logger"/>・<paramref name="editor"/>・<paramref name="text"/> が null の場合。</exception>
    public static void LogCut(
        ILogger logger,
        TextEditor editor,
        string text,
        int caret,
        int selectionStart,
        int selectionLength,
        string? logPrefix = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(editor);
        logger.LogTextOperation("切り取り", caret, selectionStart, selectionLength, text, prefix: logPrefix);
    }

    /// <summary>コピーした文字列をクリップボードへ書き込めなかったことを記録する。</summary>
    /// <param name="logger">ロガー。 null 不可。</param>
    /// <param name="logPrefix">ログの接頭辞。未指定または空白の場合は既定値を使う。</param>
    /// <exception cref="ArgumentNullException"><paramref name="logger"/> が null の場合。</exception>
    public static void LogCopyFailed(ILogger logger, string? logPrefix = null)
        => LogWriteFailed(logger, "コピー", logPrefix);

    /// <summary>切り取った文字列をクリップボードへ書き込めなかったことを記録する。</summary>
    /// <param name="logger">ロガー。 null 不可。</param>
    /// <param name="logPrefix">ログの接頭辞。未指定または空白の場合は既定値を使う。</param>
    /// <exception cref="ArgumentNullException"><paramref name="logger"/> が null の場合。</exception>
    public static void LogCutFailed(ILogger logger, string? logPrefix = null)
        => LogWriteFailed(logger, "切り取り", logPrefix);

    /// <summary>クリップボードへの書き込みを受け付けられなかったことを記録する。</summary>
    /// <param name="logger">ロガー。 null 不可。</param>
    /// <param name="operation">操作の名前（<c>コピー</c> / <c>切り取り</c>）。</param>
    /// <param name="logPrefix">ログの接頭辞。未指定または空白の場合は既定値を使う。</param>
    private static void LogWriteFailed(ILogger logger, string operation, string? logPrefix)
    {
        ArgumentNullException.ThrowIfNull(logger);
        logger.LogClipboardWriteFailed(
            operation,
            AnnotationLogMessage.ClipboardWriteRejectedReason,
            prefix: logPrefix);
    }

    /// <summary>貼り付けたことを記録する。</summary>
    /// <param name="logger">ロガー。 null 不可。</param>
    /// <param name="editor">本文の編集状態（操作の後の値）。 null 不可。</param>
    /// <param name="text">貼り付けた文字列。 null 不可。</param>
    /// <param name="logPrefix">ログの接頭辞。未指定または空白の場合は既定値を使う。</param>
    /// <exception cref="ArgumentNullException"><paramref name="logger"/>・<paramref name="editor"/>・<paramref name="text"/> が null の場合。</exception>
    public static void LogPaste(ILogger logger, TextEditor editor, string text, string? logPrefix = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(editor);
        logger.LogTextOperation(
            "貼り付け",
            editor.CaretIndex,
            editor.SelectionStart,
            editor.SelectionLength,
            text,
            prefix: logPrefix);
    }

}