namespace PalworldExtractor.Cli.Extract;

public static class LocalizationTableNames
{
    public const string PalName = "DT_PalNameText_Common";
    public const string PalLongDesc = "DT_PalLongDescriptionText";
    public const string PalFirstActivatedInfo = "DT_PalFirstActivatedInfoText";
    public const string ItemName = "DT_ItemNameText_Common";
    public const string ItemDesc = "DT_ItemDescriptionText_Common";
    public const string SkillName = "DT_SkillNameText_Common";
    public const string SkillDesc = "DT_SkillDescText_Common";
    public const string LabResearch = "DT_LabResearchText";
    public const string UiCommon = "DT_UI_Common_Text_Common";
    public const string MapObjectName = "DT_MapObjectNameText_Common";

    public static readonly IReadOnlyList<string> All =
    [
        PalName,
        PalLongDesc,
        PalFirstActivatedInfo,
        ItemName,
        ItemDesc,
        SkillName,
        SkillDesc,
        LabResearch,
        UiCommon,
        MapObjectName,
    ];
}

public static class LocalizationTextQuality
{
    public static bool IsMissingOrPlaceholder(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        var trimmed = value.Trim();
        return trimmed == "-" ||
            trimmed.Equals("zh-hant text", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals("zh_hant_text", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals("zh-hans text", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals("en text", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals("ja text", StringComparison.OrdinalIgnoreCase);
    }
}

public sealed record LocaleSourceDescriptor(
    string Locale,
    string TextTablePrefix);

public sealed record LocalizedNameDesc(
    string Name,
    string? Description);

public sealed record LocalizedPassiveEntry(
    string Name,
    string? Description,
    string? Summary);

public sealed record LocalizedLabResearchEntry(
    string Name,
    string? EffectDescription);

public sealed record LocalizationLocaleDocument(
    string Locale,
    string Source,
    IReadOnlyDictionary<string, string> Elements,
    IReadOnlyDictionary<string, LocalizedNameDesc> WorkSuitabilities,
    IReadOnlyDictionary<string, LocalizedNameDesc> Pals,
    IReadOnlyDictionary<string, LocalizedPassiveEntry> Passives,
    IReadOnlyDictionary<string, LocalizedNameDesc> ActiveSkills,
    IReadOnlyDictionary<string, LocalizedNameDesc> PartnerSkills,
    IReadOnlyDictionary<string, LocalizedNameDesc> Items,
    IReadOnlyDictionary<string, LocalizedLabResearchEntry> LabResearch)
{
    public int ComputeEntryCount() =>
        (Elements?.Count ?? 0) +
        (WorkSuitabilities?.Count ?? 0) +
        (Pals?.Count ?? 0) +
        (Passives?.Count ?? 0) +
        (ActiveSkills?.Count ?? 0) +
        (PartnerSkills?.Count ?? 0) +
        (Items?.Count ?? 0) +
        (LabResearch?.Count ?? 0);
}
