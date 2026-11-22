namespace PalworldExtractor.Cli.Probe;

public sealed record ProbeReport(
    DateTimeOffset ProbedAtUtc,
    string PakDirectory,
    string? BuildId,
    bool UsedUsmap,
    string? UsmapPath,
    int TotalMountedFiles,
    IReadOnlyList<TableProbeResult> TargetTables,
    IReadOnlyList<string> DiscoveredDataTablePaths,
    IReadOnlyList<string> DiscoveredBreedingDataAssets,
    MonsterParameterAnalysis? MonsterAnalysis,
    LocalizationProbeAnalysis Localization,
    IconAssetProbeAnalysis IconAssets);

public sealed record TableProbeResult(
    string TableName,
    string Category,
    bool Exists,
    string? VirtualPath,
    bool DeserializationSucceeded,
    bool DeserializedWithoutUsmap,
    string? Error,
    int RowCount,
    IReadOnlyList<string> Columns,
    IReadOnlyList<string> SampleRowKeys);

public sealed record MonsterParameterAnalysis(
    int TotalRows,
    IReadOnlyDictionary<string, MonsterCategorySummary> Categories,
    IReadOnlyDictionary<string, int> CandidateFilterCounts);

public sealed record MonsterCategorySummary(
    int Count,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, int>> FlagDistributions,
    IReadOnlyList<MonsterRowSample> Samples);

public sealed record MonsterRowSample(
    string RowKey,
    IReadOnlyDictionary<string, string?> Fields);

public sealed record LocalizationProbeAnalysis(
    IReadOnlyDictionary<string, LocaleResourceSummary> Locales,
    IReadOnlyList<string> AllDiscoveredLocresPaths,
    IReadOnlyList<string> TextDataTablePaths);

public sealed record LocaleResourceSummary(
    string Locale,
    bool HasLocres,
    bool HasL10nAssets,
    int MatchedFileCount,
    int GameLocresEntryCount,
    IReadOnlyList<string> GameLocresSamples,
    string? PalNameTablePath,
    int PalNameTableRowCount,
    IReadOnlyList<string> PalNameSamples,
    IReadOnlyList<string> SamplePaths);

public sealed record TextureSampleInspection(
    string VirtualPath,
    bool Succeeded,
    int SizeX,
    int SizeY,
    string? Format,
    int MipCount,
    bool HasPixelData,
    string? Error);

public sealed record IconAssetProbeAnalysis(
    bool HasPalIconTextures,
    int IconTextureCount,
    bool IconTexturesContainPixelData,
    IReadOnlyList<TextureSampleInspection> SampleTextureInspections,
    IReadOnlyList<string> SampleIconTexturePaths,
    bool IconDataTableExists,
    int IconDataTableRowCount,
    IReadOnlyList<string> SampleIconDataTableEntries);
