using System.Collections;
using System.IO.Compression;
using System.Runtime.InteropServices;
using CUE4Parse.Compression;
using CUE4Parse.Encryption.Aes;
using CUE4Parse.FileProvider;
using CUE4Parse.MappingsProvider;
using CUE4Parse.UE4.Assets.Exports;
using CUE4Parse.UE4.Assets.Exports.Engine;
using CUE4Parse.UE4.Assets.Exports.Texture;
using CUE4Parse.UE4.Assets.Objects;
using CUE4Parse.UE4.Assets.Objects.Properties;
using CUE4Parse.UE4.Localization;
using CUE4Parse.UE4.Objects.Core.i18N;
using CUE4Parse.UE4.Objects.Core.Misc;
using CUE4Parse.UE4.Objects.UObject;
using CUE4Parse.UE4.Versions;

namespace PalworldExtractor.Cli.Probe;

public sealed class Cue4ParseAssetArchiveReader : IAssetArchiveReader
{
    private const string OodleUeReleaseBaseUrl = "https://github.com/WorkingRobot/OodleUE/releases/download/2026-06-04-1357";
    private static readonly HttpClient SharedHttpClient = new() { Timeout = TimeSpan.FromMinutes(3) };

    private readonly DefaultFileProvider _provider;

    public bool UsedUsmap { get; }
    public string? UsmapPath { get; }

    public Cue4ParseAssetArchiveReader(string pakDirectory, string? usmapPath = null, string? nativeLibCacheDir = null)
    {
        if (!Directory.Exists(pakDirectory))
        {
            throw new DirectoryNotFoundException($"找不到封裝檔目錄：{pakDirectory}");
        }

        if (!string.IsNullOrWhiteSpace(usmapPath) && !File.Exists(usmapPath))
        {
            throw new FileNotFoundException($"找不到指定的 .usmap 映射檔：{usmapPath}", usmapPath);
        }

        InitializeCompressionHelpers(nativeLibCacheDir ?? Path.Combine(Path.GetTempPath(), "palworld-extractor-native"));

        var versions = new VersionContainer(EGame.GAME_UE5_1);
        _provider = new DefaultFileProvider(pakDirectory, SearchOption.AllDirectories, versions, StringComparer.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(usmapPath))
        {
            var fullUsmapPath = Path.GetFullPath(usmapPath);
            _provider.MappingsContainer = new FileUsmapTypeMappingsProvider(fullUsmapPath);
            UsedUsmap = true;
            UsmapPath = fullUsmapPath;
        }

        _provider.Initialize();
        _provider.SubmitKey(new FGuid(), new FAesKey("0x0000000000000000000000000000000000000000000000000000000000000000"));
        _provider.Mount();
    }

    public IReadOnlyCollection<string> ListMountedFiles() => _provider.Files.Keys.ToList();

    public TableReadResult ReadDataTable(string virtualPath)
    {
        try
        {
            var package = _provider.LoadPackage(virtualPath);
            var exports = package.GetExports().ToList();
            var dataTable = exports.OfType<UDataTable>().FirstOrDefault();

            if (dataTable is null)
            {
                var exportTypes = string.Join(", ", exports.Select(e => e.ExportType).Distinct());
                return TableReadResult.Fail($"封裝內找不到 UDataTable（實際 Export 類型：{exportTypes}）");
            }

            var rows = new Dictionary<string, IReadOnlyDictionary<string, object?>>(StringComparer.Ordinal);
            foreach (var (rowKey, rowStruct) in dataTable.RowMap)
            {
                var fields = new Dictionary<string, object?>(StringComparer.Ordinal);
                foreach (var property in rowStruct.Properties)
                {
                    fields[property.Name.Text] = ConvertValue(property.Tag?.GenericValue);
                }

                rows[rowKey.Text] = fields;
            }

            return TableReadResult.Ok(rows);
        }
        catch (Exception ex)
        {
            return TableReadResult.Fail($"{ex.GetType().Name}: {ex.Message}");
        }
    }

    public TextureProbeInfo InspectTexture(string virtualPath)
    {
        try
        {
            var package = _provider.LoadPackage(virtualPath);
            var texture = package.GetExports().OfType<UTexture2D>().FirstOrDefault();
            if (texture is null)
            {
                return new TextureProbeInfo(false, 0, 0, null, 0, false, "封裝內找不到 UTexture2D");
            }

            var mips = texture.PlatformData?.Mips;
            var mipCount = mips?.Length ?? 0;
            var hasPixels = mips is not null && mips.Any(m => m.BulkData?.Data is { Length: > 0 });
            return new TextureProbeInfo(
                Succeeded: true,
                SizeX: texture.PlatformData?.SizeX ?? 0,
                SizeY: texture.PlatformData?.SizeY ?? 0,
                Format: texture.Format.ToString(),
                MipCount: mipCount,
                HasPixelData: hasPixels,
                Error: null);
        }
        catch (Exception ex)
        {
            return new TextureProbeInfo(false, 0, 0, null, 0, false, $"{ex.GetType().Name}: {ex.Message}");
        }
    }

    public LocresProbeInfo InspectLocres(string virtualPath)
    {
        try
        {
            if (!_provider.TryCreateReader(virtualPath, out var archive))
            {
                return new LocresProbeInfo(false, 0, 0, [], $"找不到 .locres 檔案：{virtualPath}");
            }

            var locres = new FTextLocalizationResource(archive);
            var totalEntries = 0;
            var samples = new List<string>();
            foreach (var (ns, entries) in locres.Entries)
            {
                totalEntries += entries.Count;
                foreach (var (key, entry) in entries)
                {
                    if (samples.Count >= 10)
                    {
                        break;
                    }

                    var keyText = key.Str ?? string.Empty;
                    if (keyText.Contains("PAL_NAME", StringComparison.OrdinalIgnoreCase) || samples.Count < 3)
                    {
                        samples.Add($"{ns.Str}:{keyText}={entry.LocalizedString}");
                    }
                }
            }

            return new LocresProbeInfo(
                Succeeded: true,
                NamespaceCount: locres.Entries.Count,
                EntryCount: totalEntries,
                SampleEntries: samples,
                Error: null);
        }
        catch (Exception ex)
        {
            return new LocresProbeInfo(false, 0, 0, [], $"{ex.GetType().Name}: {ex.Message}");
        }
    }

    public void Dispose()
    {
        _provider.Dispose();
    }

    private static void InitializeCompressionHelpers(string nativeLibCacheDir)
    {
        Directory.CreateDirectory(nativeLibCacheDir);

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
            var oodlePath = EnsureOodleLibrary(nativeLibCacheDir);
            OodleHelper.Initialize(oodlePath);
        }
    }

    private static string EnsureOodleLibrary(string nativeLibCacheDir)
    {
        var (zipName, libraryExtension, localFileName) = ResolveOodleUeAsset();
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

        if (!OperatingSystem.IsWindows())
        {
            var mode = File.GetUnixFileMode(destinationPath);
            File.SetUnixFileMode(destinationPath, mode | UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute);
        }

        return destinationPath;
    }

    private static (string ZipName, string LibraryExtension, string LocalFileName) ResolveOodleUeAsset()
    {
        var arch = RuntimeInformation.ProcessArchitecture;
        if (OperatingSystem.IsWindows())
        {
            return arch == Architecture.Arm64
                ? ("msvc-arm64-release.zip", ".dll", "oodle-data-shared.dll")
                : ("clang-cl-x64-release.zip", ".dll", "oodle-data-shared.dll");
        }

        if (OperatingSystem.IsMacOS())
        {
            return arch == Architecture.Arm64
                ? ("clang-arm64-release.zip", ".dylib", "liboodle-data-shared.dylib")
                : ("clang-x64-release.zip", ".dylib", "liboodle-data-shared.dylib");
        }

        if (OperatingSystem.IsLinux())
        {
            return arch == Architecture.Arm64
                ? ("gcc-arm64-release.zip", ".so", "liboodle-data-shared.so")
                : ("gcc-x64-release.zip", ".so", "liboodle-data-shared.so");
        }

        throw new PlatformNotSupportedException($"不支援的 Oodle 平台：{RuntimeInformation.OSDescription}");
    }

    private static object? ConvertValue(object? raw)
    {
        if (raw is null)
        {
            return null;
        }

        return raw switch
        {
            bool or byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal => raw,
            string s => s,
            FName name => name.Text,
            FText text => text.Text,
            FPackageIndex packageIndex => packageIndex.Name,
            FSoftObjectPath softPath => softPath.AssetPathName.Text,
            FStructFallback structFallback => SummarizeStruct(structFallback),
            UScriptArray array => SummarizeEnumerable(array.Properties.Select(p => ConvertValue(p.GenericValue))),
            FPropertyTagType tagType => ConvertValue(tagType.GenericValue),
            IEnumerable enumerable => SummarizeEnumerable(enumerable.Cast<object?>().Select(ConvertValue)),
            _ => raw.ToString(),
        };
    }

    private static string SummarizeStruct(FStructFallback structFallback)
    {
        var pairs = structFallback.Properties
            .Take(8)
            .Select(p => $"{p.Name.Text}={ConvertValue(p.Tag?.GenericValue)}");
        return "{" + string.Join(", ", pairs) + "}";
    }

    private static string SummarizeEnumerable(IEnumerable<object?> items) =>
        "[" + string.Join(", ", items.Take(8).Select(i => i?.ToString() ?? "null")) + "]";
}
