using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using CUE4Parse.Compression;
using PalworldExtractor.Cli.Common;
using PalworldExtractor.Cli.Steam;

namespace PalworldExtractor.Cli.Probe;

public sealed class NativeLibraryVerificationException(string message) : Exception(message);

public static class NativeCompressionBootstrap
{
    private static readonly HttpClient SharedHttpClient = new() { Timeout = TimeSpan.FromMinutes(3) };

    public static void EnsureInitialized(string nativeLibCacheDir, PlatformInfo? platform = null)
    {
        var currentPlatform = platform ?? PlatformInfo.DetectCurrent();

        // zlib 不自動下載（來源未經維護者同意）。Palworld 的 pak 只用 None 與 Oodle；
        // 若維護者自行放了 zlib 原生庫就載入，否則由 CUE4Parse 的受控實作處理標準 Zlib。
        try
        {
            var zlibPath = Path.Combine(nativeLibCacheDir, ZlibHelper.DLL_NAME);
            if (ZlibHelper.Instance is null && File.Exists(zlibPath))
            {
                ZlibHelper.Initialize(zlibPath);
            }
        }
        catch
        {
            // Managed fallback remains available for standard Zlib streams.
        }

        if (OodleHelper.Instance is null)
        {
            byte[] Download(string url)
            {
                using var response = SharedHttpClient.GetAsync(url).GetAwaiter().GetResult();
                response.EnsureSuccessStatusCode();
                return response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();
            }

            // macOS 沒有發布版二進位，改在本機從核准的原始碼建置；其他平台用固定雜湊的發布版。
            var libraryPath = OodleSourceBuilder.PlanFor(currentPlatform) is not null
                ? new OodleSourceBuilder(Download, new ProcessCommandRunner()).Ensure(nativeLibCacheDir, currentPlatform)
                : new OodleLibraryInstaller(Download).Ensure(nativeLibCacheDir, currentPlatform);
            OodleHelper.Initialize(libraryPath);
        }
    }
}

/// <summary>
/// 取得 Oodle 原生解壓縮函式庫（Windows、Linux）：只從 GitHub <c>WorkingRobot/OodleUE</c> 的固定發布版下載，
/// 並核對寫死的壓縮檔 SHA-256（取自發布頁，維護者已同意）；不符即拒絕，不寫入任何檔案。
/// 解出的函式庫旁會寫一個驗證紀錄，之後只有紀錄與檔案雜湊都吻合才沿用，否則重新下載驗證。
/// </summary>
public sealed class OodleLibraryInstaller(Func<string, byte[]> download, IReadOnlyDictionary<string, string>? pinnedZipSha256 = null)
{
    public const string ReleaseBaseUrl = "https://github.com/WorkingRobot/OodleUE/releases/download/2026-06-04-1357";

    public static IReadOnlyDictionary<string, string> PinnedZipSha256 { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["clang-cl-x64-release.zip"] = "37f816a3e8f5a65a11f6defc8c28c0508287602767741ba4803c6a21a62a877b",
        ["msvc-arm64-release.zip"] = "dc6c93af3b8dc4d7a176d838487aa5d0f540aad94197e296d5adabad0b0a8e8e",
        ["gcc-x64-release.zip"] = "458c66945ea6124d4f6fcf64cec5601ab230f61f6677a6ecab6cca621a9d0e11",
        ["gcc-arm64-release.zip"] = "fb698deb4f725ade94e2dfe16d9628e13a6a699cc21fc4c3d742bd061a065f40",
    };

    private readonly IReadOnlyDictionary<string, string> _pinned = pinnedZipSha256 ?? PinnedZipSha256;

    private sealed record VerificationRecord(string Zip, string ZipSha256, string LibrarySha256);

    public string Ensure(string nativeLibDir, PlatformInfo platform)
    {
        var (zipName, libraryExtension, localFileName) = ResolveAsset(platform);
        if (!_pinned.TryGetValue(zipName, out var expectedZipSha))
        {
            throw new NativeLibraryVerificationException($"沒有 {zipName} 的固定 SHA-256，拒絕下載 Oodle。");
        }

        var destinationPath = Path.Combine(nativeLibDir, localFileName);
        var recordPath = destinationPath + ".verified.json";
        if (IsVerified(destinationPath, recordPath, zipName, expectedZipSha))
        {
            return destinationPath;
        }

        var url = $"{ReleaseBaseUrl}/{zipName}";
        var zipBytes = download(url);
        var actualZipSha = Convert.ToHexStringLower(SHA256.HashData(zipBytes));
        if (!string.Equals(actualZipSha, expectedZipSha, StringComparison.OrdinalIgnoreCase))
        {
            throw new NativeLibraryVerificationException(
                $"Oodle 壓縮檔 SHA-256 不符，拒絕載入：{url}\n  預期：{expectedZipSha}\n  實際：{actualZipSha}\n" +
                "  可能是下載損毀或發布檔被替換。請先確認來源，再決定是否更新程式中的固定雜湊。");
        }

        using var zip = new ZipArchive(new MemoryStream(zipBytes), ZipArchiveMode.Read);
        var entry = zip.Entries.FirstOrDefault(e =>
            e.FullName.EndsWith(libraryExtension, StringComparison.OrdinalIgnoreCase) &&
            e.Name.Contains("oodle", StringComparison.OrdinalIgnoreCase))
            ?? throw new NativeLibraryVerificationException(
                $"OodleUE 壓縮檔 {zipName}（SHA-256 已核對）中沒有本平台的 {libraryExtension} 動態函式庫，內容為：" +
                string.Join("、", zip.Entries.Select(e => e.FullName)) +
                "。這個發布版沒有本平台的建置（例如 clang-* 是 Linux 建置），無法讀取 Oodle 壓縮的 pak。");

        Directory.CreateDirectory(nativeLibDir);
        using (var entryStream = entry.Open())
        using (var fileStream = File.Create(destinationPath))
        {
            entryStream.CopyTo(fileStream);
        }

        FilePermissions.EnsureUnixExecutable(destinationPath);
        var record = new VerificationRecord(zipName, actualZipSha, HashFile(destinationPath));
        File.WriteAllText(recordPath, JsonSerializer.Serialize(record, JsonDefaults.PrettyUtf8));
        return destinationPath;
    }

    private static bool IsVerified(string libraryPath, string recordPath, string zipName, string expectedZipSha)
    {
        if (!File.Exists(libraryPath) || !File.Exists(recordPath))
        {
            return false;
        }

        try
        {
            var record = JsonSerializer.Deserialize<VerificationRecord>(File.ReadAllText(recordPath), JsonDefaults.PrettyUtf8);
            return record is not null &&
                   record.Zip == zipName &&
                   string.Equals(record.ZipSha256, expectedZipSha, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(record.LibrarySha256, HashFile(libraryPath), StringComparison.OrdinalIgnoreCase);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static string HashFile(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }

    private static (string ZipName, string LibraryExtension, string LocalFileName) ResolveAsset(PlatformInfo platform)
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
            // 發布版的 clang-* 壓縮檔是 Linux 建置，沒有 macOS 版本（2026-12-14 實測）。
            throw new NativeLibraryVerificationException(
                "OodleUE 發布版沒有 macOS 建置；macOS 改由 OodleSourceBuilder 從原始碼在本機編譯。");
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
