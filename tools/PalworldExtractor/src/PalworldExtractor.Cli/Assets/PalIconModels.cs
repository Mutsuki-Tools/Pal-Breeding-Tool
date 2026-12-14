namespace PalworldExtractor.Cli.Assets;

public sealed record RawPalIconData(
    string PalId,
    byte[] ImageBytes,
    int Width = 0,
    int Height = 0,
    bool IsRawRgba32 = false);

public sealed record ProcessedPalIcon(
    string PalId,
    byte[] WebpBytes,
    int Width,
    int Height,
    string Sha256);

public sealed record ManifestAssetsDocument(
    IReadOnlyDictionary<string, GameIconManifestEntry>? Icons = null);
