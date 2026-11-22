using System.Runtime.InteropServices;
using System.Text.Json;
using PalworldExtractor.Cli.Cli;
using PalworldExtractor.Cli.Common;
using PalworldExtractor.Cli.Probe;
using PalworldExtractor.Cli.Steam;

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
        public TextureProbeInfo InspectTexture(string virtualPath) => new(false, 0, 0, null, 0, false, "Empty stub");
        public LocresProbeInfo InspectLocres(string virtualPath) => new(false, 0, 0, [], "Empty stub");
        public void Dispose() { }
    }
}
