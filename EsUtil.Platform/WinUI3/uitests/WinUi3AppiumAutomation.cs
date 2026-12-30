using System.Diagnostics;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Globalization;

namespace EsUtil.Platform.WinUI3.Tests;

/// <summary>Appium 4 + Wincore で WinUI3 サンプル アプリを起動し操作するテスト ヘルパー。</summary>
internal sealed class WinUi3AppiumAutomation : IAsyncDisposable
{
    private static readonly SemaphoreSlim s_gate = new(1, 1);
    private static Process? s_appiumProcess;
    private static bool s_appiumStartedByThisAssembly;
    private static bool s_wincoreDriverEnsured;
    private readonly HttpClient _client;
    private readonly string _sessionId;
    private readonly Process _appProcess;
    private readonly Semaphore _globalGate;

    private WinUi3AppiumAutomation(HttpClient client, string sessionId, Process appProcess, Semaphore globalGate)
    {
        _client = client;
        _sessionId = sessionId;
        _appProcess = appProcess;
        _globalGate = globalGate;
    }

    /// <summary>サンプル アプリを起動してセッションを作成する。</summary>
    public static async Task<WinUi3AppiumAutomation> CreateAsync(
        string sampleDirectory,
        string executableName)
    {
        await s_gate.WaitAsync();
        var globalGate = new Semaphore(initialCount: 1, maximumCount: 1, "Global\\EsUtil.WinUI3.UiTests.Appium");
        if (!globalGate.WaitOne(TimeSpan.FromMinutes(10)))
        {
            globalGate.Dispose();
            s_gate.Release();
            throw new TimeoutException("WinUI3 UI テストの Appium セッションを直列化できませんでした。");
        }

        try
        {
            var repositoryRoot = FindRepositoryRoot();
            await EnsureAppiumServerAsync(repositoryRoot);

            var executablePath = FindExecutable(repositoryRoot, sampleDirectory, executableName);
            var appProcess = Process.Start(new ProcessStartInfo
            {
                FileName = executablePath,
                WorkingDirectory = Path.GetDirectoryName(executablePath),
                UseShellExecute = true,
            });
            if (appProcess is null)
            {
                throw new InvalidOperationException(
                    $"WinUI3 サンプル アプリ '{executableName}' を起動できませんでした。");
            }

            IntPtr windowHandle = IntPtr.Zero;
            for (var attempt = 0; attempt < 60; attempt++)
            {
                appProcess.Refresh();
                if (appProcess.MainWindowHandle != IntPtr.Zero)
                {
                    windowHandle = appProcess.MainWindowHandle;
                    break;
                }

                if (appProcess.HasExited)
                {
                    throw new InvalidOperationException(
                        $"WinUI3 サンプル アプリ '{executableName}' が起動後に終了しました。 ExitCode={appProcess.ExitCode}");
                }

                await Task.Delay(500);
            }

            if (windowHandle == IntPtr.Zero)
            {
                if (!appProcess.HasExited)
                {
                    appProcess.Kill(entireProcessTree: true);
                }

                throw new InvalidOperationException(
                    $"WinUI3 サンプル アプリ '{executableName}' のウィンドウ ハンドルを取得できませんでした。");
            }

            var client = new HttpClient
            {
                BaseAddress = new Uri("http://127.0.0.1:4723/wd/hub/"),
                Timeout = TimeSpan.FromSeconds(180),
            };

            var capabilities = new
            {
                capabilities = new
                {
                    alwaysMatch = new Dictionary<string, object>
                    {
                        ["platformName"] = "Windows",
                        ["appium:automationName"] = "Wincore",
                        ["appium:deviceName"] = "Windows",
                        ["appium:appTopLevelWindow"] = windowHandle.ToInt64().ToString(CultureInfo.InvariantCulture),
                        ["appium:shouldCloseApp"] = false,
                    },
                    firstMatch = new object[] { new { } },
                },
            };

            using var content = JsonContent.Create(capabilities);
            using var response = await client.PostAsync("session", content);
            var json = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(
                    $"WinUI3 サンプルのセッション作成に失敗しました。 {response.StatusCode} {json}");
            }

            using var document = JsonDocument.Parse(json);
            var sessionId = document.RootElement
                .GetProperty("value")
                .GetProperty("sessionId")
                .GetString();
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                throw new InvalidOperationException("Appium のセッション ID を取得できませんでした。");
            }

            return new WinUi3AppiumAutomation(client, sessionId, appProcess, globalGate);
        }
        catch
        {
            // セッション作成が失敗しても、プロセス間ゲートを確保したまま残さず元の例外を送出する。
            globalGate.Release();
            globalGate.Dispose();
            throw;
        }
        finally
        {
            s_gate.Release();
        }
    }

    /// <summary>ページ ソースを取得する。</summary>
    public async Task<string> GetSourceAsync()
    {
        using var response = await _client.GetAsync($"session/{_sessionId}/source");
        var json = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"WinUI3 サンプルのページ ソース取得に失敗しました。 {response.StatusCode} {json}");
        }

        using var document = JsonDocument.Parse(json);
        return document.RootElement.GetProperty("value").GetString()
            ?? throw new InvalidOperationException("ページ ソースが空です。");
    }

    /// <summary>名前が一致する要素をクリックする。</summary>
    public async Task ClickByNameAsync(string elementName)
    {
        if (string.IsNullOrWhiteSpace(elementName))
        {
            return;
        }

        var findBody = JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["using"] = "xpath",
            ["value"] = "//*[@Name='" + elementName.Replace("'", "&apos;", StringComparison.Ordinal) + "']",
        });

        using var findContent = new StringContent(findBody, Encoding.UTF8, "application/json");
        using var findResponse = await _client.PostAsync($"session/{_sessionId}/element", findContent);
        var findJson = await findResponse.Content.ReadAsStringAsync();
        if (!findResponse.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"要素 '{elementName}' を見つけられませんでした。 {findResponse.StatusCode} {findJson}");
        }

        using var findDocument = JsonDocument.Parse(findJson);
        var elementValue = findDocument.RootElement.GetProperty("value");
        string? elementId = null;
        if (elementValue.ValueKind == JsonValueKind.String)
        {
            elementId = elementValue.GetString();
        }
        else if (elementValue.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in elementValue.EnumerateObject())
            {
                if (property.Name is "ELEMENT" or "element-6066-11e4-a52e-4f735466cecf")
                {
                    elementId = property.Value.GetString();
                    break;
                }
            }
        }

        if (string.IsNullOrWhiteSpace(elementId))
        {
            throw new InvalidOperationException($"要素 '{elementName}' の要素 ID を取得できませんでした。");
        }

        using var clickContent = new StringContent("{}", Encoding.UTF8, "application/json");
        using var clickResponse = await _client.PostAsync(
            $"session/{_sessionId}/element/{elementId}/click",
            clickContent);
        var clickJson = await clickResponse.Content.ReadAsStringAsync();
        if (!clickResponse.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"要素 '{elementName}' をクリックできませんでした。 {clickResponse.StatusCode} {clickJson}");
        }
    }

    /// <summary>セッションを削除し、サンプル アプリを終了する。</summary>
    public async ValueTask DisposeAsync()
    {
        await s_gate.WaitAsync();
        try
        {
            using var response = await _client.DeleteAsync($"session/{_sessionId}");
            _ = await response.Content.ReadAsStringAsync();
            _client.Dispose();

            if (!_appProcess.HasExited)
            {
                _appProcess.Kill(entireProcessTree: true);
            }

            if (s_appiumStartedByThisAssembly)
            {
                StopAppiumServer();
            }
        }
        finally
        {
            _globalGate.Release();
            _globalGate.Dispose();
            s_gate.Release();
        }
    }

    private static DirectoryInfo FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "EsUtil.slnx"))
                && File.Exists(Path.Combine(directory.FullName, "EsUtil.Ui.WinUI3.slnx")))
            {
                return directory;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("EsUtil のリポジトリ ルートを特定できませんでした。");
    }

    private static string FindExecutable(
        DirectoryInfo repositoryRoot,
        string sampleDirectory,
        string executableName)
    {
        var directory = Path.Combine(repositoryRoot.FullName, sampleDirectory);
        var matches = Directory
            .EnumerateFiles(directory, executableName, SearchOption.AllDirectories)
            .Where(path => path.Contains("\\bin\\", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(path =>
                path.Contains(
                    AppContext.BaseDirectory.Contains("\\Release\\", StringComparison.OrdinalIgnoreCase)
                        ? "\\bin\\Release\\"
                        : "\\bin\\Debug\\",
                    StringComparison.OrdinalIgnoreCase))
            .ToArray();

        if (matches.Length > 0)
        {
            return matches[0];
        }

        throw new InvalidOperationException(
            $"サンプル アプリ '{executableName}' が見つかりません。 ビルドを実行してください。");
    }

    private static async Task EnsureAppiumServerAsync(DirectoryInfo repositoryRoot)
    {
        if (await IsAppiumReadyAsync())
        {
            return;
        }

        await EnsureWincoreDriverAsync(repositoryRoot);
        var npx = ResolveNpxCommand();

        s_appiumProcess = Process.Start(new ProcessStartInfo
        {
            FileName = npx,
            WorkingDirectory = repositoryRoot.FullName,
            UseShellExecute = false,
            CreateNoWindow = true,
            ArgumentList =
            {
                "--yes",
                "appium@4.2.0",
                "--port",
                "4723",
                "--base-path",
                "/wd/hub",
            },
        });
        if (s_appiumProcess is null)
        {
            throw new InvalidOperationException("Appium サーバー プロセスを起動できませんでした。");
        }

        s_appiumStartedByThisAssembly = true;
        for (var attempt = 0; attempt < 60; attempt++)
        {
            if (await IsAppiumReadyAsync())
            {
                return;
            }

            if (s_appiumProcess.HasExited)
            {
                throw new InvalidOperationException(
                    $"Appium サーバーが終了しました。 ExitCode={s_appiumProcess.ExitCode}");
            }

            await Task.Delay(500);
        }

        throw new InvalidOperationException("Appium サーバーが 30 秒以内に起動しませんでした。");
    }

    private static async Task EnsureWincoreDriverAsync(DirectoryInfo repositoryRoot)
    {
        if (s_wincoreDriverEnsured)
        {
            return;
        }

        var npx = ResolveNpxCommand();

        using var listProcess = Process.Start(new ProcessStartInfo
        {
            FileName = npx,
            WorkingDirectory = repositoryRoot.FullName,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            ArgumentList =
            {
                "--yes",
                "appium@4.2.0",
                "driver",
                "list",
                "--installed",
            },
        });
        if (listProcess is not null)
        {
            var listOutput = listProcess.StandardOutput.ReadToEndAsync();
            var listError = listProcess.StandardError.ReadToEndAsync();
            await listProcess.WaitForExitAsync();
            var installed = await listOutput;
            _ = await listError;
            if (installed.Contains("wincore@", StringComparison.OrdinalIgnoreCase))
            {
                s_wincoreDriverEnsured = true;
                return;
            }
        }

        using var process = Process.Start(new ProcessStartInfo
        {
            FileName = npx,
            WorkingDirectory = repositoryRoot.FullName,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            ArgumentList =
            {
                "--yes",
                "appium@4.2.0",
                "driver",
                "install",
                "wincore",
            },
        });
        if (process is null)
        {
            throw new InvalidOperationException("Appium Wincore ドライバーの導入プロセスを起動できませんでした。");
        }

        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        var output = await stdout;
        var error = await stderr;
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"Appium Wincore ドライバーの導入に失敗しました。 ExitCode={process.ExitCode}\n{output}\n{error}");
        }

        s_wincoreDriverEnsured = true;
    }

    private static async Task<bool> IsAppiumReadyAsync()
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
            using var response = await client.GetAsync("http://127.0.0.1:4723/wd/hub/status");
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException)
        {
            // Appium サーバーが起動前・停止中なら未準備として次の起動処理へ進む。
            return false;
        }
        catch (TaskCanceledException)
        {
            // 応答期限内にサーバーが返答しなければ未準備として次の起動処理へ進む。
            return false;
        }
    }

    private static string ResolveNpxCommand()
    {
        var candidates = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "nodejs", "npx.cmd"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "nodejs", "npx.cmd"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "npm", "npx.cmd"),
        };

        foreach (var candidate in candidates)
        {
            if (!string.IsNullOrWhiteSpace(candidate) && File.Exists(candidate))
            {
                return candidate;
            }
        }

        return "npx.cmd";
    }

    private static void StopAppiumServer()
    {
        if (s_appiumProcess is null)
        {
            s_appiumStartedByThisAssembly = false;
            return;
        }

        if (!s_appiumProcess.HasExited)
        {
            s_appiumProcess.Kill(entireProcessTree: true);
        }

        s_appiumProcess.Dispose();
        s_appiumProcess = null;
        s_appiumStartedByThisAssembly = false;
    }
}
