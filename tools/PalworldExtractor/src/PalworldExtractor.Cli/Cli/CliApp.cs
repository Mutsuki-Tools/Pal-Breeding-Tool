using System.Text;
using System.Text.Json;
using PalworldExtractor.Cli.Assets;
using PalworldExtractor.Cli.Breeding;
using PalworldExtractor.Cli.Common;
using PalworldExtractor.Cli.Extract;
using PalworldExtractor.Cli.Interpret;
using PalworldExtractor.Cli.Probe;
using PalworldExtractor.Cli.Steam;
using PalworldExtractor.Cli.Unpack;
using PalworldExtractor.Cli.Validation;

namespace PalworldExtractor.Cli.Cli;

public sealed class CliApp(
    SteamCmdBootstrap steamBootstrap,
    SteamCmdClient steamClient,
    Func<ArchiveOpenOptions, IAssetArchiveReader> archiveReaderFactory,
    TextWriter stdOut,
    TextWriter stdErr,
    IHttpAssetFetcher? assetFetcher = null,
    UnpackServices? unpackServices = null,
    InterpretRunner? interpretRunner = null)
{
    private readonly IHttpAssetFetcher _assetFetcher = assetFetcher ?? new HttpAssetFetcher();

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
                "sync" => await RunSyncAsync(options, flags, cancellationToken),
                "unpack" => RunUnpack(options, flags),
                "interpret" => RunInterpret(options, flags),
                _ => UnknownCommand(command),
            };
        }
        catch (Exception ex) when (ex is SteamCmdBootstrapException or SteamCmdException or FileNotFoundException or DirectoryNotFoundException or ArgumentException or InvalidDataException or HttpRequestException)
        {
            stdErr.WriteLine($"錯誤：{ex.Message}");
            return 1;
        }
    }

    private int RunInterpret(Dictionary<string, string> options, HashSet<string> flags)
    {
        var repoRoot = options.TryGetValue("--repo-root", out var explicitRoot)
            ? Path.GetFullPath(explicitRoot)
            : FindGitRoot(Environment.CurrentDirectory) ?? Environment.CurrentDirectory;
        var interpretOptions = new InterpretOptions(
            CacheDirectory: options.TryGetValue("--cache-dir", out var cache) ? Path.GetFullPath(cache) : Path.Combine(repoRoot, ".cache"),
            OutputDirectory: options.TryGetValue("--output-dir", out var output) ? Path.GetFullPath(output) : Path.Combine(repoRoot, "data", "palworld"),
            AllowRegression: flags.Contains("--allow-regression"));
        return (interpretRunner ?? InterpretRunner.CreateDefault(stdOut, stdErr)).Run(interpretOptions);
    }

    private int RunUnpack(Dictionary<string, string> options, HashSet<string> flags)
    {
        var repoRoot = options.TryGetValue("--repo-root", out var explicitRoot)
            ? Path.GetFullPath(explicitRoot)
            : FindGitRoot(Environment.CurrentDirectory) ?? Environment.CurrentDirectory;
        var cacheDir = options.TryGetValue("--cache-dir", out var cache) ? Path.GetFullPath(cache) : Path.Combine(repoRoot, ".cache");
        var unpackOptions = new UnpackOptions(
            RepoRoot: repoRoot,
            CacheDirectory: cacheDir,
            ToolsDirectory: options.TryGetValue("--tools-dir", out var tools) ? Path.GetFullPath(tools) : Path.Combine(repoRoot, ".extractor"),
            ListPath: options.TryGetValue("--list", out var list) ? Path.GetFullPath(list) : Path.Combine(repoRoot, "tools", "PalworldExtractor", "unpack-list.json"),
            GamePathsConfigPath: options.TryGetValue("--game-paths", out var gamePaths) ? Path.GetFullPath(gamePaths) : Path.Combine(repoRoot, "game-paths.local.json"),
            CliOptions: options,
            Ue4ssDirectory: options.TryGetValue("--ue4ss-dir", out var ue4ss) ? Path.GetFullPath(ue4ss) : Path.Combine(cacheDir, "ue4ss"),
            GhidraDirectory: options.GetValueOrDefault(GhidraLocator.CliOption),
            JavaHome: options.GetValueOrDefault(JdkLocator.CliOption),
            GhidraMaxMemory: options.GetValueOrDefault("--ghidra-max-mem", "8G"),
            Force: flags.Contains("--force"));

        var runner = new UnpackRunner(archiveReaderFactory, unpackServices ?? UnpackServices.CreateDefault(), stdOut, stdErr);
        return runner.Run(unpackOptions);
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
        var branch = options.GetValueOrDefault("--branch", "public");

        stdOut.WriteLine($"SteamCMD 快取目錄: {cache.SteamCmdDirectory}");
        var steamCmdExe = await steamBootstrap.EnsureInstalledAsync(cache.SteamCmdDirectory, cancellationToken);

        stdOut.WriteLine($"開始匿名下載／更新 Palworld Linux Dedicated Server (App {SteamCmdClient.PalworldDedicatedServerAppId}, branch: {branch}) 至: {cache.ServerDirectory}");
        await steamClient.DownloadOrUpdateServerAsync(
            steamCmdExe,
            cache.ServerDirectory,
            validate: validate,
            branch: branch,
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

        using var reader = archiveReaderFactory(new ArchiveOpenOptions(pakDir, usmapPath, ResolveToolsLayout(options).NativeLibDirectory));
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
        var iconOptions = ParseIconOptions(options, flags, clientPakDir, defaultMode: PalIconSourceMode.None);

        var (pakDir, buildId) = await PrepareServerPaksAsync(cache, options, flags, cancellationToken);

        var (dataset, iconBundle) = await ExtractWithOptionalIconsAsync(
            pakDir,
            buildId,
            gameVersionOverride,
            usmapPath,
            clientPakDir,
            cache,
            ResolveToolsLayout(options),
            iconOptions,
            jsonOutput: false,
            cancellationToken);

        var publishResult = new AtomicDatasetPublisher().Publish(
            dataset,
            outputDir,
            allowRegression,
            iconAssets: iconBundle);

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

        PrintDatasetPublishSummary(publishResult.Manifest!, outputDir);
        return 0;
    }

    private async Task<int> RunSyncAsync(
        Dictionary<string, string> options,
        HashSet<string> flags,
        CancellationToken cancellationToken)
    {
        var cache = ResolveCacheLayout(options);
        var outputDir = ResolveDataDirectory(options, "--output-dir");
        var branch = options.GetValueOrDefault("--branch", "public");
        var force = flags.Contains("--force");
        var allowRegression = flags.Contains("--allow-regression");
        var skipDownload = flags.Contains("--skip-download");
        var skipGoldenVerify = flags.Contains("--skip-golden-verify");
        var jsonOutput = flags.Contains("--json");
        var usmapPath = options.GetValueOrDefault("--usmap") ?? options.GetValueOrDefault("--mappings");
        var clientPakDir = options.GetValueOrDefault("--client-pak-dir");
        var gameVersionOverride = options.GetValueOrDefault("--game-version");
        var iconOptions = ParseIconOptions(options, flags, clientPakDir, defaultMode: PalIconSourceMode.Auto);

        if (!AtomicDatasetPublisher.TryReadPublishedManifest(outputDir, out var existingManifest, out var readError))
        {
            stdErr.WriteLine($"錯誤：{readError}");
            return 1;
        }

        string pakDir;
        string? targetBuildId;
        string? steamCmdExe = null;

        if (options.TryGetValue("--pak-dir", out var explicitPakDir))
        {
            pakDir = Path.GetFullPath(explicitPakDir);
            // Do not fall back to .cache/palworld-server Build ID when an explicit external --pak-dir is provided without --build-id.
            targetBuildId = options.GetValueOrDefault("--build-id");
        }
        else
        {
            WriteProgress($"[1/5] 檢查遠端 Steam Build ID（App {SteamCmdClient.PalworldDedicatedServerAppId}, branch: {branch}）...", jsonOutput);
            steamCmdExe = await steamBootstrap.EnsureInstalledAsync(cache.SteamCmdDirectory, cancellationToken);
            var remoteInfo = await steamClient.QueryRemoteBuildInfoAsync(steamCmdExe, branch, cancellationToken: cancellationToken);
            targetBuildId = remoteInfo.BuildId;
            pakDir = cache.ServerPaksDirectory;
        }

        var publishedBuildId = existingManifest?.BuildId;
        if (!force &&
            !string.IsNullOrWhiteSpace(publishedBuildId) &&
            !string.IsNullOrWhiteSpace(targetBuildId) &&
            string.Equals(publishedBuildId, targetBuildId, StringComparison.Ordinal))
        {
            if (jsonOutput)
            {
                var skippedPayload = new
                {
                    status = "skipped",
                    reason = "build_id_unchanged",
                    publishedBuildId,
                    remoteBuildId = targetBuildId,
                    outputDir,
                };
                stdOut.WriteLine(JsonSerializer.Serialize(skippedPayload, JsonDefaults.PrettyUtf8));
            }
            else
            {
                stdOut.WriteLine($"已發布版本（Build ID: {publishedBuildId}）與遠端最新建置相同，已略過下載與重建（若要強制重建請加上 --force）。");
            }

            return 0;
        }

        // Step 2: Download / update Dedicated Server (when not using explicit --pak-dir)
        if (!options.ContainsKey("--pak-dir"))
        {
            var localCachedBuildId = SteamCmdClient.ReadLocalInstalledBuildId(cache.ServerDirectory);
            var hasCachedPaks = Directory.Exists(pakDir);
            var cacheAlreadyMatchesTarget = hasCachedPaks &&
                !string.IsNullOrWhiteSpace(localCachedBuildId) &&
                string.Equals(localCachedBuildId, targetBuildId, StringComparison.Ordinal);

            if (skipDownload && hasCachedPaks)
            {
                WriteProgress($"[2/5] 已指定 --skip-download，直接使用本機伺服器快取：{pakDir}", jsonOutput);
            }
            else if (cacheAlreadyMatchesTarget)
            {
                WriteProgress($"[2/5] 本機伺服器快取已為目標 Build ID（{localCachedBuildId}），略過重複下載。", jsonOutput);
            }
            else
            {
                var validate = !flags.Contains("--no-validate");
                WriteProgress($"[2/5] 下載／更新 Palworld Linux Dedicated Server（branch: {branch}, 目標 Build ID: {targetBuildId ?? "latest"}）...", jsonOutput);
                await steamClient.DownloadOrUpdateServerAsync(
                    steamCmdExe!,
                    cache.ServerDirectory,
                    validate: validate,
                    branch: branch,
                    onProgressLine: line => WriteProgress($"[steamcmd] {line}", jsonOutput),
                    cancellationToken: cancellationToken);
                targetBuildId ??= SteamCmdClient.ReadLocalInstalledBuildId(cache.ServerDirectory);
            }
        }
        else
        {
            WriteProgress($"[2/5] 使用指定封裝檔目錄：{pakDir}（Build ID: {targetBuildId ?? "(未指定)"}）", jsonOutput);
        }

        // Step 3: Extract all modules + pluggable Pal icons
        WriteProgress("[3/5] 掛載伺服器封裝檔並抽取全模組資料...", jsonOutput);
        var (dataset, iconBundle) = await ExtractWithOptionalIconsAsync(
            pakDir,
            targetBuildId,
            gameVersionOverride,
            usmapPath,
            clientPakDir,
            cache,
            ResolveToolsLayout(options),
            iconOptions,
            jsonOutput,
            cancellationToken);

        // Step 4: Dual-layer validation gates BEFORE touching any published files
        WriteProgress("[4/5] 執行第一層驗證閘門（結構、跨表參照、三語本地化、頭像覆蓋率與退化防線）...", jsonOutput);
        var layer1 = DatasetValidator.Validate(dataset, existingManifest, allowRegression, iconBundle);
        foreach (var warning in layer1.Warnings)
        {
            WriteProgress($"警告：{warning}", jsonOutput);
        }

        if (!layer1.IsValid)
        {
            stdErr.WriteLine("第一層驗證閘門未通過，已中止發布（既有正式輸出與頭像未被覆蓋）：");
            foreach (var error in layer1.Errors)
            {
                stdErr.WriteLine($"  - {error}");
            }

            return 1;
        }

        GoldenVerificationReport? goldenReport = null;
        if (!skipGoldenVerify)
        {
            WriteProgress("[4/5] 執行第二層配種公式黃金交叉驗證（vs tylercamp/palcalc）...", jsonOutput);
            var goldenPath = await ResolveGoldenBreedingPathAsync(cache, options, flags, jsonOutput, cancellationToken);
            var goldenJson = await File.ReadAllTextAsync(goldenPath, Encoding.UTF8, cancellationToken);
            goldenReport = GoldenBreedingVerifier.Verify(dataset.Pals, dataset.Breeding, goldenJson);

            if (!goldenReport.IsExactMatch)
            {
                stdErr.WriteLine("第二層配種公式黃金驗證閘門未通過，已中止發布（既有正式輸出與頭像未被覆蓋）：");
                stdErr.WriteLine(GoldenBreedingVerifier.FormatTextSummary(goldenReport));
                return 1;
            }
        }
        else
        {
            WriteProgress("[4/5] 警告：已指定 --skip-golden-verify，略過第二層配種公式黃金交叉驗證。", jsonOutput);
        }

        // Step 5: Atomic publish (JSON + l10n + icons together)
        WriteProgress($"[5/5] 通過雙層驗證閘門，原子性發布至：{outputDir}...", jsonOutput);
        var publishResult = new AtomicDatasetPublisher().Publish(
            dataset,
            outputDir,
            allowRegression,
            iconAssets: iconBundle);

        if (!publishResult.Succeeded)
        {
            stdErr.WriteLine("原子性發布失敗（既有正式輸出與頭像未被覆蓋）：");
            foreach (var error in publishResult.Errors)
            {
                stdErr.WriteLine($"  - {error}");
            }

            return 1;
        }

        var manifest = publishResult.Manifest!;
        if (jsonOutput)
        {
            var payload = new
            {
                status = "synced",
                forced = force,
                buildId = manifest.BuildId,
                gameVersion = manifest.GameVersion,
                outputDir,
                counts = manifest.Counts,
                assets = manifest.Assets,
                goldenVerification = goldenReport is null
                    ? null
                    : new
                    {
                        matchedPairs = goldenReport.MatchedPairCount,
                        totalPairs = goldenReport.CalculatedPairCount,
                        matchPercentage = goldenReport.MatchPercentage,
                        isExactMatch = goldenReport.IsExactMatch,
                    },
                warnings = publishResult.Warnings,
            };
            stdOut.WriteLine(JsonSerializer.Serialize(payload, JsonDefaults.PrettyUtf8));
        }
        else
        {
            PrintDatasetPublishSummary(manifest, outputDir);
            if (goldenReport is not null)
            {
                stdOut.WriteLine($"  第二層黃金驗證:  PASS ({goldenReport.MatchedPairCount:N0} / {goldenReport.CalculatedPairCount:N0}, {goldenReport.MatchPercentage:F2}%)");
            }
        }

        return 0;
    }

    private async Task<(ExtractedCoreDataset Dataset, PalIconAssetBundle? IconBundle)> ExtractWithOptionalIconsAsync(
        string pakDir,
        string? buildId,
        string? gameVersionOverride,
        string? usmapPath,
        string? clientPakDir,
        CacheLayout cache,
        ToolsLayout tools,
        IconSyncOptions iconOptions,
        bool jsonOutput,
        CancellationToken cancellationToken)
    {
        using var reader = archiveReaderFactory(new ArchiveOpenOptions(pakDir, usmapPath, tools.NativeLibDirectory));
        using var clientReader = !string.IsNullOrWhiteSpace(clientPakDir)
            ? archiveReaderFactory(new ArchiveOpenOptions(Path.GetFullPath(clientPakDir), usmapPath, tools.NativeLibDirectory))
            : null;
        ILocalizationFallbackProvider? l10nFallback = clientReader is not null
            ? new LocalClientLocalizationFallbackProvider(clientReader)
            : null;

        var dataset = new CoreDataExtractor(reader, l10nFallback).Extract(buildId, gameVersionOverride);

        PalIconAssetBundle? iconBundle = null;
        var iconProvider = CreateIconProvider(iconOptions, cache, clientReader);
        if (iconProvider is not null)
        {
            WriteProgress($"[3/5] 同步與最佳化帕魯頭像（來源：{iconProvider.SourceName}，授權：{iconProvider.LicenseId}）...", jsonOutput);
            iconBundle = await PalIconProcessor.ProcessAsync(
                iconProvider,
                CreateIconLookupContext(dataset),
                maxSize: iconOptions.MaxSize,
                cancellationToken: cancellationToken);
        }

        return (dataset, iconBundle);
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
            throw new FileNotFoundException($"找不到帕魯資料檔：{palsPath}（請先執行 extract 或 sync 命令）", palsPath);
        }

        if (!File.Exists(breedingPath))
        {
            throw new FileNotFoundException($"找不到配種規則檔：{breedingPath}（請先執行 extract 或 sync 命令）", breedingPath);
        }

        var pals = JsonSerializer.Deserialize<List<PalRecord>>(
            await File.ReadAllTextAsync(palsPath, Encoding.UTF8, cancellationToken),
            JsonDefaults.PrettyUtf8)
            ?? throw new InvalidDataException($"無法反序列化 {palsPath}");

        var breeding = JsonSerializer.Deserialize<BreedingDocument>(
            await File.ReadAllTextAsync(breedingPath, Encoding.UTF8, cancellationToken),
            JsonDefaults.PrettyUtf8)
            ?? throw new InvalidDataException($"無法反序列化 {breedingPath}");

        var goldenPath = await ResolveGoldenBreedingPathAsync(cache, options, flags, flags.Contains("--json"), cancellationToken);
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

    private void PrintDatasetPublishSummary(ManifestDocument manifest, string outputDir)
    {
        stdOut.WriteLine($"抽取與驗證完成！已原子性發布至：{outputDir}");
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

        if (manifest.Assets?.PalIcons is { } palIcons)
        {
            var totalKb = palIcons.TotalBytes / 1024.0;
            stdOut.WriteLine($"  帕魯頭像資產:    {palIcons.Count}/{palIcons.ExpectedCount} ({palIcons.CoveragePercent:F2}%, {palIcons.Format.ToUpperInvariant()}, {totalKb:F1} KB) — {palIcons.Source} [{palIcons.License}]");
        }

        foreach (var note in manifest.Notes)
        {
            stdOut.WriteLine($"  備註: {note}");
        }
    }

    private void WriteProgress(string message, bool jsonOutput)
    {
        if (!jsonOutput)
        {
            stdOut.WriteLine(message);
        }
    }

    private static PalIconLookupContext CreateIconLookupContext(ExtractedCoreDataset dataset) =>
        new(
            dataset.Pals,
            dataset.Localizations,
            dataset.PalIconAssetPaths ?? new Dictionary<string, string>(StringComparer.Ordinal));

    private static int ParseIconMaxSize(Dictionary<string, string> options)
    {
        if (!options.TryGetValue("--icon-max-size", out var raw))
        {
            return PalIconProcessor.DefaultMaxSize;
        }

        if (!int.TryParse(raw, out var parsed) || parsed <= 0)
        {
            throw new ArgumentException($"--icon-max-size 必須為正整數（實際：{raw}）。");
        }

        return parsed;
    }

    private enum PalIconSourceMode
    {
        Auto,
        Client,
        Dir,
        None,
    }

    private sealed record IconSyncOptions(
        PalIconSourceMode Mode,
        int MaxSize,
        string? IconDirectory,
        string SourceName,
        string LicenseId);

    private static IconSyncOptions ParseIconOptions(
        Dictionary<string, string> options,
        HashSet<string> flags,
        string? clientPakDir,
        PalIconSourceMode defaultMode)
    {
        var maxSize = ParseIconMaxSize(options);
        var mode = defaultMode;
        if (options.TryGetValue("--icon-source", out var rawMode))
        {
            mode = rawMode.ToLowerInvariant() switch
            {
                "auto" => PalIconSourceMode.Auto,
                "client" => PalIconSourceMode.Client,
                "dir" => PalIconSourceMode.Dir,
                "none" => PalIconSourceMode.None,
                _ => throw new ArgumentException($"不支援的 --icon-source 來源：{rawMode}（支援值：auto、client、dir、none；palcalc 已依 D21 移除）。"),
            };
        }

        if (mode == PalIconSourceMode.Client && string.IsNullOrWhiteSpace(clientPakDir))
        {
            throw new ArgumentException("使用 --icon-source client 時必須同時指定 --client-pak-dir <dir>。");
        }

        string? iconDir = null;
        if (mode == PalIconSourceMode.Dir)
        {
            if (!options.TryGetValue("--icon-dir", out var rawDir) || string.IsNullOrWhiteSpace(rawDir))
            {
                throw new ArgumentException("使用 --icon-source dir 時必須同時指定 --icon-dir <dir>。");
            }

            iconDir = Path.GetFullPath(rawDir);
        }

        return new IconSyncOptions(
            Mode: mode,
            MaxSize: maxSize,
            IconDirectory: iconDir,
            SourceName: options.GetValueOrDefault("--icon-source-name", "Local Icon Directory"),
            LicenseId: options.GetValueOrDefault("--icon-license", "Official-Local-Client"));
    }

    private IPalIconSourceProvider? CreateIconProvider(
        IconSyncOptions iconOptions,
        CacheLayout cache,
        IAssetArchiveReader? clientReader)
    {
        var effectiveMode = iconOptions.Mode == PalIconSourceMode.Auto
            ? (clientReader is not null ? PalIconSourceMode.Client : PalIconSourceMode.None)
            : iconOptions.Mode;

        return effectiveMode switch
        {
            PalIconSourceMode.None => null,
            PalIconSourceMode.Client => new LocalClientPalIconSourceProvider(clientReader!),
            PalIconSourceMode.Dir => new DirectoryPalIconSourceProvider(
                iconOptions.IconDirectory!,
                sourceName: iconOptions.SourceName,
                licenseId: iconOptions.LicenseId),
            _ => throw new ArgumentOutOfRangeException(nameof(iconOptions), $"不支援的頭像來源模式：{effectiveMode}"),
        };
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
        bool jsonOutput,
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

            WriteProgress($"下載 PalCalc 黃金配種基準：{goldenUrl}", jsonOutput);
            var bytes = await _assetFetcher.FetchBytesAsync(goldenUrl, cancellationToken);
            if (bytes is not { Length: > 0 })
            {
                throw new InvalidDataException($"無法下載 PalCalc 黃金配種基準：{goldenUrl}");
            }

            var tempPath = $"{cachedPath}.{Guid.NewGuid():N}.tmp";
            await File.WriteAllBytesAsync(tempPath, bytes, cancellationToken);
            File.Move(tempPath, cachedPath, overwrite: true);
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
              sync             一鍵跨平台總管線：檢查 Steam Build ID（相同即略過）→ 下載／更新 Server → 全模組抽取 → 頭像補齊 → 雙層驗證閘門 → 原子性發布
              build-id         引導 SteamCMD 並查詢 Palworld Dedicated Server (2394010) 遠端與本機 Build ID
              download         引導 SteamCMD 並匿名下載／更新 Palworld Linux Dedicated Server 至快取目錄
              probe            掛載 Dedicated Server 封裝檔並輸出結構化探測報告（含文字摘要與 JSON）
              extract          抽取帕魯、配種／突變／蛋糕、技能／道具、養成公式、取得方式與三語本地化，通過第一層跨表與覆蓋率驗證後原子性發布
              interpret        只讀 .cache/ 的第一手拆包產出，解讀全部資料與圖示，驗證閘門通過後原子發布到 data/palworld/（不連網路）
              verify-breeding  以內建配種公式求解全配對，並與 tylercamp/palcalc 黃金基準進行交叉驗證

            常用參數：
              --force                 sync：即使遠端 Build ID 與已發布 manifest 相同仍強制重建
              --cache-dir <dir>       指定本機快取目錄（預設為專案根目錄下的 .cache）
              --tools-dir <dir>       指定第三方拆包工具目錄（原生壓縮函式庫等；預設為專案根目錄下的 .extractor）
              --pak-dir <dir>         sync / probe / extract：直接指定既有的 Pal/Content/Paks 目錄（略過 SteamCMD）
              --client-pak-dir <dir>  sync / extract：選填本機官方 Steam 客戶端 Paks 目錄（作為本地化缺漏與頭像來源）
              --usmap <file>          sync / probe / extract：選填外部 .usmap 映射檔路徑（未指定時無 .usmap 裸讀）
              --icon-source <mode>    sync / extract：帕魯頭像來源（auto | client | dir | none；sync 預設 auto＝有 --client-pak-dir 用 client，否則不同步頭像）
              --icon-dir <dir>        sync / extract：搭配 --icon-source dir 指定本地頭像目錄
              --icon-max-size <px>    sync / extract：頭像 WebP 最大邊長（預設 128，不放大原圖）
              --output <file>         probe / verify-breeding：JSON 報告輸出路徑
              --output-dir <dir>      sync / extract：正式資料庫輸出目錄（預設 <repo-root>/data/palworld）
              --data-dir <dir>        verify-breeding：已發布資料庫目錄（預設 <repo-root>/data/palworld）
              --golden <file>         sync / verify-breeding：本地 PalCalc breeding.json 路徑（省略時自動快取下載）
              --refresh-golden        sync / verify-breeding：強制重新下載最新 PalCalc 黃金基準檔
              --skip-golden-verify    sync：略過第二層黃金交叉驗證（僅供大改版當日上游尚未跟進時手動應急）
              --allow-regression      sync / extract：明確允許模組筆數相對前版 manifest 縮減
              --skip-download         sync / probe / extract：若快取目錄已存在伺服器封裝檔則略過下載更新
              --no-validate           sync / download / probe / extract：更新伺服器時略過 SteamCMD validate 校驗
              --branch <name>         sync / build-id：指定 Steam 分支（預設 public）
              --json                  sync / build-id / verify-breeding：以 JSON 格式輸出結果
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

    private static ToolsLayout ResolveToolsLayout(Dictionary<string, string> options)
    {
        if (options.TryGetValue("--tools-dir", out var explicitToolsDir))
        {
            return new ToolsLayout(Path.GetFullPath(explicitToolsDir));
        }

        var root = FindGitRoot(Environment.CurrentDirectory) ?? Environment.CurrentDirectory;
        return new ToolsLayout(Path.Combine(root, ".extractor"));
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
            "--force",
            "--no-validate",
            "--skip-download",
            "--allow-regression",
            "--refresh-golden",
            "--skip-golden-verify",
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
