using System.Formats.Tar;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using PalworldExtractor.Cli.Steam;

namespace PalworldExtractor.Tests.Steam;

public sealed class SteamCmdBootstrapTests : IDisposable
{
    private readonly string _tempRoot;

    public SteamCmdBootstrapTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"pal-extractor-tests-{Guid.NewGuid():N}");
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
    public async Task EnsureInstalledAsync_OnWindows_DownloadsZipAndExtractsSteamCmdExe()
    {
        var steamCmdDir = Path.Combine(_tempRoot, "steamcmd");
        var downloader = new FakeSteamCmdArchiveDownloader(
            onDownload: (url, destinationPath) => CreateDummyZip(destinationPath, "steamcmd.exe", "fake-exe"));
        var platform = new PlatformInfo(OSPlatform.Windows, Architecture.X64, IsRosetta2Installed: true);
        var bootstrap = new SteamCmdBootstrap(downloader, platform);

        var executablePath = await bootstrap.EnsureInstalledAsync(steamCmdDir);

        Assert.Equal(Path.Combine(steamCmdDir, "steamcmd.exe"), executablePath);
        Assert.True(File.Exists(executablePath));
        Assert.Single(downloader.RequestedUrls);
        Assert.Equal(SteamCmdBootstrap.WindowsArchiveUrl, downloader.RequestedUrls[0]);
    }

    [Fact]
    public async Task EnsureInstalledAsync_WhenExecutableAlreadyExists_SkipsDownload()
    {
        var steamCmdDir = Path.Combine(_tempRoot, "steamcmd");
        Directory.CreateDirectory(steamCmdDir);
        var existingExe = Path.Combine(steamCmdDir, "steamcmd.exe");
        await File.WriteAllTextAsync(existingExe, "already-installed");

        var downloader = new FakeSteamCmdArchiveDownloader((_, _) => throw new InvalidOperationException("Should not download"));
        var platform = new PlatformInfo(OSPlatform.Windows, Architecture.X64, IsRosetta2Installed: true);
        var bootstrap = new SteamCmdBootstrap(downloader, platform);

        var executablePath = await bootstrap.EnsureInstalledAsync(steamCmdDir);

        Assert.Equal(existingExe, executablePath);
        Assert.Empty(downloader.RequestedUrls);
    }

    [Fact]
    public async Task EnsureInstalledAsync_OnMacOsWithRosetta2_DownloadsOsxTarGzAndExtractsSteamCmdSh()
    {
        var steamCmdDir = Path.Combine(_tempRoot, "steamcmd-mac");
        var downloader = new FakeSteamCmdArchiveDownloader(
            onDownload: (_, destinationPath) => CreateDummyTarGz(destinationPath, "steamcmd.sh", "#!/bin/sh\necho ok\n"));
        var platform = new PlatformInfo(OSPlatform.OSX, Architecture.Arm64, IsRosetta2Installed: true);
        var bootstrap = new SteamCmdBootstrap(downloader, platform);

        var executablePath = await bootstrap.EnsureInstalledAsync(steamCmdDir);

        Assert.Equal(Path.Combine(steamCmdDir, "steamcmd.sh"), executablePath);
        Assert.True(File.Exists(executablePath));
        Assert.Equal([SteamCmdBootstrap.MacOsArchiveUrl], downloader.RequestedUrls);
    }

    [Fact]
    public async Task EnsureInstalledAsync_OnLinux_DownloadsLinuxTarGzAndExtractsSteamCmdSh()
    {
        var steamCmdDir = Path.Combine(_tempRoot, "steamcmd-linux");
        var downloader = new FakeSteamCmdArchiveDownloader(
            onDownload: (_, destinationPath) => CreateDummyTarGz(destinationPath, "steamcmd.sh", "#!/bin/sh\necho ok\n"));
        var platform = new PlatformInfo(OSPlatform.Linux, Architecture.X64, IsRosetta2Installed: true);
        var bootstrap = new SteamCmdBootstrap(downloader, platform);

        var executablePath = await bootstrap.EnsureInstalledAsync(steamCmdDir);

        Assert.Equal(Path.Combine(steamCmdDir, "steamcmd.sh"), executablePath);
        Assert.True(File.Exists(executablePath));
        Assert.Equal([SteamCmdBootstrap.LinuxArchiveUrl], downloader.RequestedUrls);
    }

    [Fact]
    public async Task EnsureInstalledAsync_OnAppleSiliconWithoutRosetta2_ThrowsActionableGuidanceWithoutDownloading()
    {
        var steamCmdDir = Path.Combine(_tempRoot, "steamcmd-no-rosetta");
        var downloader = new FakeSteamCmdArchiveDownloader((_, _) => throw new InvalidOperationException("Should not download"));
        var platform = new PlatformInfo(OSPlatform.OSX, Architecture.Arm64, IsRosetta2Installed: false);
        var bootstrap = new SteamCmdBootstrap(downloader, platform);

        var ex = await Assert.ThrowsAsync<SteamCmdBootstrapException>(
            () => bootstrap.EnsureInstalledAsync(steamCmdDir));

        Assert.Contains("Rosetta 2", ex.Message);
        Assert.Contains("softwareupdate --install-rosetta", ex.Message);
        Assert.Empty(downloader.RequestedUrls);
    }

    private static void CreateDummyTarGz(string archivePath, string entryName, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(archivePath)!);
        using var fileStream = File.Create(archivePath);
        using var gzipStream = new GZipStream(fileStream, CompressionMode.Compress);
        using var tarWriter = new TarWriter(gzipStream, TarEntryFormat.Pax);
        var bytes = Encoding.UTF8.GetBytes(content);
        var entry = new PaxTarEntry(TarEntryType.RegularFile, entryName)
        {
            DataStream = new MemoryStream(bytes),
        };
        tarWriter.WriteEntry(entry);
    }

    private static void CreateDummyZip(string archivePath, string entryName, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(archivePath)!);
        using var zip = ZipFile.Open(archivePath, ZipArchiveMode.Create);
        var entry = zip.CreateEntry(entryName);
        using var writer = new StreamWriter(entry.Open());
        writer.Write(content);
    }

    private sealed class FakeSteamCmdArchiveDownloader(Action<string, string> onDownload) : ISteamCmdArchiveDownloader
    {
        public List<string> RequestedUrls { get; } = [];

        public Task DownloadAsync(string url, string destinationPath, CancellationToken cancellationToken = default)
        {
            RequestedUrls.Add(url);
            onDownload(url, destinationPath);
            return Task.CompletedTask;
        }
    }
}
