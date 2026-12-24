using System.Collections.Frozen;
using Windows.Win32;
using Windows.Win32.UI.Shell;

namespace EsUtil.Platform.Core.Native.Win;

/// <summary>Windows の既知フォルダのパスを取得する（<c>SHGetKnownFolderPath</c>）。</summary>
/// <remarks>
/// <b>用途</b>: <see cref="Environment.SpecialFolder"/> に名前が無いフォルダ（ダウンロード・OneDrive など）や、
/// 移動されたフォルダのパスを解決するために使う（<c>shell:Downloads</c> と同じフォルダを返す）。<br/>
/// <b>SpecialFolder を使わない理由</b>: <see cref="Environment.SpecialFolder"/> は名前のあるフォルダしか扱えず、
/// <c>%USERPROFILE%\Downloads</c> の組み立てではフォルダが別のドライブへ移動されている場合に誤る
/// （利用者がダウンロード フォルダを移動していると実在しないパスになる）。<br/>
/// <b>OS の機能</b>: Windows Vista 以降の API である（本ライブラリの対象 OS は Windows 10 以降）。<br/>
/// <b>宣言は CsWin32 が生成する</b>（<c>NativeMethods.txt</c> の <c>SHGetKnownFolderPath</c>）。
/// </remarks>
public static class WinKnownFolder
{
    /// <summary>名前からフォルダの ID（<c>KNOWNFOLDERID</c>）への対応。</summary>
    /// <remarks>
    /// 値は Windows SDK の <c>knownfolders.h</c> が定める GUID である（名前は保存先フォルダの別名の展開先として書ける）。<br/>
    /// <b>載せるのはプロファイルの外へ移せるフォルダだけ</b>にする: <c>Downloads</c> と <c>OneDrive</c> は別のドライブへ
    /// 移動できるため、名前から解決しないと誤ったパスになる。 スクリーンショット・カメラ ロールなどの
    /// ピクチャ / ビデオの下のフォルダは、ピクチャ / ビデオのフォルダ（<see cref="Environment.SpecialFolder"/>）から
    /// 辿れるため、ここには載せない（環境によってフォルダ ID の取得に失敗する場合がある）。
    /// </remarks>
    private static readonly FrozenDictionary<string, Guid> s_folderIds = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase)
    {
        ["Downloads"] = new("374DE290-123F-4565-9164-39C4925E467B"),
        ["OneDrive"] = new("A52BBA46-E9E1-435F-B3D9-28DAA648C0F6"),
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    /// <summary>名前に対応する既知フォルダのパスを取得する。</summary>
    /// <param name="name">フォルダの名前（<c>Downloads</c> など。 大文字小文字は区別しない）。 null 不可。</param>
    /// <returns>フォルダのパス。 名前を知らない場合、または取得できなかった場合は null。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> が null の場合。</exception>
    public static string? FindPath(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        if (!s_folderIds.TryGetValue(name, out var id))
        {
            return null;
        }

        var result = PInvoke.SHGetKnownFolderPath(id, KNOWN_FOLDER_FLAG.KF_FLAG_DEFAULT, null, out var path);
        using (path)
        {
            if (result.Failed)
            {
                return null;
            }

            return path.DangerousValue.ToString();
        }
    }
}
