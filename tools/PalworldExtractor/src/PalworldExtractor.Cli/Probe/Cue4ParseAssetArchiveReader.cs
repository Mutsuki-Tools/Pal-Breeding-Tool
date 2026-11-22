using System.Collections;
using CUE4Parse.Encryption.Aes;
using CUE4Parse.FileProvider;
using CUE4Parse.MappingsProvider;
using CUE4Parse.UE4.Assets.Exports.Engine;
using CUE4Parse.UE4.Assets.Exports.Texture;
using CUE4Parse.UE4.Assets.Objects;
using CUE4Parse.UE4.Assets.Objects.Properties;
using CUE4Parse.UE4.Localization;
using CUE4Parse.UE4.Objects.Core.i18N;
using CUE4Parse.UE4.Objects.Core.Misc;
using CUE4Parse.UE4.Objects.UObject;
using CUE4Parse.UE4.Versions;
using PalworldExtractor.Cli.Common;

namespace PalworldExtractor.Cli.Probe;

public sealed class Cue4ParseAssetArchiveReader : IAssetArchiveReader
{
    private readonly DefaultFileProvider _provider;

    public bool UsedUsmap { get; }
    public string? UsmapPath { get; }

    public Cue4ParseAssetArchiveReader(ArchiveOpenOptions options)
    {
        if (!Directory.Exists(options.PakDirectory))
        {
            throw new DirectoryNotFoundException($"找不到封裝檔目錄：{options.PakDirectory}");
        }

        if (!string.IsNullOrWhiteSpace(options.UsmapPath) && !File.Exists(options.UsmapPath))
        {
            throw new FileNotFoundException($"找不到指定的 .usmap 映射檔：{options.UsmapPath}", options.UsmapPath);
        }

        NativeCompressionBootstrap.EnsureInitialized(options.NativeLibCacheDirectory);

        var versions = new VersionContainer(EGame.GAME_UE5_1);
        _provider = new DefaultFileProvider(options.PakDirectory, SearchOption.AllDirectories, versions, StringComparer.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(options.UsmapPath))
        {
            var fullUsmapPath = Path.GetFullPath(options.UsmapPath);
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
