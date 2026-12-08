using EsUtil.Platform.Core;

namespace EsUtil.Feature.TextRecognition.OneOcr;

/// <summary>Snipping Tool のインストール先（<c>oneocr.dll</c> とモデル）を解決する。</summary>
/// <remarks>
/// <b>Appx パッケージとして入っている Snipping Tool を探す</b>: <c>Microsoft.ScreenSketch</c> のインストール先の
/// <c>SnippingTool</c> フォルダーにネイティブ ライブラリとモデルがある。<br/>
/// <b>見つからない環境は正常</b>である（Snipping Tool が無い・新しい版で置き場所が変わった）。 例外は投げず
/// <see langword="null"/> を返す。<br/>
/// <b>複数の版がある場合は最も新しい版を選ぶ</b>（利用者が使っている Snipping Tool と揃える）。
/// </remarks>
public static class OneOcrLocator
{
    /// <summary>Snipping Tool のパッケージ ファミリ名を取得する。</summary>
    public const string PackageFamilyName = "Microsoft.ScreenSketch_8wekyb3d8bbwe";

    /// <summary>Snipping Tool のファイルの置き場所を探す。</summary>
    /// <returns>見つかった置き場所。 見つからない場合は <see langword="null"/>。</returns>
    public static OneOcrFiles? Find() => FindInPackages() ?? FindByScanning();

    /// <summary>インストール済みのパッケージから探す。</summary>
    /// <returns>見つかった置き場所。 見つからない場合は <see langword="null"/>。</returns>
    private static OneOcrFiles? FindInPackages()
    {
        try
        {
            var manager = new Windows.Management.Deployment.PackageManager();
            OneOcrFiles? found = null;
            var foundVersion = default(Windows.ApplicationModel.PackageVersion);
            foreach (var package in manager.FindPackagesForUser(string.Empty, PackageFamilyName))
            {
                var installPath = GetInstallPath(package);
                if (installPath is null)
                {
                    continue;
                }

                var files = OneOcrFiles.FromDirectory(Path.Combine(installPath, OneOcrFiles.FolderName));
                if (!files.Exists())
                {
                    continue;
                }

                var version = package.Id.Version;
                if (found is null || Compare(version, foundVersion) > 0)
                {
                    found = files;
                    foundVersion = version;
                }
            }

            return found;
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // パッケージの照会が使えない環境（権限・OS の版）では、フォルダーの走査へ切り替える
            return null;
        }
    }

    /// <summary>パッケージのインストール先を取得する（取得できない場合は null）。</summary>
    /// <param name="package">対象のパッケージ。</param>
    /// <returns>インストール先のパス。</returns>
    private static string? GetInstallPath(Windows.ApplicationModel.Package package)
    {
        try
        {
            var path = package.InstalledLocation?.Path;
            return string.IsNullOrWhiteSpace(path) ? null : path;
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 1 つの版が読めなくても、他の版を調べる（失敗した版だけを飛ばす）
            return null;
        }
    }

    /// <summary>インストール先のフォルダーを直接走査して探す（パッケージの照会が使えない場合の代替）。</summary>
    /// <returns>見つかった置き場所。 見つからない場合は <see langword="null"/>。</returns>
    private static OneOcrFiles? FindByScanning()
    {
        try
        {
            var root = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                "WindowsApps");
            if (!Directory.Exists(root))
            {
                return null;
            }

            OneOcrFiles? found = null;
            Version? foundVersion = null;
            foreach (var directory in Directory.EnumerateDirectories(root, "Microsoft.ScreenSketch_*"))
            {
                var files = OneOcrFiles.FromDirectory(Path.Combine(directory, OneOcrFiles.FolderName));
                if (!files.Exists())
                {
                    continue;
                }

                // 列挙順は保証されないため、フォルダー名の版を比べて新しいものを選ぶ
                var version = ParseVersion(Path.GetFileName(directory));
                if (found is null || (version is not null && (foundVersion is null || version > foundVersion)))
                {
                    found = files;
                    foundVersion = version;
                }
            }

            return found;
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // WindowsApps は通常の利用者から読めない（Snipping Tool が無いものとして扱う）
            return null;
        }
    }

    /// <summary>パッケージのフォルダー名から版を取り出す。</summary>
    /// <param name="directoryName">フォルダー名（例: <c>Microsoft.ScreenSketch_11.2508.30.0_x64__8wekyb3d8bbwe</c>）。</param>
    /// <returns>取り出した版。 取り出せない場合は <see langword="null"/>。</returns>
    /// <remarks><b>列挙順に頼らない</b>ために使う（複数の版がある環境では最も新しい版を選ぶ）。</remarks>
    internal static Version? ParseVersion(string directoryName)
    {
        var parts = directoryName.Split('_');
        return parts.Length > 1 && Version.TryParse(parts[1], out var version) ? version : null;
    }

    /// <summary>パッケージの版を比べる。</summary>
    /// <param name="left">比べる版。</param>
    /// <param name="right">比べられる版。</param>
    /// <returns>左が新しい場合は正、同じ場合は 0、古い場合は負。</returns>
    private static int Compare(
        Windows.ApplicationModel.PackageVersion left,
        Windows.ApplicationModel.PackageVersion right)
    {
        var result = left.Major.CompareTo(right.Major);
        if (result != 0)
        {
            return result;
        }

        result = left.Minor.CompareTo(right.Minor);
        if (result != 0)
        {
            return result;
        }

        result = left.Build.CompareTo(right.Build);
        return result != 0 ? result : left.Revision.CompareTo(right.Revision);
    }
}
