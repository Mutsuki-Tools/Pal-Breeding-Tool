using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using PalworldExtractor.Cli.Probe;
using PalworldExtractor.Cli.Steam;

namespace PalworldExtractor.Cli.Cli;

public sealed class CliApp(
    SteamCmdBootstrap steamBootstrap,
    SteamCmdClient steamClient,
    Func<string, string?, string, IAssetArchiveReader> archiveReaderFactory,
    TextWriter stdOut,
    TextWriter stdErr)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public async Task<int> RunAsync(string[] args, CancellationToken cancellationToken = default)
    {
        if (args.Length == 0 || IsHelpFlag(args[0]))
        {
            PrintUsage();
            return 0;
        }

        var command = args[0].ToLowerInvariant();
        if (!TryParseOptions(args.Skip(1).ToArray(), out var options, out var flags, out var parseError))
        {
            stdErr.WriteLine($"參數錯誤：{parseError}");
            PrintUsage();
            return 2;
        }

        if (flags.Contains("--help") || flags.Contains("-h"))
        {
            PrintUsage();
            return 0;
        }

        try
        {
            return command switch
            {
                "build-id" => await RunBuildIdAsync(options, flags, cancellationToken),
                "download" => await RunDownloadAsync(options, flags, cancellationToken),
                "probe" => await RunProbeAsync(options, flags, cancellationToken),
                _ => UnknownCommand(command),
            };
        }
        catch (Exception ex) when (ex is SteamCmdBootstrapException or SteamCmdException or FileNotFoundException or DirectoryNotFoundException or ArgumentException)
        {
            stdErr.WriteLine($"錯誤：{ex.Message}");
            return 1;
        }
    }

    private async Task<int> RunBuildIdAsync(
        Dictionary<string, string> options,
        HashSet<string> flags,
        CancellationToken cancellationToken)
    {
        var cacheDir = ResolveCacheDirectory(options);
        var branch = options.GetValueOrDefault("--branch", "public");
        var steamCmdDir = Path.Combine(cacheDir, "steamcmd");
        var serverDir = Path.Combine(cacheDir, "palworld-server");

        var steamCmdExe = await steamBootstrap.EnsureInstalledAsync(steamCmdDir, cancellationToken);
        var remoteInfo = await steamClient.QueryRemoteBuildInfoAsync(steamCmdExe, branch, cancellationToken: cancellationToken);
        var localBuildId = SteamCmdClient.ReadLocalInstalledBuildId(serverDir);

        if (flags.Contains("--json"))
        {
            var payload = new
            {
                appId = remoteInfo.AppId,
                branch = remoteInfo.Branch,
                remoteBuildId = remoteInfo.BuildId,
                timeUpdatedUnix = remoteInfo.TimeUpdatedUnix,
                localBuildId,
                isUpToDate = string.Equals(remoteInfo.BuildId, localBuildId, StringComparison.Ordinal),
            };
            stdOut.WriteLine(JsonSerializer.Serialize(payload, JsonOptions));
        }
        else
        {
            stdOut.WriteLine($"Steam App ID: {remoteInfo.AppId} ({remoteInfo.Branch})");
            stdOut.WriteLine($"遠端最新 Build ID: {remoteInfo.BuildId}");
            if (remoteInfo.TimeUpdatedUnix.HasValue)
            {
                var updatedUtc = DateTimeOffset.FromUnixTimeSeconds(remoteInfo.TimeUpdatedUnix.Value);
                stdOut.WriteLine($"遠端更新時間 (UTC): {updatedUtc:O}");
            }

            stdOut.WriteLine($"本機快取 Build ID: {localBuildId ?? "(尚未下載)"}");
        }

        return 0;
    }

    private async Task<int> RunDownloadAsync(
        Dictionary<string, string> options,
        HashSet<string> flags,
        CancellationToken cancellationToken)
    {
        var cacheDir = ResolveCacheDirectory(options);
        var steamCmdDir = Path.Combine(cacheDir, "steamcmd");
        var serverDir = Path.Combine(cacheDir, "palworld-server");
        var validate = !flags.Contains("--no-validate");

        stdOut.WriteLine($"SteamCMD 快取目錄: {steamCmdDir}");
        var steamCmdExe = await steamBootstrap.EnsureInstalledAsync(steamCmdDir, cancellationToken);

        stdOut.WriteLine($"開始匿名下載／更新 Palworld Linux Dedicated Server (App {SteamCmdClient.PalworldDedicatedServerAppId}) 至: {serverDir}");
        await steamClient.DownloadOrUpdateServerAsync(
            steamCmdExe,
            serverDir,
            validate: validate,
            onProgressLine: line => stdOut.WriteLine($"[steamcmd] {line}"),
            cancellationToken: cancellationToken);

        var localBuildId = SteamCmdClient.ReadLocalInstalledBuildId(serverDir);
        var paksDir = Path.Combine(serverDir, "Pal", "Content", "Paks");
        stdOut.WriteLine($"下載完成！本機 Build ID: {localBuildId ?? "(未知)"}");
        stdOut.WriteLine($"封裝檔目錄: {paksDir}");
        return 0;
    }

    private async Task<int> RunProbeAsync(
        Dictionary<string, string> options,
        HashSet<string> flags,
        CancellationToken cancellationToken)
    {
        var cacheDir = ResolveCacheDirectory(options);
        var usmapPath = options.GetValueOrDefault("--usmap") ?? options.GetValueOrDefault("--mappings");
        var outputPath = options.GetValueOrDefault("--output", Path.Combine(cacheDir, "probe-report.json"));
        var branch = options.GetValueOrDefault("--branch", "public");

        string pakDir;
        string? buildId = options.GetValueOrDefault("--build-id");

        if (options.TryGetValue("--pak-dir", out var explicitPakDir))
        {
            pakDir = Path.GetFullPath(explicitPakDir);
        }
        else
        {
            var steamCmdDir = Path.Combine(cacheDir, "steamcmd");
            var serverDir = Path.Combine(cacheDir, "palworld-server");
            pakDir = Path.Combine(serverDir, "Pal", "Content", "Paks");

            var skipDownload = flags.Contains("--skip-download") && Directory.Exists(pakDir);
            if (!skipDownload)
            {
                var steamCmdExe = await steamBootstrap.EnsureInstalledAsync(steamCmdDir, cancellationToken);
                var validate = !flags.Contains("--no-validate");
                stdOut.WriteLine($"準備 Palworld Linux Dedicated Server (App {SteamCmdClient.PalworldDedicatedServerAppId})...");
                await steamClient.DownloadOrUpdateServerAsync(
                    steamCmdExe,
                    serverDir,
                    validate: validate,
                    onProgressLine: line => stdOut.WriteLine($"[steamcmd] {line}"),
                    cancellationToken: cancellationToken);

                buildId ??= SteamCmdClient.ReadLocalInstalledBuildId(serverDir);
                if (buildId is null)
                {
                    var remoteInfo = await steamClient.QueryRemoteBuildInfoAsync(steamCmdExe, branch, cancellationToken: cancellationToken);
                    buildId = remoteInfo.BuildId;
                }
            }
            else
            {
                buildId ??= SteamCmdClient.ReadLocalInstalledBuildId(serverDir);
            }
        }

        var nativeLibCacheDir = Path.Combine(cacheDir, "native");
        using var reader = archiveReaderFactory(pakDir, usmapPath, nativeLibCacheDir);
        var report = new ServerProber(reader).Probe(pakDir, buildId);

        var summary = ProbeReportFormatter.FormatTextSummary(report);
        stdOut.WriteLine(summary);

        var fullOutputPath = Path.GetFullPath(outputPath);
        var outputDir = Path.GetDirectoryName(fullOutputPath);
        if (!string.IsNullOrEmpty(outputDir))
        {
            Directory.CreateDirectory(outputDir);
        }

        await File.WriteAllTextAsync(fullOutputPath, ProbeReportFormatter.FormatJson(report), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), cancellationToken);
        stdOut.WriteLine($"機器可讀探測報告已寫入：{fullOutputPath}");

        return 0;
    }

    private int UnknownCommand(string command)
    {
        stdErr.WriteLine($"未知命令：{command}");
        PrintUsage();
        return 2;
    }

    private void PrintUsage()
    {
        stdOut.WriteLine("""
            Palworld Dedicated Server 跨平台資料管線 CLI (.NET 9)

            用法：
              dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- <command> [options]

            命令：
              build-id   引導 SteamCMD 並查詢 Palworld Dedicated Server (2394010) 遠端與本機 Build ID
              download   引導 SteamCMD 並匿名下載／更新 Palworld Linux Dedicated Server 至快取目錄
              probe      掛載 Dedicated Server 封裝檔並輸出結構化探測報告（含文字摘要與 JSON）

            常用參數：
              --cache-dir <dir>   指定本機快取目錄（預設為專案根目錄下的 .cache）
              --pak-dir <dir>     probe 專用：直接指定既有的 Pal/Content/Paks 目錄（略過 SteamCMD）
              --usmap <file>      probe 專用：選填外部 .usmap 映射檔路徑（未指定時驗證無 .usmap 裸讀）
              --output <file>     probe 專用：JSON 探測報告輸出路徑（預設 <cache-dir>/probe-report.json）
              --skip-download     probe 專用：若快取目錄已存在伺服器封裝檔則略過下載更新
              --no-validate       download / probe 專用：更新伺服器時略過 SteamCMD validate 校驗
              --branch <name>     build-id / probe 專用：指定 Steam 分支（預設 public）
              --json              build-id 專用：以 JSON 格式輸出查詢結果
            """);
    }

    private static string ResolveCacheDirectory(Dictionary<string, string> options)
    {
        if (options.TryGetValue("--cache-dir", out var explicitCacheDir))
        {
            return Path.GetFullPath(explicitCacheDir);
        }

        var root = FindGitRoot(Environment.CurrentDirectory) ?? Environment.CurrentDirectory;
        return Path.Combine(root, ".cache");
    }

    private static string? FindGitRoot(string startDirectory)
    {
        var current = new DirectoryInfo(startDirectory);
        while (current is not null)
        {
            if (Directory.Exists(Path.Combine(current.FullName, ".git")) ||
                File.Exists(Path.Combine(current.FullName, ".git")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        return null;
    }

    private static bool IsHelpFlag(string arg) =>
        arg is "--help" or "-h" or "help";

    private static bool TryParseOptions(
        string[] args,
        out Dictionary<string, string> options,
        out HashSet<string> flags,
        out string? error)
    {
        options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        flags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        error = null;

        HashSet<string> booleanFlags = new(StringComparer.OrdinalIgnoreCase)
        {
            "--json",
            "--no-validate",
            "--skip-download",
            "--help",
            "-h",
        };

        for (var i = 0; i < args.Length; i++)
        {
            var token = args[i];
            if (!token.StartsWith('-'))
            {
                error = $"無法識別的位置參數：{token}";
                return false;
            }

            if (booleanFlags.Contains(token))
            {
                flags.Add(token);
                continue;
            }

            if (i + 1 >= args.Length || args[i + 1].StartsWith("--"))
            {
                error = $"參數 {token} 缺少對應的值。";
                return false;
            }

            options[token] = args[++i];
        }

        return true;
    }
}
