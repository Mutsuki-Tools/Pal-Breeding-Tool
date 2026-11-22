using PalworldExtractor.Cli.Probe;

namespace PalworldExtractor.Cli.Extract;

/// <summary>
/// Pluggable localization fallback provider adhering strictly to ADR-0001
/// (only official local client or permissive open-source licenses such as MIT/Apache-2.0/BSD/CC0;
/// non-commercial and GPL/copyleft sources are rejected).
/// </summary>
public interface ILocalizationFallbackProvider
{
    string SourceName { get; }
    string LicenseId { get; }

    /// <summary>
    /// Attempts to load text tables (table base name -> rowKey -> localized text) for the given locale.
    /// Returns null if this provider does not have data for the requested locale.
    /// </summary>
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? TryLoadLocaleTables(string locale);
}

public static class LocalizationLicensePolicy
{
    public static readonly IReadOnlySet<string> AllowedLicenseIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Official-Local-Client",
        "MIT",
        "Apache-2.0",
        "BSD-2-Clause",
        "BSD-3-Clause",
        "ISC",
        "CC0-1.0",
        "Unlicense",
    };

    public static void EnsureCompliant(ILocalizationFallbackProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);

        if (string.IsNullOrWhiteSpace(provider.SourceName))
        {
            throw new InvalidDataException("本地化補齊來源 (ILocalizationFallbackProvider) 缺少 SourceName。");
        }

        if (string.IsNullOrWhiteSpace(provider.LicenseId) || !AllowedLicenseIds.Contains(provider.LicenseId))
        {
            throw new InvalidDataException(
                $"本地化補齊來源「{provider.SourceName}」之授權「{provider.LicenseId}」不符合 ADR-0001 規範（僅允許本機官方客戶端或 MIT / Apache-2.0 / BSD / CC0 等寬鬆授權，嚴格排除非商業與 GPL 來源）。");
        }
    }
}

/// <summary>
/// Optional ADR-0001 compliant fallback that reads missing locale text DataTables from a local official Steam client archive.
/// Supports both default and custom locale descriptors.
/// </summary>
public sealed class LocalClientLocalizationFallbackProvider(
    IAssetArchiveReader clientReader,
    IReadOnlyList<LocaleSourceDescriptor>? localeDescriptors = null) : ILocalizationFallbackProvider
{
    public string SourceName => "Palworld Local Steam Client";
    public string LicenseId => "Official-Local-Client";

    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? TryLoadLocaleTables(string locale)
    {
        var descriptors = localeDescriptors ?? CoreSchemaConstants.DefaultLocaleDescriptors;
        var descriptor = descriptors.FirstOrDefault(d => d.Locale.Equals(locale, StringComparison.OrdinalIgnoreCase))
            ?? new LocaleSourceDescriptor(locale, $"Pal/Content/L10N/{locale}/Pal/DataTable/Text/");

        var mountedSet = clientReader.ListMountedFiles()
            .Select(p => p.Replace('\\', '/').TrimStart('/'))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var (tables, totalRows) = LocalizationExtractor.ReadArchiveLocaleTables(clientReader, mountedSet, descriptor);
        if (totalRows == 0)
        {
            return null;
        }

        return tables.ToDictionary(
            kv => kv.Key,
            kv => (IReadOnlyDictionary<string, string>)kv.Value,
            StringComparer.OrdinalIgnoreCase);
    }
}
