using System.Runtime.InteropServices;
using System.Text.Json;
using PalworldExtractor.Cli.Breeding;
using PalworldExtractor.Cli.Cli;
using PalworldExtractor.Cli.Common;
using PalworldExtractor.Cli.Extract;
using PalworldExtractor.Cli.Probe;
using PalworldExtractor.Cli.Steam;
using PalworldExtractor.Tests.Extract;

namespace PalworldExtractor.Tests.Cli;

public sealed class CliAppTests : IDisposable
{
    private readonly string _tempRoot;

    public CliAppTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"pal-cli-tests-{Guid.NewGuid():N}");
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
    public async Task RunAsync_ProbeWithPakDirAndUsmap_WritesJsonAndPrintsSummary()
    {
        var outputPath = Path.Combine(_tempRoot, "reports", "probe.json");
        var stdOut = new StringWriter();
        var stdErr = new StringWriter();
        string? receivedUsmap = null;

        var app = CreateApp(
            stdOut: stdOut,
            stdErr: stdErr,
            readerFactory: openOptions =>
            {
                receivedUsmap = openOptions.UsmapPath;
                return new StubArchiveReader(openOptions.UsmapPath);
            });

        var exitCode = await app.RunAsync([
            "probe",
            "--pak-dir", _tempRoot,
            "--usmap", "/fake/Mappings.usmap",
            "--build-id", "25247047",
            "--output", outputPath,
        ]);

        Assert.Equal(0, exitCode);
        Assert.Equal("", stdErr.ToString());
        Assert.Equal("/fake/Mappings.usmap", receivedUsmap);
        Assert.True(File.Exists(outputPath));
        Assert.Contains("25247047", stdOut.ToString());

        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(outputPath));
        Assert.Equal("25247047", doc.RootElement.GetProperty("buildId").GetString());
        Assert.True(doc.RootElement.GetProperty("usedUsmap").GetBoolean());
    }

    [Fact]
    public async Task RunAsync_Probe_NativeLibrariesResolveFromToolsDirNotCacheDir()
    {
        var cacheDir = Path.Combine(_tempRoot, "cache");
        var toolsDir = Path.Combine(_tempRoot, "tools");
        var received = new List<string>();

        var app = CreateApp(
            stdOut: new StringWriter(),
            stdErr: new StringWriter(),
            readerFactory: openOptions =>
            {
                received.Add(openOptions.NativeLibCacheDirectory);
                return new StubArchiveReader(openOptions.UsmapPath);
            });

        var baseArgs = new[]
        {
            "probe",
            "--pak-dir", _tempRoot,
            "--build-id", "25247047",
            "--cache-dir", cacheDir,
            "--output", Path.Combine(_tempRoot, "probe.json"),
        };

        Assert.Equal(0, await app.RunAsync([.. baseArgs, "--tools-dir", toolsDir]));
        Assert.Equal(0, await app.RunAsync(baseArgs));

        Assert.Equal(Path.Combine(Path.GetFullPath(toolsDir), "native"), received[0]);
        Assert.EndsWith(Path.Combine(".extractor", "native"), received[1]);
        Assert.DoesNotContain(Path.GetFullPath(cacheDir), received[1]);
    }

    [Fact]
    public async Task RunAsync_BuildIdOnAppleSiliconWithoutRosetta2_ReturnsNonZeroWithGuidance()
    {
        var stdOut = new StringWriter();
        var stdErr = new StringWriter();
        var platform = new PlatformInfo(OSPlatform.OSX, Architecture.Arm64, IsRosetta2Installed: false);
        var app = CreateApp(stdOut: stdOut, stdErr: stdErr, platform: platform);

        var exitCode = await app.RunAsync(["build-id", "--cache-dir", _tempRoot]);

        Assert.Equal(1, exitCode);
        Assert.Contains("Rosetta 2", stdErr.ToString());
        Assert.Contains("softwareupdate --install-rosetta", stdErr.ToString());
    }

    [Fact]
    public async Task RunAsync_UnknownCommand_ReturnsExitCode2()
    {
        var stdOut = new StringWriter();
        var stdErr = new StringWriter();
        var app = CreateApp(stdOut: stdOut, stdErr: stdErr);

        var exitCode = await app.RunAsync(["unknown-cmd"]);

        Assert.Equal(2, exitCode);
        Assert.Contains("unknown-cmd", stdErr.ToString());
    }

    [Fact]
    public async Task RunAsync_ExtractWithPakDir_WritesValidatedDatasetAndHandlesRegressionFlag()
    {
        var outputDir = Path.Combine(_tempRoot, "data-out");
        var stdOut = new StringWriter();
        var stdErr = new StringWriter();
        var app = CreateApp(
            stdOut: stdOut,
            stdErr: stdErr,
            readerFactory: _ => CoreDataExtractorTests.CreateFixtureReader());

        var exitCode = await app.RunAsync([
            "extract",
            "--pak-dir", _tempRoot,
            "--build-id", "25247047",
            "--output-dir", outputDir,
        ]);

        Assert.Equal(0, exitCode);
        Assert.Equal("", stdErr.ToString());
        Assert.True(File.Exists(Path.Combine(outputDir, "manifest.json")));
        Assert.True(File.Exists(Path.Combine(outputDir, "pals.json")));
        Assert.True(File.Exists(Path.Combine(outputDir, "breeding.json")));
        Assert.True(File.Exists(Path.Combine(outputDir, "passives.json")));
        Assert.True(File.Exists(Path.Combine(outputDir, "active-skills.json")));
        Assert.True(File.Exists(Path.Combine(outputDir, "partner-skills.json")));
        Assert.True(File.Exists(Path.Combine(outputDir, "items.json")));
        Assert.True(File.Exists(Path.Combine(outputDir, "progression.json")));
        Assert.True(File.Exists(Path.Combine(outputDir, "l10n", "zh-Hant.json")));
        Assert.True(File.Exists(Path.Combine(outputDir, "l10n", "en.json")));
        Assert.True(File.Exists(Path.Combine(outputDir, "l10n", "ja.json")));

        // Simulate a regression by inflating previous manifest count above 8
        var manifestPath = Path.Combine(outputDir, "manifest.json");
        var originalText = await File.ReadAllTextAsync(manifestPath);
        var inflatedText = originalText.Replace("\"pals\": 8", "\"pals\": 10");
        await File.WriteAllTextAsync(manifestPath, inflatedText);

        var errBlocked = new StringWriter();
        var appBlocked = CreateApp(
            stdOut: new StringWriter(),
            stdErr: errBlocked,
            readerFactory: _ => CoreDataExtractorTests.CreateFixtureReader());

        var blockedCode = await appBlocked.RunAsync([
            "extract",
            "--pak-dir", _tempRoot,
            "--build-id", "25247048",
            "--output-dir", outputDir,
        ]);
        Assert.Equal(1, blockedCode);
        Assert.Contains("--allow-regression", errBlocked.ToString());
        Assert.Equal(inflatedText, await File.ReadAllTextAsync(manifestPath));

        var outAllowed = new StringWriter();
        var errAllowed = new StringWriter();
        var appAllowed = CreateApp(
            stdOut: outAllowed,
            stdErr: errAllowed,
            readerFactory: _ => CoreDataExtractorTests.CreateFixtureReader());

        var allowedCode = await appAllowed.RunAsync([
            "extract",
            "--pak-dir", _tempRoot,
            "--build-id", "25247048",
            "--output-dir", outputDir,
            "--allow-regression",
        ]);
        Assert.Equal(0, allowedCode);
        Assert.Contains("25247048", await File.ReadAllTextAsync(manifestPath));
    }

    [Fact]
    public async Task RunAsync_ExtractWithClientPakDirFallback_FillsMissingLocaleAndMarksManifestSource()
    {
        var serverPakDir = Path.Combine(_tempRoot, "server-paks");
        var clientPakDir = Path.Combine(_tempRoot, "client-paks");
        var outputDir = Path.Combine(_tempRoot, "data-fallback");
        Directory.CreateDirectory(serverPakDir);
        Directory.CreateDirectory(clientPakDir);

        var stdOut = new StringWriter();
        var stdErr = new StringWriter();
        var app = CreateApp(
            stdOut: stdOut,
            stdErr: stdErr,
            readerFactory: openOptions =>
                openOptions.PakDirectory.Equals(Path.GetFullPath(clientPakDir), StringComparison.OrdinalIgnoreCase)
                    ? CoreDataExtractorTests.CreateFixtureReader()
                    : CoreDataExtractorTests.CreateFixtureReader(omitLocale: "zh-Hant"));

        var exitCode = await app.RunAsync([
            "extract",
            "--pak-dir", serverPakDir,
            "--client-pak-dir", clientPakDir,
            "--build-id", "25247047",
            "--output-dir", outputDir,
        ]);

        Assert.Equal(0, exitCode);
        Assert.Equal("", stdErr.ToString());

        using var manifestDoc = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(outputDir, "manifest.json")));
        var sources = manifestDoc.RootElement.GetProperty("localizationSources");
        Assert.Contains("Palworld Local Steam Client", sources.GetProperty("zh-Hant").GetString());
        Assert.Equal(CoreSchemaConstants.OfficialServerSource, sources.GetProperty("en").GetString());
    }

    [Fact]
    public async Task RunAsync_VerifyBreeding_Returns0OnExactMatchAnd1OnMismatch()
    {
        var outputDir = Path.Combine(_tempRoot, "data-out");
        var extractApp = CreateApp(
            stdOut: new StringWriter(),
            stdErr: new StringWriter(),
            readerFactory: _ => CoreDataExtractorTests.CreateFixtureReader());
        Assert.Equal(0, await extractApp.RunAsync(["extract", "--pak-dir", _tempRoot, "--build-id", "25247047", "--output-dir", outputDir]));

        // Build matching golden json from extracted files
        var pals = JsonSerializer.Deserialize<List<PalRecord>>(await File.ReadAllTextAsync(Path.Combine(outputDir, "pals.json")), JsonDefaults.PrettyUtf8)!;
        var breeding = JsonSerializer.Deserialize<BreedingDocument>(await File.ReadAllTextAsync(Path.Combine(outputDir, "breeding.json")), JsonDefaults.PrettyUtf8)!;
        var pairs = new BreedingSolver(pals, breeding.UniqueCombos).GenerateAllPairs();

        var goldenPath = Path.Combine(_tempRoot, "golden-ok.json");
        var entries = pairs.Select(p =>
            $$"""{"Parent1InternalName":"{{p.Parent1Id}}","Parent1Gender":"{{(p.Parent1Gender == BreedingGender.Male ? "MALE" : p.Parent1Gender == BreedingGender.Female ? "FEMALE" : "WILDCARD")}}","Parent2InternalName":"{{p.Parent2Id}}","Parent2Gender":"{{(p.Parent2Gender == BreedingGender.Male ? "MALE" : p.Parent2Gender == BreedingGender.Female ? "FEMALE" : "WILDCARD")}}","ChildInternalName":"{{p.ChildId}}"}""");
        await File.WriteAllTextAsync(goldenPath, $$"""{"Breeding":[{{string.Join(",", entries)}}]}""");

        var stdOut = new StringWriter();
        var stdErr = new StringWriter();
        var verifyApp = CreateApp(stdOut: stdOut, stdErr: stdErr);

        var okCode = await verifyApp.RunAsync(["verify-breeding", "--data-dir", outputDir, "--golden", goldenPath]);
        Assert.Equal(0, okCode);
        Assert.Contains("PASS", stdOut.ToString());

        // Mismatched golden file returns exit code 1
        var badGoldenPath = Path.Combine(_tempRoot, "golden-bad.json");
        await File.WriteAllTextAsync(badGoldenPath, """{"Breeding":[{"Parent1InternalName":"SheepBall","Parent1Gender":"WILDCARD","Parent2InternalName":"SheepBall","Parent2Gender":"WILDCARD","ChildInternalName":"Anubis"}]}""");

        var failOut = new StringWriter();
        var failErr = new StringWriter();
        var failApp = CreateApp(stdOut: failOut, stdErr: failErr);
        var failCode = await failApp.RunAsync(["verify-breeding", "--data-dir", outputDir, "--golden", badGoldenPath]);
        Assert.Equal(1, failCode);
        Assert.Contains("FAIL", failOut.ToString());
    }

    private static CliApp CreateApp(
        TextWriter stdOut,
        TextWriter stdErr,
        PlatformInfo? platform = null,
        Func<ArchiveOpenOptions, IAssetArchiveReader>? readerFactory = null)
    {
        var effectivePlatform = platform ?? new PlatformInfo(OSPlatform.Windows, Architecture.X64, IsRosetta2Installed: true);
        var bootstrap = new SteamCmdBootstrap(new NoOpDownloader(), effectivePlatform);
        var client = new SteamCmdClient(new NoOpProcessRunner());
        return new CliApp(
            bootstrap,
            client,
            readerFactory ?? (openOptions => new StubArchiveReader(openOptions.UsmapPath)),
            stdOut,
            stdErr);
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

    private sealed class StubArchiveReader(string? usmapPath) : IAssetArchiveReader
    {
        public bool UsedUsmap => !string.IsNullOrWhiteSpace(usmapPath);
        public string? UsmapPath => usmapPath;
        public IReadOnlyCollection<string> ListMountedFiles() => [];
        public TableReadResult ReadDataTable(string virtualPath) => TableReadResult.Fail("Empty stub");
        public AssetExportsReadResult ReadAssetExports(string virtualPath) => AssetExportsReadResult.Fail("Empty stub");
        public string? ReadTextFile(string virtualPath) => null;
        public TextureProbeInfo InspectTexture(string virtualPath) => new(false, 0, 0, null, 0, false, "Empty stub");
        public LocresProbeInfo InspectLocres(string virtualPath) => new(false, 0, 0, [], "Empty stub");
        public void Dispose() { }
    }
}
