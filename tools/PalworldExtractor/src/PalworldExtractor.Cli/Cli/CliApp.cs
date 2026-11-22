using System.Text;
using System.Text.Json;
using PalworldExtractor.Cli.Breeding;
using PalworldExtractor.Cli.Common;
using PalworldExtractor.Cli.Extract;
using PalworldExtractor.Cli.Probe;
using PalworldExtractor.Cli.Steam;
using PalworldExtractor.Cli.Validation;

namespace PalworldExtractor.Cli.Cli;

public sealed class CliApp(
    SteamCmdBootstrap steamBootstrap,
    SteamCmdClient steamClient,
    Func<ArchiveOpenOptions, IAssetArchiveReader> archiveReaderFactory,
    TextWriter stdOut,
    TextWriter stdErr)
{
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
                "extract" => await RunExtractAsync(options, flags, cancellationToken),
                "verify-breeding" => await RunVerifyBreedingAsync(options, flags, cancellationToken),
                _ => UnknownCommand(command),
            };
        }
        catch (Exception ex) when (ex is SteamCmdBootstrapException or SteamCmdException or FileNotFoundException or DirectoryNotFoundException or ArgumentException or InvalidDataException)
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
        var cache = ResolveCacheLayout(options);
        var branch = options.GetValueOrDefault("--branch", "public");

        var steamCmdExe = await steamBootstrap.EnsureInstalledAsync(cache.SteamCmdDirectory, cancellationToken);
        var remoteInfo = await steamClient.QueryRemoteBuildInfoAsync(steamCmdExe, branch, cancellationToken: cancellationToken);
        var localBuildId = SteamCmdClient.ReadLocalInstalledBuildId(cache.ServerDirectory);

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
            stdOut.WriteLine(JsonSerializer.Serialize(payload, JsonDefaults.PrettyUtf8));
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
        var cache = ResolveCacheLayout(options);
        var validate = !flags.Contains("--no-validate");

        stdOut.WriteLine($"SteamCMD 快取目錄: {cache.SteamCmdDirectory}");
        var steamCmdExe = await steamBootstrap.EnsureInstalledAsync(cache.SteamCmdDirectory, cancellationToken);

        stdOut.WriteLine($"開始匿名下載／更新 Palworld Linux Dedicated Server (App {SteamCmdClient.PalworldDedicatedServerAppId}) 至: {cache.ServerDirectory}");
        await steamClient.DownloadOrUpdateServerAsync(
            steamCmdExe,
            cache.ServerDirectory,
            validate: validate,
            onProgressLine: line => stdOut.WriteLine($"[steamcmd] {line}"),
            cancellationToken: cancellationToken);

        var localBuildId = SteamCmdClient.ReadLocalInstalledBuildId(cache.ServerDirectory);
        stdOut.WriteLine($"下載完成！本機 Build ID: {localBuildId ?? "(未知)"}");
        stdOut.WriteLine($"封裝檔目錄: {cache.ServerPaksDirectory}");
        return 0;
    }

    private async Task<int> RunProbeAsync(
        Dictionary<string, string> options,
        HashSet<string> flags,
        CancellationToken cancellationToken)
    {
        var cache = ResolveCacheLayout(options);
        var usmapPath = options.GetValueOrDefault("--usmap") ?? options.GetValueOrDefault("--mappings");
        var outputPath = options.GetValueOrDefault("--output", cache.DefaultProbeReportPath);

        var (pakDir, buildId) = await PrepareServerPaksAsync(cache, options, flags, cancellationToken);

        using var reader = archiveReaderFactory(new ArchiveOpenOptions(pakDir, usmapPath, cache.NativeLibDirectory));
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

    private async Task<int> RunExtractAsync(
        Dictionary<string, string> options,
        HashSet<string> flags,
        CancellationToken cancellationToken)
    {
        var cache = ResolveCacheLayout(options);
        var usmapPath = options.GetValueOrDefault("--usmap") ?? options.GetValueOrDefault("--mappings");
        var outputDir = ResolveDataDirectory(options, "--output-dir");
        var allowRegression = flags.Contains("--allow-regression");
        var gameVersionOverride = options.GetValueOrDefault("--game-version");
        var clientPakDir = options.GetValueOrDefault("--client-pak-dir");

        var (pakDir, buildId) = await PrepareServerPaksAsync(cache, options, flags, cancellationToken);

        using var reader = archiveReaderFactory(new ArchiveOpenOptions(pakDir, usmapPath, cache.NativeLibDirectory));
        using var clientReader = !string.IsNullOrWhiteSpace(clientPakDir)
            ? archiveReaderFactory(new ArchiveOpenOptions(Path.GetFullPath(clientPakDir), usmapPath, cache.NativeLibDirectory))
            : null;
        ILocalizationFallbackProvider? l10nFallback = clientReader is not null
            ? new LocalClientLocalizationFallbackProvider(clientReader)
            : null;

        var dataset = new CoreDataExtractor(reader, l10nFallback).Extract(buildId, gameVersionOverride);

        var publishResult = new AtomicDatasetPublisher().Publish(dataset, outputDir, allowRegression);
        foreach (var warning in publishResult.Warnings)
        {
            stdOut.WriteLine($"警告：{warning}");
        }

        if (!publishResult.Succeeded)
        {
            stdErr.WriteLine("第一層驗證閘門未通過，已中止發布（既有正式輸出未被覆蓋）：");
            foreach (var error in publishResult.Errors)
            {
                stdErr.WriteLine($"  - {error}");
            }

            return 1;
        }

        var manifest = publishResult.Manifest!;
        stdOut.WriteLine($"抽取與第一層驗證完成！已原子性發布至：{outputDir}");
        stdOut.WriteLine($"  Build ID:        {manifest.BuildId ?? "(未指定)"}");
        stdOut.WriteLine($"  遊戲版本:        {manifest.GameVersion ?? "(未偵測)"}");
        stdOut.WriteLine($"  可遊玩帕魯數:    {manifest.Counts["pals"]}（圖鑑 {manifest.Counts["palsInPaldeck"]} / 一般池 {manifest.Counts["palsStandardBreedable"]}）");
        stdOut.WriteLine($"  特殊配種組合數:  {manifest.Counts["uniqueCombos"]}");
        stdOut.WriteLine($"  配種用蛋糕數:    {manifest.Counts["cakes"]}");
        stdOut.WriteLine($"  被動技能數:      {manifest.Counts["passives"]}（支援手術台 {manifest.Counts["passivesSurgerySupported"]}）");
        stdOut.WriteLine($"  主動技能數:      {manifest.Counts["activeSkills"]}（無果實遺傳技 {manifest.Counts["activeSkillsEggOnly"]} / 技能果實 {manifest.Counts["activeSkillsWithFruit"]} / 專屬技 {manifest.Counts["activeSkillsExclusive"]}）");
        stdOut.WriteLine($"  夥伴技能數:      {manifest.Counts["partnerSkills"]}（可騎乘 {manifest.Counts["partnerSkillsMounts"]} / 滑翔傘 {manifest.Counts["partnerSkillsGliders"]}）");
        stdOut.WriteLine($"  帕魯相關道具數:  {manifest.Counts["items"]}（鞍具／裝備科技解鎖 {manifest.Counts["palGearWithTechUnlock"]}）");
        stdOut.WriteLine($"  數值養成與研究:  帕魯之魂 {manifest.Counts["palSoulUpgrades"]} 階 / 信賴度 {manifest.Counts["friendshipRanks"]} 階 / 經驗 {manifest.Counts["expLevels"]} 級 / 研究所 {manifest.Counts["labResearch"]} 項");
        if (manifest.LocalizationSources is { Count: > 0 })
        {
            var localeSummary = string.Join(" / ", manifest.LocalizationSources.Keys
                .OrderBy(k => k, StringComparer.Ordinal)
                .Select(loc => $"{loc}: {manifest.Counts.GetValueOrDefault(CoreSchemaConstants.GetLocaleModuleKey(loc))} 條"));
            stdOut.WriteLine($"  三語本地化:      {localeSummary}");
        }
        foreach (var note in manifest.Notes)
        {
            stdOut.WriteLine($"  備註: {note}");
        }

        return 0;
    }

    private async Task<int> RunVerifyBreedingAsync(
        Dictionary<string, string> options,
        HashSet<string> flags,
        CancellationToken cancellationToken)
    {
        var cache = ResolveCacheLayout(options);
        var dataDir = ResolveDataDirectory(options, "--data-dir");
        var palsPath = Path.Combine(dataDir, AtomicDatasetPublisher.PalsFileName);
        var breedingPath = Path.Combine(dataDir, AtomicDatasetPublisher.BreedingFileName);

        if (!File.Exists(palsPath))
        {
            throw new FileNotFoundException($"找不到帕魯資料檔：{palsPath}（請先執行 extract 命令）", palsPath);
        }

        if (!File.Exists(breedingPath))
        {
            throw new FileNotFoundException($"找不到配種規則檔：{breedingPath}（請先執行 extract 命令）", breedingPath);
        }

        var pals = JsonSerializer.Deserialize<List<PalRecord>>(
            await File.ReadAllTextAsync(palsPath, Encoding.UTF8, cancellationToken),
            JsonDefaults.PrettyUtf8)
            ?? throw new InvalidDataException($"無法反序列化 {palsPath}");

        var breeding = JsonSerializer.Deserialize<BreedingDocument>(
            await File.ReadAllTextAsync(breedingPath, Encoding.UTF8, cancellationToken),
            JsonDefaults.PrettyUtf8)
            ?? throw new InvalidDataException($"無法反序列化 {breedingPath}");

        var goldenPath = await ResolveGoldenBreedingPathAsync(cache, options, flags, cancellationToken);
        var goldenJson = await File.ReadAllTextAsync(goldenPath, Encoding.UTF8, cancellationToken);

        var report = GoldenBreedingVerifier.Verify(pals, breeding, goldenJson);

        if (flags.Contains("--json"))
        {
            stdOut.WriteLine(GoldenBreedingVerifier.FormatJson(report));
        }
        else
        {
            stdOut.WriteLine(GoldenBreedingVerifier.FormatTextSummary(report));
        }

        if (options.TryGetValue("--output", out var outputPath))
        {
            var fullOutput = Path.GetFullPath(outputPath);
            var outDir = Path.GetDirectoryName(fullOutput);
            if (!string.IsNullOrEmpty(outDir))
            {
                Directory.CreateDirectory(outDir);
            }

            await File.WriteAllTextAsync(
                fullOutput,
                GoldenBreedingVerifier.FormatJson(report),
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
                cancellationToken);
            stdOut.WriteLine($"驗證報告 JSON 已寫入：{fullOutput}");
        }

        return report.IsExactMatch ? 0 : 1;
    }

    private async Task<(string PakDir, string? BuildId)> PrepareServerPaksAsync(
        CacheLayout cache,
        Dictionary<string, string> options,
        HashSet<string> flags,
        CancellationToken cancellationToken)
    {
        string? buildId = options.GetValueOrDefault("--build-id");

        if (options.TryGetValue("--pak-dir", out var explicitPakDir))
        {
            return (Path.GetFullPath(explicitPakDir), buildId);
        }

        var pakDir = cache.ServerPaksDirectory;
        var skipDownload = flags.Contains("--skip-download") && Directory.Exists(pakDir);
        if (!skipDownload)
        {
            var steamCmdExe = await steamBootstrap.EnsureInstalledAsync(cache.SteamCmdDirectory, cancellationToken);
            var validate = !flags.Contains("--no-validate");
            stdOut.WriteLine($"準備 Palworld Linux Dedicated Server (App {SteamCmdClient.PalworldDedicatedServerAppId})...");
            await steamClient.DownloadOrUpdateServerAsync(
                steamCmdExe,
                cache.ServerDirectory,
                validate: validate,
                onProgressLine: line => stdOut.WriteLine($"[steamcmd] {line}"),
                cancellationToken: cancellationToken);

            buildId ??= SteamCmdClient.ReadLocalInstalledBuildId(cache.ServerDirectory);
            if (buildId is null)
            {
                var remoteInfo = await steamClient.QueryRemoteBuildInfoAsync(steamCmdExe, cancellationToken: cancellationToken);
                buildId = remoteInfo.BuildId;
            }
        }
        else
        {
            buildId ??= SteamCmdClient.ReadLocalInstalledBuildId(cache.ServerDirectory);
        }

        return (pakDir, buildId);
    }

    private async Task<string> ResolveGoldenBreedingPathAsync(
        CacheLayout cache,
        Dictionary<string, string> options,
        HashSet<string> flags,
        CancellationToken cancellationToken)
    {
        if (options.TryGetValue("--golden", out var explicitGolden))
        {
            var fullPath = Path.GetFullPath(explicitGolden);
            if (!File.Exists(fullPath))
            {
                throw new FileNotFoundException($"找不到指定的黃金基準檔案：{fullPath}", fullPath);
            }

            return fullPath;
        }

        var cachedPath = cache.DefaultGoldenBreedingPath;
        var shouldDownload = flags.Contains("--refresh-golden") || !File.Exists(cachedPath);
        if (shouldDownload)
        {
            var goldenUrl = options.GetValueOrDefault("--golden-url", GoldenBreedingVerifier.DefaultPalCalcBreedingUrl);
            var dir = Path.GetDirectoryName(cachedPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            stdOut.WriteLine($"下載 PalCalc 黃金配種基準：{goldenUrl}");
            using var http = new HttpClient();
            http.DefaultRequestHeaders.UserAgent.ParseAdd("PalworldExtractor/1.0");
            using var response = await http.GetAsync(goldenUrl, cancellationToken);
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            await using var file = File.Create(cachedPath);
            await stream.CopyToAsync(file, cancellationToken);
        }

        return cachedPath;
    }

    private static string ResolveDataDirectory(Dictionary<string, string> options, string optionName)
    {
        if (options.TryGetValue(optionName, out var explicitDir))
        {
            return Path.GetFullPath(explicitDir);
        }

        var root = FindGitRoot(Environment.CurrentDirectory) ?? Environment.CurrentDirectory;
        return Path.Combine(root, "data", "palworld");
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
              build-id         引導 SteamCMD 並查詢 Palworld Dedicated Server (2394010) 遠端與本機 Build ID
              download         引導 SteamCMD 並匿名下載／更新 Palworld Linux Dedicated Server 至快取目錄
              probe            掛載 Dedicated Server 封裝檔並輸出結構化探測報告（含文字摘要與 JSON）
              extract          抽取帕魯、配種／突變／蛋糕、技能／道具、養成公式、取得方式與三語本地化，通過第一層跨表與覆蓋率驗證後原子性發布
              verify-breeding  以內建配種公式求解全配對，並與 tylercamp/palcalc 黃金基準進行交叉驗證

            常用參數：
              --cache-dir <dir>       指定本機快取目錄（預設為專案根目錄下的 .cache）
              --pak-dir <dir>         probe / extract：直接指定既有的 Pal/Content/Paks 目錄（略過 SteamCMD）
              --client-pak-dir <dir>  extract：選填本機官方客戶端 Paks 目錄，作為 ADR-0001 本地化缺漏備援來源
              --usmap <file>       probe / extract：選填外部 .usmap 映射檔路徑（未指定時無 .usmap 裸讀）
              --output <file>      probe / verify-breeding：JSON 報告輸出路徑
              --output-dir <dir>   extract：正式資料庫輸出目錄（預設 <repo-root>/data/palworld）
              --data-dir <dir>     verify-breeding：已發布資料庫目錄（預設 <repo-root>/data/palworld）
              --golden <file>      verify-breeding：本地 PalCalc breeding.json 路徑（省略時自動快取下載）
              --refresh-golden     verify-breeding：強制重新下載最新 PalCalc 黃金基準檔
              --allow-regression   extract：明確允許模組筆數相對前版 manifest 縮減
              --skip-download      probe / extract：若快取目錄已存在伺服器封裝檔則略過下載更新
              --no-validate        download / probe / extract：更新伺服器時略過 SteamCMD validate 校驗
              --branch <name>      build-id：指定 Steam 分支（預設 public）
              --json               build-id / verify-breeding：以 JSON 格式輸出結果
            """);
    }

    private static CacheLayout ResolveCacheLayout(Dictionary<string, string> options)
    {
        if (options.TryGetValue("--cache-dir", out var explicitCacheDir))
        {
            return new CacheLayout(Path.GetFullPath(explicitCacheDir));
        }

        var root = FindGitRoot(Environment.CurrentDirectory) ?? Environment.CurrentDirectory;
        return new CacheLayout(Path.Combine(root, ".cache"));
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
            "--allow-regression",
            "--refresh-golden",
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
