using EsUtil.Feature.Annotation.Logging;
using EsUtil.Feature.StyledText.Core.Editing;
using Microsoft.Extensions.Logging;

namespace EsUtil.Feature.Annotation.Presenter.Editor;

/// <summary>注釈の本文のクリップボード操作（コピー・切り取り・貼り付け）のログを記録する。</summary>
/// <remarks>
/// <b>操作の名前と記録の項目を 1 か所に置く</b>: UI 層はクリップボードの読み書きだけを行い、記録する値
/// （キャレット・選択の範囲・対象の文字列）の集め方を UI ごとに書き写さない。<br/>
/// <b>クリップボードへの読み書きは UI 層の仕事である</b>: クリップボードの API は UI フレームワークごとに異なる。
/// </remarks>
public static class AnnotationClipboard
{
    /// <summary>コピーしたことを記録する。</summary>
    /// <param name="logger">ロガー。 null 不可。</param>
    /// <param name="editor">本文の編集状態（操作の後の値）。 null 不可。</param>
    /// <exception cref="ArgumentNullException"><paramref name="logger"/> または <paramref name="editor"/> が null の場合。</exception>
    public static void LogCopy(ILogger logger, TextEditor editor)
        => Log(logger, editor, "コピー", editor.GetSelectedText());

    /// <summary>切り取ったことを記録する。</summary>
    /// <param name="logger">ロガー。 null 不可。</param>
    /// <param name="editor">本文の編集状態（切り取る前の値）。 null 不可。</param>
    /// <param name="text">切り取った文字列。 null 不可。</param>
    /// <exception cref="ArgumentNullException"><paramref name="logger"/>・<paramref name="editor"/>・<paramref name="text"/> が null の場合。</exception>
    public static void LogCut(ILogger logger, TextEditor editor, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        Log(logger, editor, "切り取り", text);
    }

    /// <summary>貼り付けたことを記録する。</summary>
    /// <param name="logger">ロガー。 null 不可。</param>
    /// <param name="editor">本文の編集状態（操作の後の値）。 null 不可。</param>
    /// <param name="text">貼り付けた文字列。 null 不可。</param>
    /// <exception cref="ArgumentNullException"><paramref name="logger"/>・<paramref name="editor"/>・<paramref name="text"/> が null の場合。</exception>
    public static void LogPaste(ILogger logger, TextEditor editor, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        Log(logger, editor, "貼り付け", text);
    }

    /// <summary>クリップボード操作を記録する。</summary>
    /// <param name="logger">ロガー。</param>
    /// <param name="editor">本文の編集状態。</param>
    /// <param name="operation">操作の名前。</param>
    /// <param name="text">対象の文字列。</param>
    private static void Log(ILogger logger, TextEditor editor, string operation, string text)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(editor);
        logger.LogTextOperation(operation, editor.CaretIndex, editor.SelectionStart, editor.SelectionLength, text);
    }
}
