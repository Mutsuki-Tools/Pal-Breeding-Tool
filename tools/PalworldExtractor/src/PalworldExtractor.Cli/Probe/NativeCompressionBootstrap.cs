using System.IO.Compression;
using System.Runtime.InteropServices;
using CUE4Parse.Compression;
using PalworldExtractor.Cli.Common;
using PalworldExtractor.Cli.Steam;

namespace PalworldExtractor.Cli.Probe;

public static class NativeCompressionBootstrap
{
    private const string OodleUeReleaseBaseUrl = "https://github.com/WorkingRobot/OodleUE/releases/download/2026-06-04-1357";
    private static readonly HttpClient SharedHttpClient = new() { Timeout = TimeSpan.FromMinutes(3) };

    public static void EnsureInitialized(string nativeLibCacheDir, PlatformInfo? platform = null)
    {
        Directory.CreateDirectory(nativeLibCacheDir);
        var currentPlatform = platform ?? PlatformInfo.DetectCurrent();

        try
        {
            if (ZlibHelper.Instance is null)
            {
                var zlibPath = Path.Combine(nativeLibCacheDir, ZlibHelper.DLL_NAME);
                if (!File.Exists(zlibPath))
                {
                    ZlibHelper.DownloadDll(zlibPath);
                }

                if (File.Exists(zlibPath))
                {
                    ZlibHelper.Initialize(zlibPath);
                }
            }
        }
        catch
        {
            // Managed fallback remains available for standard Zlib streams.
        }

        if (OodleHelper.Instance is null)
        {
            var oodlePath = EnsureOodleLibrary(nativeLibCacheDir, currentPlatform);
            OodleHelper.Initialize(oodlePath);
        }
    }

    private static string EnsureOodleLibrary(string nativeLibCacheDir, PlatformInfo platform)
    {
        var (zipName, libraryExtension, localFileName) = ResolveOodleUeAsset(platform);
        var destinationPath = Path.Combine(nativeLibCacheDir, localFileName);
        if (File.Exists(destinationPath))
        {
            return destinationPath;
        }

        var url = $"{OodleUeReleaseBaseUrl}/{zipName}";
        using var response = SharedHttpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead).GetAwaiter().GetResult();
        response.EnsureSuccessStatusCode();

        using var memoryStream = new MemoryStream();
        using (var responseStream = response.Content.ReadAsStream())
        {
            responseStream.CopyTo(memoryStream);
        }

        memoryStream.Position = 0;
        using var zip = new ZipArchive(memoryStream, ZipArchiveMode.Read);
        var entry = zip.Entries.FirstOrDefault(e =>
            e.FullName.EndsWith(libraryExtension, StringComparison.OrdinalIgnoreCase) &&
            e.Name.Contains("oodle", StringComparison.OrdinalIgnoreCase));

        if (entry is null)
        {
            throw new FileNotFoundException($"在 OodleUE 壓縮檔 ({zipName}) 中找不到 {libraryExtension} 動態函式庫。");
        }

        using (var entryStream = entry.Open())
        using (var fileStream = File.Create(destinationPath))
        {
            entryStream.CopyTo(fileStream);
        }

        FilePermissions.EnsureUnixExecutable(destinationPath);
        return destinationPath;
    }

    private static (string ZipName, string LibraryExtension, string LocalFileName) ResolveOodleUeAsset(PlatformInfo platform)
    {
        var isArm64 = platform.ProcessArchitecture == Architecture.Arm64;

        if (platform.IsWindows)
        {
            return isArm64
                ? ("msvc-arm64-release.zip", ".dll", "oodle-data-shared.dll")
                : ("clang-cl-x64-release.zip", ".dll", "oodle-data-shared.dll");
        }

        if (platform.IsMacOs)
        {
            return isArm64
                ? ("clang-arm64-release.zip", ".dylib", "liboodle-data-shared.dylib")
                : ("clang-x64-release.zip", ".dylib", "liboodle-data-shared.dylib");
        }

        if (platform.IsLinux)
        {
            return isArm64
                ? ("gcc-arm64-release.zip", ".so", "liboodle-data-shared.so")
                : ("gcc-x64-release.zip", ".so", "liboodle-data-shared.so");
        }

        throw new PlatformNotSupportedException($"不支援的 Oodle 平台：{platform.OsPlatform}");
    }
}
