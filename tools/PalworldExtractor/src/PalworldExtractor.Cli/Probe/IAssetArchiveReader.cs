namespace PalworldExtractor.Cli.Probe;

public sealed record TableReadResult(
    bool Succeeded,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> Rows,
    string? Error)
{
    public static TableReadResult Ok(IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> rows) =>
        new(true, rows, null);

    public static TableReadResult Fail(string error) =>
        new(false, new Dictionary<string, IReadOnlyDictionary<string, object?>>(), error);
}

public sealed record TextureProbeInfo(
    bool Succeeded,
    int SizeX,
    int SizeY,
    string? Format,
    int MipCount,
    bool HasPixelData,
    string? Error);

public sealed record LocresProbeInfo(
    bool Succeeded,
    int NamespaceCount,
    int EntryCount,
    IReadOnlyList<string> SampleEntries,
    string? Error);

public sealed record AssetExportData(
    string Name,
    string ExportType,
    string? SuperStructPath,
    IReadOnlyDictionary<string, object?> Properties);

public sealed record AssetExportsReadResult(
    bool Succeeded,
    IReadOnlyList<AssetExportData> Exports,
    string? Error)
{
    public static AssetExportsReadResult Ok(IReadOnlyList<AssetExportData> exports) =>
        new(true, exports, null);

    public static AssetExportsReadResult Fail(string error) =>
        new(false, [], error);
}

public interface IAssetArchiveReader : IDisposable
{
    bool UsedUsmap { get; }
    string? UsmapPath { get; }

    IReadOnlyCollection<string> ListMountedFiles();
    TableReadResult ReadDataTable(string virtualPath);
    TableReadResult ReadStructuredDataTable(string virtualPath) => ReadDataTable(virtualPath);
    AssetExportsReadResult ReadAssetExports(string virtualPath);
    string? ReadTextFile(string virtualPath);
    TextureProbeInfo InspectTexture(string virtualPath);
    LocresProbeInfo InspectLocres(string virtualPath);
}
