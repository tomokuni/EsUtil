using System.Runtime.InteropServices;

namespace EsUtil.Feature.TextRecognition.OneOcr.Internal;

/// <summary>oneocr.dll の呼び出し（Snipping Tool が同梱するネイティブ API）。</summary>
/// <remarks>
/// <b>DLL はアプリへ複製しない</b>: <see cref="TryRegisterResolver"/> が渡された絶対パスから読み込む
/// （<see cref="NativeLibrary.SetDllImportResolver"/> はアセンブリごとに 1 回だけ登録する）。<br/>
/// <b>戻り値は 0 が成功</b>である（0 以外は失敗）。
/// </remarks>
internal static partial class OneOcrNative
{
    /// <summary>ネイティブ ライブラリの名前（DllImport の名前。 解決はリゾルバーが行う）。</summary>
    private const string LibraryName = "oneocr.dll";

    /// <summary>推論のランタイムの名前（oneocr.dll が依存する）。</summary>
    private const string RuntimeName = "onnxruntime.dll";

    /// <summary>リゾルバーを登録済みかどうか（0 = 未登録）。</summary>
    private static int s_registered;

    /// <summary>読み込む oneocr.dll の絶対パス（リゾルバーが参照する）。</summary>
    private static string? s_libraryPath;

    /// <summary>読み込む onnxruntime.dll の絶対パス（リゾルバーが参照する）。</summary>
    private static string? s_runtimePath;

    /// <summary>ネイティブ ライブラリの解決を登録する。</summary>
    /// <param name="libraryPath">oneocr.dll の絶対パス。</param>
    /// <param name="runtimePath">onnxruntime.dll の絶対パス。</param>
    /// <returns>登録できた（または既に登録済みの）場合は <see langword="true"/>。</returns>
    internal static bool TryRegisterResolver(string libraryPath, string runtimePath)
    {
        s_libraryPath = libraryPath;
        s_runtimePath = runtimePath;
        if (Interlocked.Exchange(ref s_registered, 1) == 1)
        {
            return true;
        }

        try
        {
            NativeLibrary.SetDllImportResolver(typeof(OneOcrNative).Assembly, Resolve);
            return true;
        }
        catch (InvalidOperationException)
        {
            // 同じアセンブリへ 2 回は登録できない（他の利用者が先に登録した）。 先の登録をそのまま使う
            return true;
        }
    }

    /// <summary>ライブラリの名前から絶対パスを解決する。</summary>
    /// <param name="libraryName">要求されたライブラリの名前。</param>
    /// <param name="assembly">要求元のアセンブリ。</param>
    /// <param name="searchPath">検索の指定。</param>
    /// <returns>読み込んだハンドル。 解決しない場合は <see cref="nint.Zero"/>（既定の探索へ任せる）。</returns>
    private static nint Resolve(string libraryName, System.Reflection.Assembly assembly, DllImportSearchPath? searchPath)
    {
        if (string.Equals(libraryName, LibraryName, StringComparison.OrdinalIgnoreCase) && s_libraryPath is { } library)
        {
            return File.Exists(library) ? NativeLibrary.Load(library) : nint.Zero;
        }

        if (string.Equals(libraryName, RuntimeName, StringComparison.OrdinalIgnoreCase) && s_runtimePath is { } runtime)
        {
            return File.Exists(runtime) ? NativeLibrary.Load(runtime) : nint.Zero;
        }

        return nint.Zero;
    }

    /// <summary>初期化のオプションを作る。</summary>
    /// <param name="context">作られたオプション。</param>
    /// <returns>0（成功）または失敗のコード。</returns>
    [LibraryImport(LibraryName)]
    internal static partial long CreateOcrInitOptions(out long context);

    /// <summary>モデルの遅延読み込みを切り替える（0 で無効）。</summary>
    /// <param name="context">初期化のオプション。</param>
    /// <param name="flag">0 で遅延読み込みを無効にする。</param>
    /// <returns>0（成功）または失敗のコード。</returns>
    [LibraryImport(LibraryName)]
    internal static partial long OcrInitOptionsSetUseModelDelayLoad(long context, byte flag);

    /// <summary>認識のパイプラインを作る。</summary>
    /// <param name="modelPath">モデルのパス。</param>
    /// <param name="key">モデルの鍵（Snipping Tool が同梱する値）。</param>
    /// <param name="context">初期化のオプション。</param>
    /// <param name="pipeline">作られたパイプライン。</param>
    /// <returns>0（成功）または失敗のコード。</returns>
    [LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial long CreateOcrPipeline(string modelPath, string key, long context, out long pipeline);

    /// <summary>実行のオプションを作る。</summary>
    /// <param name="options">作られたオプション。</param>
    /// <returns>0（成功）または失敗のコード。</returns>
    [LibraryImport(LibraryName)]
    internal static partial long CreateOcrProcessOptions(out long options);

    /// <summary>認識する行の上限を設定する。</summary>
    /// <param name="options">実行のオプション。</param>
    /// <param name="count">上限（行数）。</param>
    /// <returns>0（成功）または失敗のコード。</returns>
    [LibraryImport(LibraryName)]
    internal static partial long OcrProcessOptionsSetMaxRecognitionLineCount(long options, long count);

    /// <summary>認識を実行する。</summary>
    /// <param name="pipeline">認識のパイプライン。</param>
    /// <param name="image">画像。</param>
    /// <param name="options">実行のオプション。</param>
    /// <param name="instance">認識の結果。</param>
    /// <returns>0（成功）または失敗のコード。</returns>
    [LibraryImport(LibraryName)]
    internal static partial long RunOcrPipeline(long pipeline, ref OneOcrImage image, long options, out long instance);

    /// <summary>認識した行の数を取得する。</summary>
    /// <param name="instance">認識の結果。</param>
    /// <param name="count">行の数。</param>
    /// <returns>0（成功）または失敗のコード。</returns>
    [LibraryImport(LibraryName)]
    internal static partial long GetOcrLineCount(long instance, out long count);

    /// <summary>指定した位置の行を取得する。</summary>
    /// <param name="instance">認識の結果。</param>
    /// <param name="index">行の位置（0 から）。</param>
    /// <param name="line">行。</param>
    /// <returns>0（成功）または失敗のコード。</returns>
    [LibraryImport(LibraryName)]
    internal static partial long GetOcrLine(long instance, long index, out long line);

    /// <summary>行の文字列を取得する。</summary>
    /// <param name="line">行。</param>
    /// <param name="content">UTF-8 の文字列へのポインター（ネイティブが所有する）。</param>
    /// <returns>0（成功）または失敗のコード。</returns>
    [LibraryImport(LibraryName)]
    internal static partial long GetOcrLineContent(long line, out nint content);

    /// <summary>行の外接枠を取得する。</summary>
    /// <param name="line">行。</param>
    /// <param name="boundingBox">4 点の外接枠へのポインター（ネイティブが所有する）。</param>
    /// <returns>0（成功）または失敗のコード。</returns>
    [LibraryImport(LibraryName)]
    internal static partial long GetOcrLineBoundingBox(long line, out nint boundingBox);

    /// <summary>行の単語の数を取得する。</summary>
    /// <param name="line">行。</param>
    /// <param name="count">単語の数。</param>
    /// <returns>0（成功）または失敗のコード。</returns>
    [LibraryImport(LibraryName)]
    internal static partial long GetOcrLineWordCount(long line, out long count);

    /// <summary>指定した位置の単語を取得する。</summary>
    /// <param name="line">行。</param>
    /// <param name="index">単語の位置（0 から）。</param>
    /// <param name="word">単語。</param>
    /// <returns>0（成功）または失敗のコード。</returns>
    [LibraryImport(LibraryName)]
    internal static partial long GetOcrWord(long line, long index, out long word);

    /// <summary>単語の文字列を取得する。</summary>
    /// <param name="word">単語。</param>
    /// <param name="content">UTF-8 の文字列へのポインター（ネイティブが所有する）。</param>
    /// <returns>0（成功）または失敗のコード。</returns>
    [LibraryImport(LibraryName)]
    internal static partial long GetOcrWordContent(long word, out nint content);

    /// <summary>単語の外接枠を取得する。</summary>
    /// <param name="word">単語。</param>
    /// <param name="boundingBox">4 点の外接枠へのポインター（ネイティブが所有する）。</param>
    /// <returns>0（成功）または失敗のコード。</returns>
    [LibraryImport(LibraryName)]
    internal static partial long GetOcrWordBoundingBox(long word, out nint boundingBox);
}
