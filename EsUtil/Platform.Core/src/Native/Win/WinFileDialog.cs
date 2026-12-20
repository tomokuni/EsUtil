using System.Runtime.InteropServices;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;
using Windows.Win32.UI.Shell.Common;

namespace EsUtil.Platform.Core.Native.Win;

/// <summary>エクスプローラー形式のファイルを開くダイアログ（既定のフォルダを指定できる）を単一所有する。</summary>
/// <remarks>
/// <b>WinRT の <c>FileOpenPicker</c> は既定のフォルダを指定できない</b>（<c>SuggestedStartLocation</c> は
/// ライブラリ単位のみ）。 保存フォルダを既定にするため、COM の <c>IFileOpenDialog</c> を直接使う。<br/>
/// <b>オーナー ウィンドウは必須</b>: デスクトップ アプリでは指定しないとダイアログが出ない（実測 2026-11-20）。<br/>
/// <b>COM の相互運用は <c>[ComImport]</c> / RCW を使わず、CsWin32 が生成した COM の構造体を使う</b>: WinUI 3 の配布物 (AOT) では
/// <c>[ComImport]</c> インターフェースのキャストが <c>CsWinRT1033</c> / <c>IL2050</c> / <c>IL2072</c> で拒否される
/// （実測 2026-11-30: 公開ビルドの AOT が失敗した）。 生成された vtable の呼び出しは AOT でも安全である。<br/>
/// <b>宣言は CsWin32 が生成する</b>（<c>NativeMethods.txt</c> の <c>FileOpenDialog</c> / <c>IFileOpenDialog</c> / <c>IShellItem</c> / <c>SHCreateItemFromParsingName</c>）。
/// </remarks>
public static class WinFileDialog
{
    /// <summary>取り消しを表す HRESULT（<c>ERROR_CANCELLED</c>）。</summary>
    private const int CancelledHResult = unchecked((int)0x800704C7);

    /// <summary>ファイルを 1 つ選ぶダイアログを表示する。</summary>
    /// <param name="owner">オーナー ウィンドウのハンドル。</param>
    /// <param name="initialFolder">最初に開くフォルダ（存在しない場合は無視する）。</param>
    /// <param name="title">ダイアログの題名。 null 不可。</param>
    /// <param name="filterName">絞り込みの表示名。 null 不可。</param>
    /// <param name="filterPattern">絞り込みのパターン（例: <c>*.annotations.json</c>）。 null 不可。</param>
    /// <returns>選ばれたファイルのパス。 取り消した場合は <see langword="null"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="title"/> / <paramref name="filterName"/> / <paramref name="filterPattern"/> が null の場合。</exception>
    /// <exception cref="InvalidOperationException">ダイアログの COM オブジェクトを作れなかった場合。</exception>
    /// <remarks>ダイアログを表示できなかった場合などは OS の HRESULT から作った <see cref="COMException"/> を送出する。</remarks>
    public static unsafe string? ShowOpenFile(
        IntPtr owner, string? initialFolder, string title, string filterName, string filterPattern)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(filterName);
        ArgumentNullException.ThrowIfNull(filterPattern);

        var hr = FileOpenDialog.CreateInstance<IFileOpenDialog>(out var dialog);
        if (hr.Failed || dialog is null)
        {
            Marshal.ThrowExceptionForHR(hr);
            throw new InvalidOperationException("ファイル ダイアログの COM クラスを作成できませんでした。");
        }

        try
        {
            dialog->SetOptions(
                FILEOPENDIALOGOPTIONS.FOS_FORCEFILESYSTEM
                | FILEOPENDIALOGOPTIONS.FOS_FILEMUSTEXIST
                | FILEOPENDIALOGOPTIONS.FOS_NOCHANGEDIR);

            fixed (char* titleText = title)
            {
                dialog->SetTitle(new PCWSTR(titleText));
            }

            SetFileTypes(dialog, filterName, filterPattern);

            if (!string.IsNullOrEmpty(initialFolder) && Directory.Exists(initialFolder))
            {
                SetInitialFolder(dialog, initialFolder);
            }

            try
            {
                dialog->Show(new HWND(owner));
            }
            catch (COMException ex) when (ex.HResult == CancelledHResult)
            {
                // 取り消しは正常な操作である（選ばれなかったものとして null を返す）
                return null;
            }

            IShellItem* item;
            dialog->GetResult(&item);
            if (item is null)
            {
                return null;
            }

            try
            {
                return GetDisplayName(item);
            }
            finally
            {
                _ = item->Release();
            }
        }
        finally
        {
            _ = dialog->Release();
        }
    }

    /// <summary>絞り込みの選択肢を設定する（「すべてのファイル」も選べるようにする）。</summary>
    /// <param name="dialog">ダイアログの COM オブジェクト。</param>
    /// <param name="filterName">絞り込みの表示名。</param>
    /// <param name="filterPattern">絞り込みのパターン。</param>
    private static unsafe void SetFileTypes(IFileOpenDialog* dialog, string filterName, string filterPattern)
    {
        string[] names = [filterName, "すべてのファイル (*.*)"];
        string[] patterns = [filterPattern, "*.*"];
        var specs = stackalloc COMDLG_FILTERSPEC[names.Length];
        var allocated = new List<IntPtr>(names.Length * 2);
        try
        {
            for (var i = 0; i < names.Length; i++)
            {
                var name = Marshal.StringToCoTaskMemUni(names[i]);
                var pattern = Marshal.StringToCoTaskMemUni(patterns[i]);
                allocated.Add(name);
                allocated.Add(pattern);
                specs[i] = new COMDLG_FILTERSPEC
                {
                    pszName = new PCWSTR((char*)name),
                    pszSpec = new PCWSTR((char*)pattern),
                };
            }

            dialog->SetFileTypes((uint)names.Length, specs);
        }
        finally
        {
            foreach (var pointer in allocated)
            {
                Marshal.FreeCoTaskMem(pointer);
            }
        }
    }

    /// <summary>最初に開くフォルダを設定する。</summary>
    /// <param name="dialog">ダイアログの COM オブジェクト。</param>
    /// <param name="folder">フォルダのパス。</param>
    /// <remarks>シェル項目を作れない場合は設定しない（既定の場所で開く）。</remarks>
    private static unsafe void SetInitialFolder(IFileOpenDialog* dialog, string folder)
    {
        IShellItem* item;
        if (PInvoke.SHCreateItemFromParsingName<IShellItem>(folder, null, out item).Failed || item is null)
        {
            return;
        }

        try
        {
            dialog->SetFolder(item);
        }
        finally
        {
            _ = item->Release();
        }
    }

    /// <summary>シェル項目のファイル システムのパスを取得する。</summary>
    /// <param name="item">シェル項目の COM オブジェクト。</param>
    /// <returns>ファイル システムのパス。 取得できない場合は <see langword="null"/>。</returns>
    private static unsafe string? GetDisplayName(IShellItem* item)
    {
        try
        {
            item->GetDisplayName(SIGDN.SIGDN_FILESYSPATH, out var text);
            if (text.Value is null)
            {
                return null;
            }

            try
            {
                return text.ToString();
            }
            finally
            {
                Marshal.FreeCoTaskMem((nint)text.Value);
            }
        }
        catch (COMException)
        {
            // 表示名を取得できない項目はパスとして返せないため null にする
            return null;
        }
    }
}
