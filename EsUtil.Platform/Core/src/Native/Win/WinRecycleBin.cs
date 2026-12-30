using Windows.Win32;
using Windows.Win32.UI.Shell;

namespace EsUtil.Platform.Core.Native.Win;

/// <summary>ファイルをごみ箱へ移動する Windows のシェル操作（<c>SHFileOperationW</c>）を単一所有する。</summary>
/// <remarks>
/// <b>シェルの既定 UI を出さない</b>: 確認はアプリのダイアログが行うため、シェル側の確認・進行・
/// エラーのダイアログはすべて抑止する（<c>FOF_NOCONFIRMATION</c> / <c>FOF_SILENT</c> / <c>FOF_NOERRORUI</c>）。<br/>
/// <b>失敗は戻り値で表し、例外への変換は呼び出し側が行う</b>（ネイティブの戻り値の解釈を UI 層へ漏らさない）。<br/>
/// <b>宣言は CsWin32 が生成する</b>（<c>NativeMethods.txt</c> の <c>SHFileOperationW</c> / <c>SHFILEOPSTRUCTW</c> / <c>FILEOPERATION_FLAGS</c>）。
/// </remarks>
public static class WinRecycleBin
{
    /// <summary>削除（ごみ箱へ移動）の操作コード（<c>FO_DELETE</c>）。</summary>
    private const uint FO_DELETE = 0x0003;

    /// <summary>ファイルをごみ箱へ移動する（完全削除しない）。</summary>
    /// <param name="filePath">移動するファイルの絶対パス。 null 不可。</param>
    /// <returns>移動できた場合は <see langword="true"/>。 シェルが失敗した（または操作が中止された）場合は <see langword="false"/>。</returns>
    /// <remarks>
    /// <c>pFrom</c> は<b>二重の null 終端</b>を要求するため、パスの末尾へ <c>\0</c> を足す
    /// （文字列の終端と合わせて 2 つの null になる）。 パスに空白が含まれても、この形式では区切りにならない。
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="filePath"/> が null の場合。</exception>
    public static unsafe bool TryDelete(string filePath)
    {
        ArgumentNullException.ThrowIfNull(filePath);

        var from = filePath + "\0";
        fixed (char* pFrom = from)
        {
            var operation = new SHFILEOPSTRUCTW
            {
                wFunc = FO_DELETE,
                pFrom = pFrom,
                fFlags = (ushort)(FILEOPERATION_FLAGS.FOF_ALLOWUNDO | FILEOPERATION_FLAGS.FOF_NOCONFIRMATION | FILEOPERATION_FLAGS.FOF_SILENT | FILEOPERATION_FLAGS.FOF_NOERRORUI),
            };

            var result = PInvoke.SHFileOperation(&operation);
            return result == 0 && !operation.fAnyOperationsAborted;
        }
    }
}
