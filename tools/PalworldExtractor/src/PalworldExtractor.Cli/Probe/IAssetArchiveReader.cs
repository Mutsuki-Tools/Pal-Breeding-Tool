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

public interface IAssetArchiveReader : IDisposable
{
    bool UsedUsmap { get; }
    string? UsmapPath { get; }

    IReadOnlyCollection<string> ListMountedFiles();
    TableReadResult ReadDataTable(string virtualPath);
    TextureProbeInfo InspectTexture(string virtualPath);
    LocresProbeInfo InspectLocres(string virtualPath);
}
