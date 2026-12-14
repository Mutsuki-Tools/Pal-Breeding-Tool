using System.Security.Cryptography;
using System.Text;
using PalworldExtractor.Cli.Extract;

namespace PalworldExtractor.Cli.Assets;

public sealed record PalIconLookupContext(
    IReadOnlyList<PalRecord> Pals,
    IReadOnlyDictionary<string, LocalizationLocaleDocument> Localizations,
    IReadOnlyDictionary<string, string> OfficialIconAssetPaths);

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

public sealed record PalIconAssetBundle(
    string ProviderId,
    string SourceName,
    string LicenseId,
    string Format,
    int MaxWidth,
    int MaxHeight,
    IReadOnlyDictionary<string, ProcessedPalIcon> Icons)
{
    public long TotalBytes => Icons.Values.Sum(i => (long)i.WebpBytes.Length);

    public string ComputeAggregateSha256()
    {
        var sb = new StringBuilder();
        foreach (var (palId, icon) in Icons.OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            sb.Append(palId);
            sb.Append(':');
            sb.Append(icon.Sha256);
            sb.Append('\n');
        }

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString()));
        return Convert.ToHexStringLower(hash);
    }
}

public sealed record PalIconsManifestEntry(
    string Directory,
    string Format,
    int Count,
    int ExpectedCount,
    double CoveragePercent,
    long TotalBytes,
    int MaxWidth,
    int MaxHeight,
    string Source,
    string License,
    string Sha256);

public sealed record ManifestAssetsDocument(
    PalIconsManifestEntry? PalIcons = null,
    IReadOnlyDictionary<string, GameIconManifestEntry>? Icons = null);

public static class AssetLicensePolicy
{
    public static IReadOnlySet<string> AllowedLicenseIds => LocalizationLicensePolicy.AllowedLicenseIds;

    public static bool IsAllowed(string? licenseId) =>
        !string.IsNullOrWhiteSpace(licenseId) && AllowedLicenseIds.Contains(licenseId);

    public static void EnsureCompliant(string sourceName, string licenseId)
    {
        if (string.IsNullOrWhiteSpace(sourceName))
        {
            throw new InvalidDataException("帕魯頭像補齊來源 (IPalIconSourceProvider) 缺少 SourceName。");
        }

        if (!IsAllowed(licenseId))
        {
            throw new InvalidDataException(
                $"帕魯頭像補齊來源「{sourceName}」之授權「{licenseId}」不符合 ADR-0001 規範（僅允許本機官方客戶端或 MIT / Apache-2.0 / BSD / CC0 等寬鬆授權，嚴格排除非商業與 GPL 來源）。");
        }
    }

    public static void EnsureCompliant(IPalIconSourceProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        EnsureCompliant(provider.SourceName, provider.LicenseId);
    }
}
