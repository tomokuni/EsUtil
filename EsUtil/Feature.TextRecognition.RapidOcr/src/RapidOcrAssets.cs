using System.Globalization;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using EsUtil.Platform.Core;

namespace EsUtil.Feature.TextRecognition.RapidOcr;

/// <summary>RapidOCR のモデルとネイティブ DLL を、要求されたときに取得する。</summary>
/// <remarks>
/// <b>配布物へ含めない</b>: モデル（合計 21 MB）と ONNX Runtime のネイティブ DLL は、利用者の指示で
/// <see cref="RapidOcrOptions.ModelDirectory"/> と <see cref="RapidOcrOptions.RuntimeDirectory"/> へ取得する
/// （リポジトリにも配布物にも入れない）。<br/>
/// <b>オフラインでは失敗する</b>: 取得できない場合は例外にせず、取得できたところまでの状態を返す
/// （利用者は後でやり直せる）。<br/>
/// <b>ネイティブ DLL は取得したものを先に読み込む</b>: <see cref="LoadNativeRuntime"/> が
/// <see cref="NativeLibrary"/> へ登録する（アプリのフォルダーに同梱されたものがあれば、そちらが使われる）。
/// </remarks>
public static class RapidOcrAssets
{
    /// <summary>検出モデルの取得元を取得する。</summary>
    public const string DetectionModelUri =
        "https://www.modelscope.cn/models/RapidAI/RapidOCR/resolve/master/onnx/PP-OCRv5/det/ch_PP-OCRv5_det_mobile.onnx";

    /// <summary>認識モデルの取得元を取得する。</summary>
    public const string RecognitionModelUri =
        "https://www.modelscope.cn/models/RapidAI/RapidOCR/resolve/master/onnx/PP-OCRv5/rec/ch_PP-OCRv5_rec_mobile.onnx";

    /// <summary>辞書の取得元を取得する。</summary>
    public const string DictionaryUri =
        "https://www.modelscope.cn/models/RapidAI/RapidOCR/resolve/master/paddle/PP-OCRv5/rec/ch_PP-OCRv5_rec_mobile/ppocrv5_dict.txt";

    /// <summary>ONNX Runtime のパッケージの取得元の書式を取得する。</summary>
    /// <value><c>{0}</c> に版（例: <c>1.32.0</c>）を入れる。</value>
    public const string RuntimePackageUriFormat =
        "https://api.nuget.org/v3-flatcontainer/microsoft.ml.onnxruntime/{0}/microsoft.ml.onnxruntime.{0}.nupkg";

    /// <summary>取得するファイルの数（モデル 3 + DLL 1）。</summary>
    private const int TotalItems = 4;

    /// <summary>取得に使う HTTP のクライアント（使い回す）。</summary>
    private static readonly HttpClient s_client = CreateClient();

    /// <summary>取得に使う HTTP のクライアントを作る。</summary>
    /// <returns>利用者エージェントを設定したクライアント。</returns>
    /// <remarks>
    /// <b>利用者エージェントは必須</b>である（実測 2026-12-01: 無いと取得元が <c>403</c> を返す）。
    /// </remarks>
    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("EsUtil/1.0 (RapidOCR assets)");
        return client;
    }
    /// <summary>パッケージの取得元の書式（繰り返し使うため解析を 1 回だけ行う）。</summary>
    private static readonly CompositeFormat s_runtimePackageUri = CompositeFormat.Parse(RuntimePackageUriFormat);

    /// <summary>読み込み済みのネイティブ DLL のパス（同じものを 2 回読み込まない）。</summary>
    private static string? s_loadedRuntime;

    /// <summary>モデルと DLL の状態を取得する。</summary>
    /// <param name="options">調整値。 null の場合は <see cref="RapidOcrOptions.Default"/>。</param>
    /// <returns>状態。</returns>
    public static RapidOcrAssetStatus GetStatus(RapidOcrOptions? options = null)
    {
        var normalized = (options ?? RapidOcrOptions.Default).Normalize();
        var files = RapidOcrModelFiles.FromDirectory(normalized.ModelDirectory);
        return new RapidOcrAssetStatus(
            files.Exists(),
            IsRuntimeAvailable(normalized),
            normalized.ModelDirectory,
            normalized.RuntimeDirectory);
    }

    /// <summary>ONNX Runtime のネイティブ DLL が見つかるかを返す。</summary>
    /// <param name="options">調整値（補正済みであること）。</param>
    /// <returns>見つかる場合は <see langword="true"/>。</returns>
    /// <remarks>
    /// 取得した DLL を先に探し、無ければアプリのフォルダー（同梱されたもの）を探す。
    /// <b>フォルダーの存在だけでは判定しない</b>: <c>runtimes</c> には別のパッケージのフォルダーもあるため、
    /// 実際に <c>onnxruntime.dll</c> があることを確かめる（実測 2026-12-08）。
    /// </remarks>
    public static bool IsRuntimeAvailable(RapidOcrOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        return File.Exists(Path.Combine(options.RuntimeDirectory, "onnxruntime.dll"))
            || File.Exists(Path.Combine(AppContext.BaseDirectory, "onnxruntime.dll"))
            || HasBundledRuntime();
    }

    /// <summary>アプリのフォルダーに同梱されたネイティブ DLL が見つかるかを返す。</summary>
    /// <returns>見つかる場合は <see langword="true"/>。</returns>
    /// <remarks><c>runtimes/&lt;RID&gt;/native/onnxruntime.dll</c> の配置を探す（RID は問わない）。</remarks>
    private static bool HasBundledRuntime()
    {
        var root = Path.Combine(AppContext.BaseDirectory, "runtimes");
        return Directory.Exists(root)
            && Directory.EnumerateFiles(root, "onnxruntime.dll", SearchOption.AllDirectories).Any();
    }

    /// <summary>取得したネイティブ DLL を読み込む（無い場合は何もしない）。</summary>
    /// <param name="options">調整値（補正済みであること）。</param>
    /// <remarks>
    /// <b>推論の前に 1 回呼ぶ</b>（<see cref="RapidOcrTextRecognizer"/> が行う）。 アプリのフォルダーに DLL がある
    /// 通常の構成では何もしない（既定の探索で読み込まれる）。
    /// </remarks>
    public static void LoadNativeRuntime(RapidOcrOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var path = Path.Combine(options.RuntimeDirectory, "onnxruntime.dll");
        if (!File.Exists(path) || string.Equals(s_loadedRuntime, path, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        try
        {
            _ = NativeLibrary.Load(path);
            s_loadedRuntime = path;
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 読み込めない DLL は使わない（既定の探索・同梱された DLL に任せる）
        }
    }

    /// <summary>モデルとネイティブ DLL を取得する（揃っているものは取得しない）。</summary>
    /// <param name="options">調整値。 null の場合は <see cref="RapidOcrOptions.Default"/>。</param>
    /// <param name="progress">進み具合の通知。 null の場合は通知しない。</param>
    /// <param name="cancellationToken">処理の取り消し。</param>
    /// <returns>取得した後の状態。</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> が取り消された場合。</exception>
    /// <remarks>
    /// <b>失敗しても例外にしない</b>（取得できたところまでを残し、状態を返す）。 途中で失敗したファイルは
    /// 一時ファイルのまま残さない（<c>.tmp</c> を消してから戻る）。
    /// </remarks>
    public static async Task<RapidOcrAssetStatus> DownloadAsync(
        RapidOcrOptions? options = null,
        IProgress<RapidOcrDownloadProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = (options ?? RapidOcrOptions.Default).Normalize();
        var files = RapidOcrModelFiles.FromDirectory(normalized.ModelDirectory);
        var completed = 0;

        try
        {
            Directory.CreateDirectory(normalized.ModelDirectory);
            if (!File.Exists(files.DetectionModel))
            {
                await DownloadFileAsync(
                    DetectionModelUri,
                    files.DetectionModel,
                    RapidOcrModelFiles.DetectionModelFileName,
                    completed++,
                    progress,
                    cancellationToken).ConfigureAwait(false);
            }
            else
            {
                completed++;
            }

            if (!File.Exists(files.RecognitionModel))
            {
                await DownloadFileAsync(
                    RecognitionModelUri,
                    files.RecognitionModel,
                    RapidOcrModelFiles.RecognitionModelFileName,
                    completed++,
                    progress,
                    cancellationToken).ConfigureAwait(false);
            }
            else
            {
                completed++;
            }

            if (!File.Exists(files.Dictionary))
            {
                await DownloadFileAsync(
                    DictionaryUri,
                    files.Dictionary,
                    RapidOcrModelFiles.DictionaryFileName,
                    completed++,
                    progress,
                    cancellationToken).ConfigureAwait(false);
            }
            else
            {
                completed++;
            }

            if (!File.Exists(Path.Combine(normalized.RuntimeDirectory, "onnxruntime.dll")))
            {
                await DownloadRuntimeAsync(normalized, completed, progress, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            // 取り消しは利用者の指示である（呼び出し側へ伝える）
            throw;
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 通信・展開の失敗は取得できたところまでで止める（利用者は後でやり直せる）
        }

        var status = GetStatus(normalized);
        progress?.Report(new RapidOcrDownloadProgress(string.Empty, status.MissingCount == 0 ? TotalItems : completed, TotalItems, 0, null));
        return status;
    }

    /// <summary>1 つのファイルを取得する。</summary>
    /// <param name="uri">取得元。</param>
    /// <param name="path">保存先。</param>
    /// <param name="item">表示する名前。</param>
    /// <param name="completedItems">取得し終えたファイルの数。</param>
    /// <param name="progress">進み具合の通知。</param>
    /// <param name="cancellationToken">処理の取り消し。</param>
    private static async Task DownloadFileAsync(
        string uri,
        string path,
        string item,
        int completedItems,
        IProgress<RapidOcrDownloadProgress>? progress,
        CancellationToken cancellationToken)
    {
        var temporary = path + ".tmp";
        try
        {
            using var response = await s_client
                .GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            var total = response.Content.Headers.ContentLength;
            await using (var source = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false))
            await using (var destination = File.Create(temporary))
            {
                var buffer = new byte[81920];
                long received = 0;
                int read;
                while ((read = await source.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
                {
                    await destination.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
                    received += read;
                    progress?.Report(new RapidOcrDownloadProgress(item, completedItems, TotalItems, received, total));
                }
            }

            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary))
            {
                File.Delete(temporary);
            }
        }
    }

    /// <summary>ONNX Runtime のネイティブ DLL をパッケージから取り出す。</summary>
    /// <param name="options">調整値（補正済みであること）。</param>
    /// <param name="completedItems">取得し終えたファイルの数。</param>
    /// <param name="progress">進み具合の通知。</param>
    /// <param name="cancellationToken">処理の取り消し。</param>
    /// <remarks>
    /// <b>NuGet のパッケージをそのまま使う</b>（配布元が同じため、版の食い違いが起きない）。
    /// 取り出すのは <c>runtimes/win-x64/native</c> の DLL だけである。
    /// </remarks>
    private static async Task DownloadRuntimeAsync(
        RapidOcrOptions options,
        int completedItems,
        IProgress<RapidOcrDownloadProgress>? progress,
        CancellationToken cancellationToken)
    {
        var version = ResolveRuntimeVersion();
        var uri = string.Format(CultureInfo.InvariantCulture, s_runtimePackageUri, version);
        var package = Path.Combine(Path.GetTempPath(), "rapidocr-" + Guid.NewGuid().ToString("N") + ".nupkg");

        try
        {
            await DownloadFileAsync(
                uri,
                package,
                "onnxruntime",
                completedItems,
                progress,
                cancellationToken).ConfigureAwait(false);

            Directory.CreateDirectory(options.RuntimeDirectory);
            var extracted = await Task.Run(
                () => ExtractRuntime(package, options.RuntimeDirectory),
                cancellationToken).ConfigureAwait(false);
            if (extracted == 0)
            {
                throw new InvalidDataException("ONNX Runtime のパッケージに win-x64 の DLL がありません。");
            }
        }
        finally
        {
            if (File.Exists(package))
            {
                File.Delete(package);
            }
        }
    }

    /// <summary>パッケージから win-x64 のネイティブ DLL を取り出す。</summary>
    /// <param name="package">パッケージのパス。</param>
    /// <param name="directory">取り出すフォルダー。</param>
    /// <returns>取り出した DLL の数。</returns>
    /// <remarks>展開は同期 API のため、呼び出し側が別スレッドで実行する（UI を止めない）。</remarks>
    private static int ExtractRuntime(string package, string directory)
    {
        using var archive = ZipFile.OpenRead(package);
        var extracted = 0;
        foreach (var entry in archive.Entries)
        {
            if (!entry.FullName.StartsWith("runtimes/win-x64/native/", StringComparison.OrdinalIgnoreCase)
                || !entry.Name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            entry.ExtractToFile(Path.Combine(directory, entry.Name), overwrite: true);
            extracted++;
        }

        return extracted;
    }

    /// <summary>使っている ONNX Runtime の版を求める。</summary>
    /// <returns>版（例: <c>1.32.0</c>）。</returns>
    private static string ResolveRuntimeVersion()
    {
        var version = typeof(Microsoft.ML.OnnxRuntime.InferenceSession).Assembly.GetName().Version;
        return version is null
            ? "1.32.0"
            : $"{version.Major}.{version.Minor}.{version.Build}";
    }
}
