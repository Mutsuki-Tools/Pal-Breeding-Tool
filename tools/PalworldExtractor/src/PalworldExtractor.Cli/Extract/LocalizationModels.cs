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
    public const string PartnerSkillAppendText = "DT_PartnerSkillAppendText";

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
        PartnerSkillAppendText,
    ];
}

public static class LocalizationSystemKeys
{
    public static readonly IReadOnlyDictionary<string, string> WorkModeUiKeys =
        new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["Easy"] = "MONITORING_WORKHARD_LEVEL_0",
            ["Hard"] = "MONITORING_WORKHARD_LEVEL_2",
            ["Normal"] = "MONITORING_WORKHARD_LEVEL_1",
            ["VeryHard"] = "MONITORING_WORKHARD_LEVEL_3",
        };

    public static readonly IReadOnlyDictionary<string, string> CaptureSphereItemKeys =
        new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["Ancient_1"] = "ITEM_NAME_PalSphere_Ancient_1",
            ["Ancient_2"] = "ITEM_NAME_PalSphere_Ancient_2",
            ["Exotic"] = "ITEM_NAME_PalSphere_Exotic",
            ["Giga"] = "ITEM_NAME_PalSphere_Giga",
            ["Legend"] = "ITEM_NAME_PalSphere_Legend",
            ["Master"] = "ITEM_NAME_PalSphere_Master",
            ["Mega"] = "ITEM_NAME_PalSphere_Mega",
            ["Normal"] = "ITEM_NAME_PalSphere",
            ["Tera"] = "ITEM_NAME_PalSphere_Tera",
            ["Ultimate"] = "ITEM_NAME_PalSphere_Ultimate",
        };

    public static readonly IReadOnlyDictionary<string, string> StatUiKeys =
        new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["Attack"] = "COMMON_STATUS_RANGE_ATTACK",
            ["Defense"] = "COMMON_STATUS_DEFENCE",
            ["FoodAmount"] = "COMMON_STATUS_AMOUNT_FOOD",
            ["HP"] = "COMMON_STATUS_HP",
            ["Hunger"] = "COMMON_STATUS_HUNGER",
            ["Potential"] = "PAL_STATUS_POTENTIAL",
            ["Sanity"] = "COMMON_STATUS_SANITY",
            ["Stamina"] = "COMMON_STATUS_SP",
            ["Trust"] = "COMMON_STATUS_FRIENDSHIP",
            ["WorkSpeed"] = "COMMON_STATUS_SPEED",
        };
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

/// <summary>夥伴技能文字；DescriptionByRank 依 0★～4★ 共五級，Description 等於 0★ 那一級。</summary>
public sealed record LocalizedPartnerSkillEntry(
    string Name,
    string? Description,
    IReadOnlyList<string>? DescriptionByRank);

public sealed record LocalizedLabResearchEntry(
    string Name,
    string? EffectDescription);

public sealed record LocalizationLocaleDocument(
    string Locale,
    string Source,
    IReadOnlyDictionary<string, string> Elements,
    IReadOnlyDictionary<string, LocalizedNameDesc> WorkSuitabilities,
    IReadOnlyDictionary<string, string> StatusEffects,
    IReadOnlyDictionary<string, string> WorkModes,
    IReadOnlyDictionary<string, string> CaptureSpheres,
    IReadOnlyDictionary<string, string> Stats,
    IReadOnlyDictionary<string, LocalizedNameDesc> Pals,
    IReadOnlyDictionary<string, LocalizedPassiveEntry> Passives,
    IReadOnlyDictionary<string, LocalizedNameDesc> ActiveSkills,
    IReadOnlyDictionary<string, LocalizedPartnerSkillEntry> PartnerSkills,
    IReadOnlyDictionary<string, LocalizedNameDesc> Items,
    IReadOnlyDictionary<string, LocalizedLabResearchEntry> LabResearch)
{
    public int ComputeEntryCount() =>
        (Elements?.Count ?? 0) +
        (WorkSuitabilities?.Count ?? 0) +
        (StatusEffects?.Count ?? 0) +
        (WorkModes?.Count ?? 0) +
        (CaptureSpheres?.Count ?? 0) +
        (Stats?.Count ?? 0) +
        (Pals?.Count ?? 0) +
        (Passives?.Count ?? 0) +
        (ActiveSkills?.Count ?? 0) +
        (PartnerSkills?.Count ?? 0) +
        (Items?.Count ?? 0) +
        (LabResearch?.Count ?? 0);
}
