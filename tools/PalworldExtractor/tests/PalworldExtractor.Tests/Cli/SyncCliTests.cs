using System.Runtime.InteropServices;
using System.Text.Json;
using PalworldExtractor.Cli.Assets;
using PalworldExtractor.Cli.Breeding;
using PalworldExtractor.Cli.Cli;
using PalworldExtractor.Cli.Common;
using PalworldExtractor.Cli.Extract;
using PalworldExtractor.Cli.Probe;
using PalworldExtractor.Cli.Steam;
using PalworldExtractor.Tests.Assets;
using PalworldExtractor.Tests.Extract;
using SkiaSharp;

namespace PalworldExtractor.Tests.Cli;

public sealed class SyncCliTests : IDisposable
{
    private readonly string _tempRoot;

    public SyncCliTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"pal-sync-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempRoot);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    [Fact]
    public async Task Sync_WhenBuildIdUnchanged_SkipsDownloadAndExtractionUnlessForced()
    {
        var cacheDir = Path.Combine(_tempRoot, "cache");
        var outputDir = Path.Combine(_tempRoot, "data-out");
        var goldenPath = await WriteMatchingGoldenAsync();
        PrepareFakeSteamCmd(cacheDir);

        var processCalls = new List<IReadOnlyList<string>>();
        var archiveOpenCount = 0;
        var iconFetchCount = 0;
        var png = PalIconPipelineTests.CreateTestPng(100, 100, SKColors.SteelBlue);
        var iconDir = WriteIconDir("icons-steel", png);

        CliApp BuildApp(string remoteBuildId, StringWriter stdOut, StringWriter stdErr)
        {
            var processRunner = new FakeSteamProcessRunner(remoteBuildId, cacheDir, args => processCalls.Add(args));
            var fetcher = new FakeHttpAssetFetcher(_ =>
            {
                Interlocked.Increment(ref iconFetchCount);
                return png;
            });

            return CreateSyncApp(
                processRunner,
                openOptions =>
                {
                    Interlocked.Increment(ref archiveOpenCount);
                    return CoreDataExtractorTests.CreateFixtureReader();
                },
                fetcher,
                stdOut,
                stdErr);
        }

        // 1. Initial sync -> downloads server, extracts, fetches icons, passes Layer 1 & Layer 2, publishes
        var out1 = new StringWriter();
        var err1 = new StringWriter();
        var code1 = await BuildApp("25247047", out1, err1).RunAsync([
            "sync",
            "--cache-dir", cacheDir,
            "--output-dir", outputDir,
            "--golden", goldenPath,
            "--icon-source", "dir",
            "--icon-dir", iconDir,
        ]);

        Assert.Equal(0, code1);
        Assert.Equal("", err1.ToString());
        Assert.Equal(1, archiveOpenCount);
        Assert.Equal(0, iconFetchCount);
        Assert.Contains(processCalls, a => a.Contains("+app_update"));
        Assert.True(File.Exists(Path.Combine(outputDir, "manifest.json")));
        Assert.True(File.Exists(Path.Combine(outputDir, "assets", "pals", "Anubis.webp")));

        var manifestAfterFirst = await File.ReadAllTextAsync(Path.Combine(outputDir, "manifest.json"));
        using (var doc = JsonDocument.Parse(manifestAfterFirst))
        {
            Assert.Equal("25247047", doc.RootElement.GetProperty("buildId").GetString());
            var palIcons = doc.RootElement.GetProperty("assets").GetProperty("palIcons");
            Assert.Equal(8, palIcons.GetProperty("count").GetInt32());
            Assert.Equal(100.0, palIcons.GetProperty("coveragePercent").GetDouble());
            Assert.Equal("Official-Local-Client", palIcons.GetProperty("license").GetString());
        }

        // 2. Second sync with same remote Build ID and NO --force -> fast-skip!
        processCalls.Clear();
        var archiveOpensBeforeSkip = archiveOpenCount;
        var iconFetchesBeforeSkip = iconFetchCount;
        var out2 = new StringWriter();
        var err2 = new StringWriter();
        var code2 = await BuildApp("25247047", out2, err2).RunAsync([
            "sync",
            "--cache-dir", cacheDir,
            "--output-dir", outputDir,
            "--golden", goldenPath,
            "--icon-source", "dir",
            "--icon-dir", iconDir,
            "--json",
        ]);

        Assert.Equal(0, code2);
        Assert.Equal("", err2.ToString());
        Assert.DoesNotContain(processCalls, a => a.Contains("+app_update"));
        Assert.Equal(archiveOpensBeforeSkip, archiveOpenCount);
        Assert.Equal(iconFetchesBeforeSkip, iconFetchCount);
        Assert.Equal(manifestAfterFirst, await File.ReadAllTextAsync(Path.Combine(outputDir, "manifest.json")));

        using (var skipJson = JsonDocument.Parse(out2.ToString()))
        {
            Assert.Equal("skipped", skipJson.RootElement.GetProperty("status").GetString());
            Assert.Equal("25247047", skipJson.RootElement.GetProperty("remoteBuildId").GetString());
        }

        // 3. Third sync with --force -> rebuilds even though Build ID is unchanged
        await Task.Delay(20);
        var out3 = new StringWriter();
        var err3 = new StringWriter();
        var code3 = await BuildApp("25247047", out3, err3).RunAsync([
            "sync",
            "--cache-dir", cacheDir,
            "--output-dir", outputDir,
            "--golden", goldenPath,
            "--icon-source", "dir",
            "--icon-dir", iconDir,
            "--force",
        ]);

        Assert.Equal(0, code3);
        Assert.Equal("", err3.ToString());
        Assert.Equal(archiveOpensBeforeSkip + 1, archiveOpenCount);
        var manifestAfterForce = await File.ReadAllTextAsync(Path.Combine(outputDir, "manifest.json"));
        Assert.NotEqual(manifestAfterFirst, manifestAfterForce);
    }

    [Fact]
    public async Task Sync_WhenIconCoverageOrGoldenBreedingGateFails_PreservesExistingPublishedDatasetAndIcons()
    {
        var cacheDir = Path.Combine(_tempRoot, "cache");
        var outputDir = Path.Combine(_tempRoot, "data-out");
        var pakDir = Path.Combine(_tempRoot, "paks");
        Directory.CreateDirectory(pakDir);
        var goldenPath = await WriteMatchingGoldenAsync();
        var png = PalIconPipelineTests.CreateTestPng(100, 100, SKColors.SeaGreen);
        var iconDir = WriteIconDir("icons-green", png);
        var iconDirWithoutAnubis = WriteIconDir("icons-no-anubis", png, except: "Anubis");
        var crimsonDir = WriteIconDir("icons-crimson", PalIconPipelineTests.CreateTestPng(100, 100, SKColors.Crimson));

        // Initial healthy sync at Build 100
        var initApp = CreateSyncApp(
            new NoOpProcessRunner(),
            _ => CoreDataExtractorTests.CreateFixtureReader(),
            new FakeHttpAssetFetcher(_ => png),
            new StringWriter(),
            new StringWriter());

        var initCode = await initApp.RunAsync([
            "sync",
            "--cache-dir", cacheDir,
            "--pak-dir", pakDir,
            "--build-id", "100",
            "--output-dir", outputDir,
            "--golden", goldenPath,
            "--icon-source", "dir",
            "--icon-dir", iconDir,
        ]);
        Assert.Equal(0, initCode);

        var originalManifest = await File.ReadAllTextAsync(Path.Combine(outputDir, "manifest.json"));
        var originalPals = await File.ReadAllTextAsync(Path.Combine(outputDir, "pals.json"));
        var originalAnubisIcon = await File.ReadAllBytesAsync(Path.Combine(outputDir, "assets", "pals", "Anubis.webp"));

        // Case A: Layer 1 icon coverage fails (Anubis icon missing from the icon directory)
        var errIcon = new StringWriter();
        var iconFailApp = CreateSyncApp(
            new NoOpProcessRunner(),
            _ => CoreDataExtractorTests.CreateFixtureReader(),
            new FakeHttpAssetFetcher(url => url.Contains("Anubis", StringComparison.OrdinalIgnoreCase) ? null : png),
            new StringWriter(),
            errIcon);

        var iconFailCode = await iconFailApp.RunAsync([
            "sync",
            "--cache-dir", cacheDir,
            "--pak-dir", pakDir,
            "--build-id", "101",
            "--output-dir", outputDir,
            "--golden", goldenPath,
            "--icon-source", "dir",
            "--icon-dir", iconDirWithoutAnubis,
        ]);

        Assert.Equal(1, iconFailCode);
        Assert.Contains("Anubis", errIcon.ToString());
        Assert.Equal(originalManifest, await File.ReadAllTextAsync(Path.Combine(outputDir, "manifest.json")));
        Assert.Equal(originalPals, await File.ReadAllTextAsync(Path.Combine(outputDir, "pals.json")));
        Assert.Equal(originalAnubisIcon, await File.ReadAllBytesAsync(Path.Combine(outputDir, "assets", "pals", "Anubis.webp")));

        // Case B: Layer 2 golden breeding verification fails (mismatch)
        var badGoldenPath = Path.Combine(_tempRoot, "golden-bad.json");
        await File.WriteAllTextAsync(badGoldenPath, """{"Breeding":[{"Parent1InternalName":"SheepBall","Parent1Gender":"WILDCARD","Parent2InternalName":"SheepBall","Parent2Gender":"WILDCARD","ChildInternalName":"Anubis"}]}""");

        var outGolden = new StringWriter();
        var errGolden = new StringWriter();
        var goldenFailApp = CreateSyncApp(
            new NoOpProcessRunner(),
            _ => CoreDataExtractorTests.CreateFixtureReader(),
            new FakeHttpAssetFetcher(_ => PalIconPipelineTests.CreateTestPng(100, 100, SKColors.Crimson)),
            outGolden,
            errGolden);

        var goldenFailCode = await goldenFailApp.RunAsync([
            "sync",
            "--cache-dir", cacheDir,
            "--pak-dir", pakDir,
            "--build-id", "102",
            "--output-dir", outputDir,
            "--golden", badGoldenPath,
            "--icon-source", "dir",
            "--icon-dir", crimsonDir,
        ]);

        Assert.Equal(1, goldenFailCode);
        Assert.Contains("第二層", errGolden.ToString());
        Assert.Equal(originalManifest, await File.ReadAllTextAsync(Path.Combine(outputDir, "manifest.json")));
        Assert.Equal(originalPals, await File.ReadAllTextAsync(Path.Combine(outputDir, "pals.json")));
        Assert.Equal(originalAnubisIcon, await File.ReadAllBytesAsync(Path.Combine(outputDir, "assets", "pals", "Anubis.webp")));
    }

    [Fact]
    public async Task Sync_SupportsSwitchingIconSourceToLocalDirectory()
    {
        var cacheDir = Path.Combine(_tempRoot, "cache");
        var outputDir = Path.Combine(_tempRoot, "data-dir-icons");
        var pakDir = Path.Combine(_tempRoot, "paks");
        var iconDir = Path.Combine(_tempRoot, "local-icons");
        Directory.CreateDirectory(pakDir);
        Directory.CreateDirectory(iconDir);

        var dataset = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract("25247047");
        var png = PalIconPipelineTests.CreateTestPng(128, 128, SKColors.Orange);
        foreach (var pal in dataset.Pals)
        {
            await File.WriteAllBytesAsync(Path.Combine(iconDir, $"{pal.Id}.png"), png);
        }

        var goldenPath = await WriteMatchingGoldenAsync();
        var stdOut = new StringWriter();
        var stdErr = new StringWriter();
        var app = CreateSyncApp(
            new NoOpProcessRunner(),
            _ => CoreDataExtractorTests.CreateFixtureReader(),
            new FakeHttpAssetFetcher(_ => throw new InvalidOperationException("切換至本地目錄來源時不應發起網路下載")),
            stdOut,
            stdErr);

        var exitCode = await app.RunAsync([
            "sync",
            "--cache-dir", cacheDir,
            "--pak-dir", pakDir,
            "--build-id", "25247047",
            "--output-dir", outputDir,
            "--golden", goldenPath,
            "--icon-source", "dir",
            "--icon-dir", iconDir,
        ]);

        Assert.Equal(0, exitCode);
        Assert.Equal("", stdErr.ToString());

        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(outputDir, "manifest.json")));
        var palIcons = doc.RootElement.GetProperty("assets").GetProperty("palIcons");
        Assert.Equal("Official-Local-Client", palIcons.GetProperty("license").GetString());
        Assert.Equal(dataset.Pals.Count, palIcons.GetProperty("count").GetInt32());

        // Non-compliant license (e.g. GPL-3.0) must be rejected before overwriting
        var originalManifest = await File.ReadAllTextAsync(Path.Combine(outputDir, "manifest.json"));
        var badErr = new StringWriter();
        var badApp = CreateSyncApp(
            new NoOpProcessRunner(),
            _ => CoreDataExtractorTests.CreateFixtureReader(),
            new FakeHttpAssetFetcher(_ => null),
            new StringWriter(),
            badErr);
        var badCode = await badApp.RunAsync([
            "sync",
            "--cache-dir", cacheDir,
            "--pak-dir", pakDir,
            "--build-id", "25247048",
            "--output-dir", outputDir,
            "--golden", goldenPath,
            "--icon-source", "dir",
            "--icon-dir", iconDir,
            "--icon-license", "GPL-3.0",
        ]);
        Assert.Equal(1, badCode);
        Assert.Contains("ADR-0001", badErr.ToString());
        Assert.Equal(originalManifest, await File.ReadAllTextAsync(Path.Combine(outputDir, "manifest.json")));
    }

    [Fact]
    public async Task Sync_OnAppleSiliconWithoutRosetta2_FailsFastWithGuidance()
    {
        var stdOut = new StringWriter();
        var stdErr = new StringWriter();
        var platform = new PlatformInfo(OSPlatform.OSX, Architecture.Arm64, IsRosetta2Installed: false);
        var app = CreateSyncApp(
            new NoOpProcessRunner(),
            _ => CoreDataExtractorTests.CreateFixtureReader(),
            new FakeHttpAssetFetcher(_ => null),
            stdOut,
            stdErr,
            platform);

        var exitCode = await app.RunAsync(["sync", "--cache-dir", Path.Combine(_tempRoot, "cache"), "--output-dir", Path.Combine(_tempRoot, "out")]);

        Assert.Equal(1, exitCode);
        Assert.Contains("Rosetta 2", stdErr.ToString());
        Assert.Contains("softwareupdate --install-rosetta", stdErr.ToString());
    }

    [Fact]
    public async Task Sync_WithNonPublicBranch_PassesBetaFlagToSteamDownload()
    {
        var cacheDir = Path.Combine(_tempRoot, "cache-beta");
        var outputDir = Path.Combine(_tempRoot, "out-beta");
        var goldenPath = await WriteMatchingGoldenAsync();
        PrepareFakeSteamCmd(cacheDir);

        var capturedArgs = new List<IReadOnlyList<string>>();
        var png = PalIconPipelineTests.CreateTestPng(100, 100, SKColors.MediumPurple);
        var processRunner = new FakeSteamProcessRunner("99900001", cacheDir, args => capturedArgs.Add(args), branch: "beta-test");
        var app = CreateSyncApp(
            processRunner,
            _ => CoreDataExtractorTests.CreateFixtureReader(),
            new FakeHttpAssetFetcher(_ => png),
            new StringWriter(),
            new StringWriter());

        var exitCode = await app.RunAsync([
            "sync",
            "--branch", "beta-test",
            "--cache-dir", cacheDir,
            "--output-dir", outputDir,
            "--golden", goldenPath,
            "--icon-source", "dir",
            "--icon-dir", WriteIconDir("icons-purple", png),
        ]);

        Assert.Equal(0, exitCode);
        var downloadCall = Assert.Single(capturedArgs, a => a.Contains("+app_update"));
        Assert.Contains("-beta", downloadCall);
        Assert.Contains("beta-test", downloadCall);
    }

    [Fact]
    public async Task Sync_WithExplicitPakDirWithoutBuildId_DoesNotFalseSkipAgainstCachedServerAndBlocksIconNoneRegression()
    {
        var cacheDir = Path.Combine(_tempRoot, "cache-pak");
        var outputDir = Path.Combine(_tempRoot, "out-pak");
        var externalPakDir = Path.Combine(_tempRoot, "external-paks");
        Directory.CreateDirectory(externalPakDir);
        var goldenPath = await WriteMatchingGoldenAsync();
        var png = PalIconPipelineTests.CreateTestPng(100, 100, SKColors.CadetBlue);
        var iconDir = WriteIconDir("icons-cadet", png);

        // Seed cached server manifest with Build 100
        var serverSteamApps = Path.Combine(cacheDir, "palworld-server", "steamapps");
        Directory.CreateDirectory(serverSteamApps);
        await File.WriteAllTextAsync(Path.Combine(serverSteamApps, "appmanifest_2394010.acf"), """
            "AppState"
            {
                "appid" "2394010"
                "buildid" "100"
            }
            """);

        // Initial publish at Build 100 with icons
        var initApp = CreateSyncApp(
            new NoOpProcessRunner(),
            _ => CoreDataExtractorTests.CreateFixtureReader(),
            new FakeHttpAssetFetcher(_ => png),
            new StringWriter(),
            new StringWriter());
        Assert.Equal(0, await initApp.RunAsync([
            "sync", "--cache-dir", cacheDir, "--pak-dir", externalPakDir, "--build-id", "100", "--output-dir", outputDir, "--golden", goldenPath,
            "--icon-source", "dir", "--icon-dir", iconDir,
        ]));

        // Passing explicit --pak-dir WITHOUT --build-id must NOT falsely skip using .cache/palworld-server's Build 100
        var openedExternal = false;
        var outExt = new StringWriter();
        var errExt = new StringWriter();
        var extApp = CreateSyncApp(
            new NoOpProcessRunner(),
            _ =>
            {
                openedExternal = true;
                return CoreDataExtractorTests.CreateFixtureReader();
            },
            new FakeHttpAssetFetcher(_ => png),
            outExt,
            errExt);

        var extCode = await extApp.RunAsync([
            "sync", "--cache-dir", cacheDir, "--pak-dir", externalPakDir, "--output-dir", outputDir, "--golden", goldenPath,
            "--icon-source", "dir", "--icon-dir", iconDir,
        ]);
        Assert.Equal(0, extCode);
        Assert.True(openedExternal);

        // Attempting --icon-source none against outputDir that already published palIcons must be blocked by regression guard
        var errNone = new StringWriter();
        var noneApp = CreateSyncApp(
            new NoOpProcessRunner(),
            _ => CoreDataExtractorTests.CreateFixtureReader(),
            new FakeHttpAssetFetcher(_ => png),
            new StringWriter(),
            errNone);

        var noneCode = await noneApp.RunAsync([
            "sync", "--cache-dir", cacheDir, "--pak-dir", externalPakDir, "--build-id", "101", "--output-dir", outputDir, "--golden", goldenPath, "--icon-source", "none",
        ]);
        Assert.Equal(1, noneCode);
        Assert.Contains("palIcons", errNone.ToString());
    }

    [Fact]
    public async Task Sync_PalCalcIconSource_IsNoLongerAccepted()
    {
        var stdErr = new StringWriter();
        var app = CreateSyncApp(
            new NoOpProcessRunner(),
            _ => CoreDataExtractorTests.CreateFixtureReader(),
            new FakeHttpAssetFetcher(_ => throw new InvalidOperationException("不應下載任何頭像")),
            new StringWriter(),
            stdErr);

        var exitCode = await app.RunAsync([
            "sync", "--cache-dir", Path.Combine(_tempRoot, "cache"), "--pak-dir", _tempRoot, "--build-id", "1",
            "--output-dir", Path.Combine(_tempRoot, "out"), "--icon-source", "palcalc",
        ]);

        Assert.NotEqual(0, exitCode);
        Assert.Contains("palcalc", stdErr.ToString());
    }

    private string WriteIconDir(string name, byte[] png, string? except = null)
    {
        var dir = Path.Combine(_tempRoot, name);
        Directory.CreateDirectory(dir);
        var dataset = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract("25247047");
        foreach (var pal in dataset.Pals.Where(p => p.Id != except))
        {
            File.WriteAllBytes(Path.Combine(dir, $"{pal.Id}.png"), png);
        }

        return dir;
    }

    private async Task<string> WriteMatchingGoldenAsync()
    {
        var dataset = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract("25247047");
        var pairs = new BreedingSolver(dataset.Pals, dataset.Breeding.UniqueCombos).GenerateAllPairs();
        var goldenPath = Path.Combine(_tempRoot, $"golden-{Guid.NewGuid():N}.json");
        var entries = pairs.Select(p =>
            $$"""{"Parent1InternalName":"{{p.Parent1Id}}","Parent1Gender":"{{(p.Parent1Gender == BreedingGender.Male ? "MALE" : p.Parent1Gender == BreedingGender.Female ? "FEMALE" : "WILDCARD")}}","Parent2InternalName":"{{p.Parent2Id}}","Parent2Gender":"{{(p.Parent2Gender == BreedingGender.Male ? "MALE" : p.Parent2Gender == BreedingGender.Female ? "FEMALE" : "WILDCARD")}}","ChildInternalName":"{{p.ChildId}}"}""");
        await File.WriteAllTextAsync(goldenPath, $$"""{"Breeding":[{{string.Join(",", entries)}}]}""");
        return goldenPath;
    }

    private static void PrepareFakeSteamCmd(string cacheDir)
    {
        var steamCmdDir = Path.Combine(cacheDir, "steamcmd");
        Directory.CreateDirectory(steamCmdDir);
        File.WriteAllText(Path.Combine(steamCmdDir, "steamcmd.exe"), "fake");
    }

    private static CliApp CreateSyncApp(
        IProcessRunner processRunner,
        Func<ArchiveOpenOptions, IAssetArchiveReader> readerFactory,
        IHttpAssetFetcher assetFetcher,
        TextWriter stdOut,
        TextWriter stdErr,
        PlatformInfo? platform = null)
    {
        var effectivePlatform = platform ?? new PlatformInfo(OSPlatform.Windows, Architecture.X64, IsRosetta2Installed: true);
        var bootstrap = new SteamCmdBootstrap(new NoOpDownloader(), effectivePlatform);
        var client = new SteamCmdClient(processRunner);
        return new CliApp(bootstrap, client, readerFactory, stdOut, stdErr, assetFetcher);
    }

    private sealed class FakeSteamProcessRunner(
        string remoteBuildId,
        string cacheDir,
        Action<IReadOnlyList<string>> onRun,
        string branch = "public") : IProcessRunner
    {
        public Task<ProcessRunResult> RunAsync(
            string fileName,
            IReadOnlyList<string> arguments,
            string? workingDirectory = null,
            Action<string>? onStdOutLine = null,
            CancellationToken cancellationToken = default)
        {
            onRun(arguments);

            if (arguments.Contains("+app_info_print"))
            {
                var vdf = $$"""
                    "2394010"
                    {
                        "depots"
                        {
                            "branches"
                            {
                                "{{branch}}"
                                {
                                    "buildid" "{{remoteBuildId}}"
                                    "timeupdated" "1763800000"
                                }
                            }
                        }
                    }
                    """;
                return Task.FromResult(new ProcessRunResult(0, vdf, ""));
            }

            if (arguments.Contains("+app_update"))
            {
                var serverDir = Path.Combine(cacheDir, "palworld-server");
                Directory.CreateDirectory(Path.Combine(serverDir, "Pal", "Content", "Paks"));
                Directory.CreateDirectory(Path.Combine(serverDir, "steamapps"));
                File.WriteAllText(
                    Path.Combine(serverDir, "steamapps", "appmanifest_2394010.acf"),
                    $$"""
                    "AppState"
                    {
                        "appid" "2394010"
                        "buildid" "{{remoteBuildId}}"
                    }
                    """);
            }

            return Task.FromResult(new ProcessRunResult(0, "Success", ""));
        }
    }

    private sealed class FakeHttpAssetFetcher(Func<string, byte[]?> handler) : IHttpAssetFetcher
    {
        public Task<byte[]?> FetchBytesAsync(string url, CancellationToken cancellationToken = default) =>
            Task.FromResult(handler(url));
    }

    private sealed class NoOpDownloader : ISteamCmdArchiveDownloader
    {
        public Task DownloadAsync(string url, string destinationPath, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class NoOpProcessRunner : IProcessRunner
    {
        public Task<ProcessRunResult> RunAsync(
            string fileName,
            IReadOnlyList<string> arguments,
            string? workingDirectory = null,
            Action<string>? onStdOutLine = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new ProcessRunResult(0, "", ""));
    }
}
