using Windows.Win32;

namespace EsUtil.Platform.Core.Native.Win;

/// <summary>Win32 API を用いた OS のユーザー設定の照会を提供する。</summary>
/// <remarks>
/// <b>Win32 の宣言は CsWin32 が生成する</b>（<c>src/NativeMethods.txt</c>）。 本クラスは <c>PInvoke</c> を直接呼ぶ。<br/>
/// <see cref="IUserPreferenceService"/> の実装であり、テスト時のモックに備える。<br/>
/// ダブルクリックの時間とアプリケーション表示テーマを OS の設定から照会する。<br/>
/// 継承不可。
/// </remarks>
public sealed class WinUserPreferenceService : IUserPreferenceService
{
    /// <summary>ダブルクリックと見なす時間の上限（ミリ秒）を取得する。</summary>
    /// <inheritdoc/>
    public long DoubleClickIntervalMilliseconds => PInvoke.GetDoubleClickTime();

    /// <summary>OS のアプリケーション表示テーマを解決する。</summary>
    /// <inheritdoc/>
    public bool TryResolveSystemDarkMode(out bool isDarkMode)
    {
        try
        {
            var appsUseLightTheme = Microsoft.Win32.Registry.GetValue(
                @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "AppsUseLightTheme",
                null);
            if (appsUseLightTheme is int value)
            {
                isDarkMode = value == 0;
                return true;
            }

            isDarkMode = false;
            return false;
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // レジストリへアクセスできない場合もアプリケーションはライトテーマで続行できる。
            _ = ex;
            isDarkMode = false;
            return false;
        }
    }
}
