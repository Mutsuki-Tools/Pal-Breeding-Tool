using PalworldExtractor.Cli.Assets;

namespace PalworldExtractor.Cli.Extract;

public static class CoreSchemaConstants
{
    public const string SchemaVersion = "2.0.0";
    public const string OfficialServerSource = "Palworld Dedicated Server (Steam App 2394010)";

    /// <summary>資料來源（ADR-0005）：維護者持有的 Steam 版遊戲本體與 Windows 版專用伺服器，經 `unpack` 第一手拆包。</summary>
    public const string FirstHandSource = "Palworld game client and Windows dedicated server (maintainer-owned Steam copies), first-hand unpack";

    public static readonly IReadOnlyList<string> ImplementedWorkSuitabilities =
    [
        "Collection",
        "Cool",
        "Deforest",
        "EmitFlame",
        "GenerateElectricity",
        "Handcraft",
        "Mining",
        "MonsterFarm",
        "ProductMedicine",
        "Seeding",
        "Transport",
        "Watering",
    ];

    public static readonly IReadOnlyList<string> ExpectedCakeIds =
    [
        "Cake",
        "Cake02",
        "Cake03",
        "Cake04",
        "Cake05",
    ];

    public static readonly IReadOnlySet<string> ValidElements = new HashSet<string>(StringComparer.Ordinal)
    {
        "Normal",
        "Fire",
        "Water",
        "Leaf",
        "Electricity",
        "Ice",
        "Earth",
        "Dark",
        "Dragon",
    };

    public static readonly IReadOnlySet<string> ValidGenderValues = new HashSet<string>(StringComparer.Ordinal)
    {
        "any",
        "male",
        "female",
    };

    public static readonly IReadOnlySet<string> ValidSurgeryTiers = new HashSet<string>(StringComparer.Ordinal)
    {
        "none",
        "base",
        "reusable_chip",
        "consumable_chip",
    };

    public static readonly IReadOnlySet<string> ValidPassiveSourceCategories = new HashSet<string>(StringComparer.Ordinal)
    {
        "standard",
        "rare",
        "mutation",
        "world_tree",
        "legend",
        "raid",
        "emperor",
        "special",
    };

    public static readonly IReadOnlySet<string> ValidActiveSkillClassifications = new HashSet<string>(StringComparer.Ordinal)
    {
        "inheritable_with_fruit",
        "egg_only",
        "exclusive",
        "fruit_only",
    };

    public static readonly IReadOnlySet<string> ValidMountTypes = new HashSet<string>(StringComparer.Ordinal)
    {
        "none",
        "ground",
        "flying",
        "water",
        "glider",
    };

    public static readonly IReadOnlySet<string> ValidItemCategories = new HashSet<string>(StringComparer.Ordinal)
    {
        "defeat_drop",
        "ranch_drop",
        "breeding_cake",
        "work_book",
        "surgery_implant",
        "surgery_utility",
        "skill_fruit",
        "pal_egg",
        "pal_gear",
        "pal_soul",
        "awakening_item",
        "talent_fruit",
        "first_defeat_reward",
    };

    public static readonly IReadOnlySet<string> WorldAcquisitionSources = new HashSet<string>(StringComparer.Ordinal)
    {
        "wild_day",
        "wild_night",
        "field_boss",
        "dungeon",
        "fishing",
        "raid_egg",
        "cage",
        "merchant",
        "recruit",
    };

    public static readonly IReadOnlySet<string> BreedingAcquisitionSources = new HashSet<string>(StringComparer.Ordinal)
    {
        "breeding_standard",
        "breeding_unique",
        "breeding_mutation",
    };

    public static readonly IReadOnlySet<string> ValidAcquisitionSources = new HashSet<string>(
        WorldAcquisitionSources.Concat(BreedingAcquisitionSources).Append("breeding_only"),
        StringComparer.Ordinal);

    public static readonly IReadOnlySet<string> ValidTalentTypes = new HashSet<string>(StringComparer.Ordinal)
    {
        "HP",
        "Attack",
        "Defense",
    };

    public static readonly IReadOnlyList<LocaleSourceDescriptor> DefaultLocaleDescriptors =
    [
        new LocaleSourceDescriptor("zh-Hant", "Pal/Content/L10N/zh-Hant/Pal/DataTable/Text/"),
        new LocaleSourceDescriptor("en", "Pal/Content/L10N/en/Pal/DataTable/Text/"),
        new LocaleSourceDescriptor("ja", "Pal/Content/Pal/DataTable/Text/"),
    ];

    public static readonly IReadOnlyList<string> RequiredLocales =
        DefaultLocaleDescriptors.Select(d => d.Locale).ToList();

    public const string LocalizationModuleKeyPrefix = "l10n:";

    public static string GetLocaleModuleKey(string locale) => $"{LocalizationModuleKeyPrefix}{locale}";
}

public sealed record PalStats(
    int Hp,
    int MeleeAttack,
    int ShotAttack,
    int Defense,
    int Support,
    int CraftSpeed);

public sealed record PalMovement(
    int SlowWalkSpeed,
    int WalkSpeed,
    int RunSpeed,
    int RideSprintSpeed,
    int TransportSpeed,
    int SwimSpeed,
    int SwimDashSpeed,
    int Stamina);

public sealed record PalEggInfo(
    string Type,
    string ItemId,
    int Tier,
    string Size,
    double Scale,
    double HatchingSpeedDivisionRate);

public sealed record PalDefeatDrop(
    string ItemId,
    int MinLevel,
    double Rate,
    int MinQty,
    int MaxQty);

public sealed record PalFriendshipGrowth(
    double Hp,
    double ShotAttack,
    double Defense,
    double CraftSpeed);

public sealed record PalAcquisition(
    IReadOnlyList<string> Sources,
    int? WildLevelMin,
    int? WildLevelMax);

public sealed record PalRecord(
    string Id,
    string Tribe,
    int InternalIndex,
    int? PaldexNumber,
    string PaldexSuffix,
    string? OverrideNameTextId,
    bool IsInPaldeck,
    bool IsBreedable,
    bool IsStandardBreedable,
    bool IgnoreCombi,
    IReadOnlyList<string> Elements,
    bool IsNocturnal,
    string Size,
    string GenusCategory,
    int FoodAmount,
    int MaxFullStomach,
    double FullStomachDecreaseRate,
    int Rarity,
    int Price,
    PalStats Stats,
    double MaleProbability,
    int CombiRank,
    int CombiDuplicatePriority,
    PalEggInfo Egg,
    IReadOnlyDictionary<string, int> WorkSuitability,
    PalMovement Movement,
    IReadOnlyList<PalDefeatDrop> DefeatDrops,
    IReadOnlyList<string> RanchDrops,
    string? PartnerSkillId,
    PalFriendshipGrowth FriendshipGrowth,
    double CaptureRateCorrect,
    double ExpRatio,
    string? FirstDefeatRewardItemId,
    PalAcquisition Acquisition);

public sealed record EggRankThreshold(
    int MaxPalRarity,
    int Tier,
    string Size,
    double EggScale,
    double HatchingSpeedDivisionRate);

public sealed record BreedingRules(
    IReadOnlyList<double> TalentInheritWeights,
    IReadOnlyList<double> PassiveInheritWeights,
    IReadOnlyList<double> PassiveRandomAddWeights,
    double BossPalRate,
    int WorkSuitabilityMaxRank,
    IReadOnlyList<int> CondensationRequiredByStar,
    IReadOnlyList<EggRankThreshold> EggRankThresholds);

public sealed record MutationRules(
    string EggType,
    double BaseRate,
    int MinTalent,
    int InitialRank,
    bool GuaranteesAlpha,
    bool SkipsUniqueCombos,
    bool AllowsUniqueOnlyOffspring,
    double RankCoefficient,
    double RankDiffPenalty,
    double RandomCoefficient,
    string ConstantsSource);

public sealed record BreedingCakeRecord(
    string Id,
    int BreedCount,
    int TalentBonusMin,
    int TalentBonusMax,
    double MutationRateBonusPercent,
    int CombiRankBonus,
    bool InheritAllActiveSkills,
    int PassiveInheritCountOverride);

public sealed record UniqueBreedingCombo(
    string ParentA,
    string ParentB,
    string ParentGenderA,
    string ParentGenderB,
    string Child)
{
    public static (string Parent1, string Gender1, string Parent2, string Gender2) CanonicalizePair(
        string parentA,
        string genderA,
        string parentB,
        string genderB)
    {
        var cmp = StringComparer.OrdinalIgnoreCase.Compare(parentA, parentB);
        if (cmp > 0 || (cmp == 0 && StringComparer.OrdinalIgnoreCase.Compare(genderA, genderB) > 0))
        {
            return (parentB, genderB, parentA, genderA);
        }

        return (parentA, genderA, parentB, genderB);
    }

    public static string CanonicalDedupeKey(string parentA, string genderA, string parentB, string genderB)
    {
        var (p1, g1, p2, g2) = CanonicalizePair(parentA, genderA, parentB, genderB);
        return $"{p1.ToUpperInvariant()}|{g1.ToLowerInvariant()}|{p2.ToUpperInvariant()}|{g2.ToLowerInvariant()}";
    }
}

public sealed record BreedingDocument(
    BreedingRules Rules,
    MutationRules Mutation,
    IReadOnlyList<BreedingCakeRecord> Cakes,
    IReadOnlyList<UniqueBreedingCombo> UniqueCombos);

public sealed record ModuleManifestEntry(
    string File,
    int Count,
    string Sha256);

public sealed record ManifestDocument(
    string SchemaVersion,
    string? BuildId,
    string? GameVersion,
    DateTimeOffset ExtractedAtUtc,
    bool UsedUsmap,
    string Source,
    IReadOnlyDictionary<string, int> Counts,
    IReadOnlyDictionary<string, ModuleManifestEntry> Modules,
    IReadOnlyList<string> Notes,
    IReadOnlyDictionary<string, string>? LocalizationSources = null,
    ManifestAssetsDocument? Assets = null,
    FirstHandManifest? FirstHand = null);

/// <summary>第一手版本：拆包時的遊戲版本、四個輸入檔的 SHA-256，以及本次讀過的 `.cache/` 檔案總指紋。</summary>
public sealed record FirstHandManifest(
    string GameVersion,
    IReadOnlyDictionary<string, FirstHandInput> Inputs,
    int CacheFilesRead,
    string CacheFilesSha256);

public sealed record FirstHandInput(
    string Version,
    long Size,
    string Sha256);

public sealed record ExtractedCoreDataset(
    string? BuildId,
    string? GameVersion,
    bool UsedUsmap,
    IReadOnlyList<PalRecord> Pals,
    BreedingDocument Breeding,
    IReadOnlyList<PassiveSkillRecord> Passives,
    ActiveSkillsDocument ActiveSkills,
    IReadOnlyList<PartnerSkillRecord> PartnerSkills,
    IReadOnlyList<ItemRecord> Items,
    ProgressionDocument Progression,
    IReadOnlyDictionary<string, LocalizationLocaleDocument> Localizations,
    IReadOnlyList<string> Notes,
    IReadOnlyDictionary<string, string>? PalIconAssetPaths = null);
