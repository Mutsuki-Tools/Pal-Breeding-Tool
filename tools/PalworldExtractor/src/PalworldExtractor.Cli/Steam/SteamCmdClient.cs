namespace PalworldExtractor.Cli.Steam;

public sealed class SteamCmdException(string message) : Exception(message);

public sealed record SteamBuildInfo(
    string AppId,
    string Branch,
    string BuildId,
    long? TimeUpdatedUnix);

public sealed class SteamCmdClient(IProcessRunner processRunner)
{
    public const string PalworldDedicatedServerAppId = "2394010";

    public async Task<SteamBuildInfo> QueryRemoteBuildInfoAsync(
        string steamCmdExecutablePath,
        string branch = "public",
        Action<string>? onProgressLine = null,
        CancellationToken cancellationToken = default)
    {
        string[] args =
        [
            "+login", "anonymous",
            "+app_info_update", "1",
            "+app_info_print", PalworldDedicatedServerAppId,
            "+quit",
        ];

        var workingDir = Path.GetDirectoryName(steamCmdExecutablePath);
        ProcessRunResult result = await processRunner.RunAsync(
            steamCmdExecutablePath,
            args,
            workingDir,
            onProgressLine,
            cancellationToken);

        var root = SteamVdfParser.ParseRootBlock(result.StandardOutput, PalworldDedicatedServerAppId);
        // On a brand-new SteamCMD install, the first run may self-update or need a second app_info_print call.
        if (root is null && (result.ExitCode == 0 || result.ExitCode == 7))
        {
            result = await processRunner.RunAsync(
                steamCmdExecutablePath,
                args,
                workingDir,
                onProgressLine,
                cancellationToken);
            root = SteamVdfParser.ParseRootBlock(result.StandardOutput, PalworldDedicatedServerAppId);
        }

        if (root is null)
        {
            throw new SteamCmdException(
                $"無法從 SteamCMD 輸出解析 App {PalworldDedicatedServerAppId} 的版本資訊（ExitCode={result.ExitCode}）。" +
                $"\nStderr: {result.StandardError.Trim()}");
        }

        var branchNode = root.GetObject("depots")?.GetObject("branches")?.GetObject(branch);
        var buildId = branchNode?.GetString("buildid");
        if (string.IsNullOrWhiteSpace(buildId))
        {
            throw new SteamCmdException(
                $"App {PalworldDedicatedServerAppId} 的分支 '{branch}' 中找不到 buildid。");
        }

        long? timeUpdated = long.TryParse(branchNode?.GetString("timeupdated"), out var parsedTime)
            ? parsedTime
            : null;

        return new SteamBuildInfo(PalworldDedicatedServerAppId, branch, buildId, timeUpdated);
    }

    public async Task DownloadOrUpdateServerAsync(
        string steamCmdExecutablePath,
        string serverInstallDirectory,
        bool validate = true,
        string branch = "public",
        Action<string>? onProgressLine = null,
        CancellationToken cancellationToken = default)
    {
        var fullServerDir = Path.GetFullPath(serverInstallDirectory);
        Directory.CreateDirectory(fullServerDir);

        var args = new List<string>
        {
            "+@sSteamCmdForcePlatformType", "linux",
            "+force_install_dir", fullServerDir,
            "+login", "anonymous",
            "+app_update", PalworldDedicatedServerAppId,
        };

        if (!string.IsNullOrWhiteSpace(branch) &&
            !branch.Equals("public", StringComparison.OrdinalIgnoreCase))
        {
            args.Add("-beta");
            args.Add(branch);
        }

        if (validate)
        {
            args.Add("validate");
        }

        args.Add("+quit");

        var workingDir = Path.GetDirectoryName(steamCmdExecutablePath);
        var result = await processRunner.RunAsync(
            steamCmdExecutablePath,
            args,
            workingDir,
            onProgressLine,
            cancellationToken);

        // SteamCMD returns exit code 7 on first-run self-update before applying commands; retry once.
        if (result.ExitCode == 7)
        {
            result = await processRunner.RunAsync(
                steamCmdExecutablePath,
                args,
                workingDir,
                onProgressLine,
                cancellationToken);
        }

        if (result.ExitCode != 0)
        {
            throw new SteamCmdException(
                $"下載／更新 Palworld Dedicated Server（App {PalworldDedicatedServerAppId}）失敗（ExitCode={result.ExitCode}）。" +
                $"\nStderr: {result.StandardError.Trim()}");
        }
    }

    public static string? ReadLocalInstalledBuildId(string serverInstallDirectory)
    {
        var manifestPath = Path.Combine(serverInstallDirectory, "steamapps", $"appmanifest_{PalworldDedicatedServerAppId}.acf");
        if (!File.Exists(manifestPath))
        {
            return null;
        }

        var content = File.ReadAllText(manifestPath);
        var appState = SteamVdfParser.ParseRootBlock(content, "AppState");
        return appState?.GetString("buildid");
    }
}
