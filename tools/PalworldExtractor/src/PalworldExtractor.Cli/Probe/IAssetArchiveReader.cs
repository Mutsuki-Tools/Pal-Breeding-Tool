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

public sealed record TextureDataReadResult(
    bool Succeeded,
    int Width,
    int Height,
    string? Format,
    byte[]? BulkData,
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

public sealed record PackageJsonResult(bool Succeeded, string? Json, string? Error);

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
    TextureDataReadResult ReadTexture(string virtualPath) => new(false, 0, 0, null, null, "此封裝檔讀取器不支援貼圖像素讀取。");
    LocresProbeInfo InspectLocres(string virtualPath);

    /// <summary>讀取 pak 中一個檔案的原始位元組（不解析）；找不到時回傳 null。</summary>
    byte[]? ReadRawFile(string virtualPath) => null;

    /// <summary>把一個套件的全部 export 以 CUE4Parse 的 JSON 格式（與 FModel 相同）序列化，作為第一手原始匯出。</summary>
    PackageJsonResult ExportPackageJson(string virtualPath) => new(false, null, "此封裝檔讀取器不支援 JSON 匯出。");
}
