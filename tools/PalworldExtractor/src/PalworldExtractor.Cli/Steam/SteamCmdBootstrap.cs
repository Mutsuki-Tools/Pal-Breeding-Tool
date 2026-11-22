using System.Formats.Tar;
using System.IO.Compression;

namespace PalworldExtractor.Cli.Steam;

public sealed class SteamCmdBootstrapException(string message) : Exception(message);

public sealed class SteamCmdBootstrap(
    ISteamCmdArchiveDownloader downloader,
    PlatformInfo platform)
{
    public const string WindowsArchiveUrl = "https://steamcdn-a.akamaihd.net/client/installer/steamcmd.zip";
    public const string MacOsArchiveUrl = "https://steamcdn-a.akamaihd.net/client/installer/steamcmd_osx.tar.gz";
    public const string LinuxArchiveUrl = "https://steamcdn-a.akamaihd.net/client/installer/steamcmd_linux.tar.gz";

    public async Task<string> EnsureInstalledAsync(string steamCmdDirectory, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(steamCmdDirectory))
        {
            throw new ArgumentException("SteamCMD 快取目錄不可為空白。", nameof(steamCmdDirectory));
        }

        if (platform.IsAppleSilicon && !platform.IsRosetta2Installed)
        {
            throw new SteamCmdBootstrapException(
                "偵測到 macOS Apple Silicon (Arm64) 但系統尚未安裝 Rosetta 2，無法執行 x86_64 版 SteamCMD。\n" +
                "請先在終端機執行以下指令安裝 Rosetta 2 後再重試：\n" +
                "  softwareupdate --install-rosetta --agree-to-license");
        }

        var (archiveUrl, executableName, isZip) = ResolvePlatformArchive();
        var executablePath = Path.Combine(steamCmdDirectory, executableName);

        if (File.Exists(executablePath))
        {
            return executablePath;
        }

        Directory.CreateDirectory(steamCmdDirectory);
        var archiveFileName = isZip ? "steamcmd.zip" : "steamcmd.tar.gz";
        var archivePath = Path.Combine(steamCmdDirectory, archiveFileName);

        try
        {
            await downloader.DownloadAsync(archiveUrl, archivePath, cancellationToken);
            ExtractArchive(archivePath, steamCmdDirectory, isZip);
        }
        finally
        {
            if (File.Exists(archivePath))
            {
                File.Delete(archivePath);
            }
        }

        if (!File.Exists(executablePath))
        {
            throw new SteamCmdBootstrapException(
                $"SteamCMD 解壓縮完成，但找不到預期的執行檔：{executablePath}");
        }

        EnsureUnixExecutablePermission(executablePath);
        return executablePath;
    }

    private (string ArchiveUrl, string ExecutableName, bool IsZip) ResolvePlatformArchive()
    {
        if (platform.IsWindows)
        {
            return (WindowsArchiveUrl, "steamcmd.exe", true);
        }

        if (platform.IsMacOs)
        {
            return (MacOsArchiveUrl, "steamcmd.sh", false);
        }

        if (platform.IsLinux)
        {
            return (LinuxArchiveUrl, "steamcmd.sh", false);
        }

        throw new SteamCmdBootstrapException($"不支援的作業系統平台：{platform.OsPlatform}");
    }

    private static void ExtractArchive(string archivePath, string destinationDirectory, bool isZip)
    {
        if (isZip)
        {
            ZipFile.ExtractToDirectory(archivePath, destinationDirectory, overwriteFiles: true);
            return;
        }

        using var fileStream = File.OpenRead(archivePath);
        using var gzipStream = new GZipStream(fileStream, CompressionMode.Decompress);
        TarFile.ExtractToDirectory(gzipStream, destinationDirectory, overwriteFiles: true);
    }

    private static void EnsureUnixExecutablePermission(string executablePath)
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var mode = File.GetUnixFileMode(executablePath);
        File.SetUnixFileMode(executablePath, mode | UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute);
    }
}
