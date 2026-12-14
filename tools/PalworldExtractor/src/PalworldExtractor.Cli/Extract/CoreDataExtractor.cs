using PalworldExtractor.Cli.Probe;
using static PalworldExtractor.Cli.Extract.DataTableValueHelper;

namespace PalworldExtractor.Cli.Extract;

public sealed class CoreDataExtractor(
    IAssetArchiveReader reader,
    ILocalizationFallbackProvider? localizationFallbackProvider = null,
    IReadOnlyList<LocaleSourceDescriptor>? localeDescriptors = null)
{
    private const string MonsterTableName = "DT_PalMonsterParameter";
    private const string CombiUniqueTableName = "DT_PalCombiUnique";
    private const string BpClassTableName = "DT_PalBPClass";
    private const string DropItemTableName = "DT_PalDropItem";
    private const string ItemLotteryTableName = "DT_ItemLotteryDataTable";
    private const string ItemTableName = "DT_ItemDataTable";
    private const string GainWorkRankItemTableName = "DT_GainWorkSuitabilityRankItem";
    private const string PassiveSkillTableName = "DT_PassiveSkill_Main";
    private const string OperatingTablePassiveTableName = "DT_OperatingTablePassiveSkillDataTable";
    private const string WazaTableName = "DT_WazaDataTable";
    private const string WazaMasterLevelTableName = "DT_WazaMasterLevel";
    private const string PartnerSkillTableName = "DT_PartnerSkill";
    private const string PartnerSkillParamTableName = "DT_PartnerSkillParameter";
    private const string CharacterUpgradeTableName = "DT_CharacterUpgradeMasterDataTable";
    private const string FriendshipRankTableName = "DT_FriendshipRankTable";
    private const string AwakeningItemTableName = "DT_PalAwakeningItemElement";
    private const string TalentUpItemTableName = "DT_TalentUpItem";
    private const string ExpTableName = "DT_PalExpTable_V1";
    private const string LabResearchTableName = "DT_LabResearchDataTable";
    private const string TechnologyUnlockTableName = "DT_TechnologyRecipeUnlock";
    private const string PaldexDistributionTableName = "DT_PaldexDistributionData";
    private const string WildSpawnerTableName = "DT_PalWildSpawner";
    private const string BossSpawnerLocationTableName = "DT_BossSpawnerLoactionData";
    private const string DungeonEnemySpawnTableName = "DT_DungeonEnemySpawnDataTable";
    private const string FishingSpotPalSpawnerTableName = "DT_PalFishingSpotPalSpawnerDataTable";
    private const string FishPondLotteryTableName = "DT_PalFishPondLotteryDataTable";
    private const string FishingSpotLotteryTableName = "DT_PalFishingSpotLotteryDataTable";
    private const string FishShadowTableName = "DT_PalFishShadowDataTable";
    private const string RaidBossTableName = "DT_PalRaidBoss";
    private const string CapturedCagePalTableName = "DT_CapturedCagePal";
    private const string PalShopCreateTableName = "DT_PalShopCreateData";
    private const string PalRecruitTableName = "DT_PalRecruitDataTable";
    private const string CharacterIconTableName = "DT_PalCharacterIconDataTable";
    private const string BreedingItemEffectAssetName = "DA_BreedingItemEffectData";
    private const string GameSettingAssetName = "BP_PalGameSetting";
    private const string GliderComponentAssetName = "BP_GliderComponent";
    private const string DefaultGameIniPath = "Pal/Config/DefaultGame.ini";

    private static readonly string[] RequiredMonsterColumns =
    [
        "Tribe",
        "CombiRank",
        "CombiDuplicatePriority",
        "ElementType1",
        "FoodAmount",
        "MaxFullStomach",
        "MaleProbability",
        "Rarity",
        "Size",
        "HP",
        "MeleeAttack",
        "ShotAttack",
        "Defense",
        "WalkSpeed",
        "RunSpeed",
        "Stamina",
        "Friendship_HP",
        "Friendship_ShotAttack",
        "Friendship_Defense",
        "Friendship_CraftSpeed",
        "CaptureRateCorrect",
        "ExpRatio",
    ];

    public ExtractedCoreDataset Extract(string? buildId = null, string? gameVersionOverride = null)
    {
        var mountedFiles = reader.ListMountedFiles()
            .Select(NormalizePath)
            .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var uassetFiles = mountedFiles
            .Where(p => p.EndsWith(".uasset", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var mountedSet = new HashSet<string>(uassetFiles, StringComparer.OrdinalIgnoreCase);

        var monsterRows = ReadRequiredTable(uassetFiles, MonsterTableName);
        var combiUniqueRows = ReadRequiredTable(uassetFiles, CombiUniqueTableName);
        var bpClassRows = ReadRequiredTable(uassetFiles, BpClassTableName);
        var dropItemRows = ReadRequiredTable(uassetFiles, DropItemTableName);
        var itemLotteryRows = ReadRequiredTable(uassetFiles, ItemLotteryTableName);
        var itemRows = ReadRequiredTable(uassetFiles, ItemTableName);
        var gainWorkRankRows = ReadRequiredTable(uassetFiles, GainWorkRankItemTableName);
        var passiveSkillRows = ReadRequiredTable(uassetFiles, PassiveSkillTableName);
        var operatingTableRows = ReadRequiredTable(uassetFiles, OperatingTablePassiveTableName);
        var wazaRows = ReadRequiredTable(uassetFiles, WazaTableName);
        var wazaMasterLevelRows = ReadRequiredTable(uassetFiles, WazaMasterLevelTableName);
        var partnerSkillRows = ReadRequiredTable(uassetFiles, PartnerSkillTableName);
        var partnerSkillParamRows = ReadRequiredTable(uassetFiles, PartnerSkillParamTableName, structured: true);
        var characterUpgradeRows = ReadRequiredTable(uassetFiles, CharacterUpgradeTableName);
        var friendshipRankRows = ReadRequiredTable(uassetFiles, FriendshipRankTableName);
        var awakeningItemRows = ReadRequiredTable(uassetFiles, AwakeningItemTableName);
        var talentUpItemRows = ReadRequiredTable(uassetFiles, TalentUpItemTableName);
        var expTableRows = ReadRequiredTable(uassetFiles, ExpTableName);
        var labResearchRows = ReadRequiredTable(uassetFiles, LabResearchTableName);
        var techUnlockRows = ReadRequiredTable(uassetFiles, TechnologyUnlockTableName, structured: true);
        var paldexDistributionRows = ReadRequiredTable(uassetFiles, PaldexDistributionTableName, structured: true);
        var wildSpawnerRows = ReadRequiredTable(uassetFiles, WildSpawnerTableName);
        var bossSpawnerLocationRows = ReadRequiredTable(uassetFiles, BossSpawnerLocationTableName);
        var dungeonEnemySpawnRows = ReadRequiredTable(uassetFiles, DungeonEnemySpawnTableName);
        var fishingSpotPalSpawnerRows = ReadRequiredTable(uassetFiles, FishingSpotPalSpawnerTableName, structured: true);
        var fishPondLotteryRows = ReadRequiredTable(uassetFiles, FishPondLotteryTableName);
        var fishingSpotLotteryRows = TryReadOptionalTable(uassetFiles, FishingSpotLotteryTableName);
        var fishShadowRows = TryReadOptionalTable(uassetFiles, FishShadowTableName);
        var raidBossRows = ReadRequiredTable(uassetFiles, RaidBossTableName, structured: true);
        var capturedCageRows = ReadRequiredTable(uassetFiles, CapturedCagePalTableName);
        var palShopRows = ReadRequiredTable(uassetFiles, PalShopCreateTableName, structured: true);
        var palRecruitIndexRows = ReadRequiredTable(uassetFiles, PalRecruitTableName, structured: true);
        var characterIconRows = TryReadOptionalTable(uassetFiles, CharacterIconTableName);

        var breedingItemEffectExports = ReadRequiredAssetExports(uassetFiles, BreedingItemEffectAssetName);
        var gameSettingExports = ReadRequiredAssetExports(uassetFiles, GameSettingAssetName);
        var gliderComponentExports = ReadRequiredAssetExports(uassetFiles, GliderComponentAssetName);

        var gameVersion = !string.IsNullOrWhiteSpace(gameVersionOverride)
            ? gameVersionOverride.Trim()
            : TryReadGameVersion(mountedFiles);

        var notes = new List<string>();

        // 1. Parse BP_PalGameSetting & DA_BreedingItemEffectData
        var gameSettingProps = FindGameSettingProperties(gameSettingExports);
        var (breedingRules, eggElementMap) = ExtractBreedingRules(gameSettingProps);
        var mutationRules = ExtractMutationRules(gameSettingProps, notes);
        var cakes = ExtractCakes(itemRows, breedingItemEffectExports);

        // 2. Filter DT_PalMonsterParameter to playable Palbox species (preserving table order as InternalIndex)
        var playableRows = new List<(string RowKey, int InternalIndex, IReadOnlyDictionary<string, object?> Fields)>();
        var sequentialIndex = 0;
        foreach (var (rowKey, fields) in monsterRows)
        {
            if (!IsPlayablePalboxSpecies(rowKey, fields, bpClassRows))
            {
                continue;
            }

            playableRows.Add((rowKey, sequentialIndex++, fields));
        }

        // Build Tribe -> canonical playable IDs map for DT_PalCombiUnique resolution
        var playableById = playableRows.ToDictionary(x => x.RowKey, x => x, StringComparer.OrdinalIgnoreCase);
        var tribeToPlayableId = BuildTribeToPlayableIdMap(playableRows);

        // 3. Resolve DT_PalCombiUnique
        var uniqueCombos = ExtractUniqueCombos(combiUniqueRows, playableById, tribeToPlayableId, notes);
        var uniqueOnlyChildren = uniqueCombos
            .Select(c => c.Child)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // 4. Index defeat drops & ranch lottery tables (canonicalizing item ID casing against DT_ItemDataTable)
        var canonicalItemIds = itemRows.Keys.ToDictionary(k => k, k => k, StringComparer.OrdinalIgnoreCase);
        var dropsByCharacter = BuildDefeatDropsLookup(dropItemRows, canonicalItemIds);
        var lotteryItemsByField = BuildItemLotteryLookup(itemLotteryRows, canonicalItemIds);
        var bpExportsCache = new Dictionary<string, AssetExportsReadResult>(StringComparer.OrdinalIgnoreCase);

        var breedingCapabilities = playableRows
            .Select(row =>
            {
                var combiRank = GetRequiredInt(row.Fields, "CombiRank", row.RowKey);
                var ignoreCombi = GetBool(row.Fields, "IgnoreCombi");
                var isBreedable = combiRank > 0 && combiRank < 9999;
                var isStandardBreedable = isBreedable && !ignoreCombi && !uniqueOnlyChildren.Contains(row.RowKey);
                return new PalBreedingCapability(
                    row.RowKey,
                    combiRank,
                    ignoreCombi,
                    isBreedable,
                    isStandardBreedable,
                    GetInt(row.Fields, "CombiDuplicatePriority"),
                    row.InternalIndex);
            })
            .ToList();
        var capabilityByPalId = breedingCapabilities.ToDictionary(c => c.Id, StringComparer.Ordinal);

        var acquisitionTables = new PalAcquisitionTables(
            MonsterRows: monsterRows,
            PaldexDistributionRows: paldexDistributionRows,
            WildSpawnerRows: wildSpawnerRows,
            BossSpawnerLocationRows: bossSpawnerLocationRows,
            DungeonEnemySpawnRows: dungeonEnemySpawnRows,
            FishingSpotPalSpawnerRows: fishingSpotPalSpawnerRows,
            FishPondLotteryRows: fishPondLotteryRows,
            FishingSpotLotteryRows: fishingSpotLotteryRows,
            FishShadowRows: fishShadowRows,
            RaidBossRows: raidBossRows,
            CapturedCageRows: capturedCageRows,
            PalShopRows: palShopRows,
            PalRecruitIndexRows: palRecruitIndexRows);

        var acquisitionByPal = PalAcquisitionExtractor.Extract(
            reader,
            uassetFiles,
            mountedSet,
            breedingCapabilities,
            uniqueCombos,
            mutationRules,
            acquisitionTables,
            notes);

        // 5. Build PalRecord list (sorted deterministically by Id)
        var pals = new List<PalRecord>(playableRows.Count);
        foreach (var (rowKey, internalIndex, fields) in playableRows)
        {
            ValidateRequiredMonsterColumns(rowKey, fields);

            var zukanIndex = GetInt(fields, "ZukanIndex");
            var isInPaldeck = zukanIndex > 0;
            var zukanSuffix = NormalizeOptionalString(GetString(fields, "ZukanIndexSuffix")) ?? string.Empty;
            var overrideNameTextId = NormalizeOptionalString(GetString(fields, "OverrideNameTextID"));
            var breedingCap = capabilityByPalId[rowKey];
            var combiRank = breedingCap.CombiRank;
            var ignoreCombi = breedingCap.IgnoreCombi;
            var isBreedable = breedingCap.IsBreedable;
            var isStandardBreedable = breedingCap.IsStandardBreedable;

            var elements = ExtractElements(fields);
            var primaryElement = elements.Count > 0 ? elements[0] : "Normal";
            var rarity = GetRequiredInt(fields, "Rarity", rowKey);
            var eggInfo = ResolveEggInfo(primaryElement, rarity, eggElementMap, breedingRules.EggRankThresholds);

            var workSuitability = ExtractWorkSuitability(rowKey, fields);
            var defeatDrops = dropsByCharacter.TryGetValue(rowKey, out var charDrops)
                ? charDrops
                : [];
            var ranchDrops = workSuitability.GetValueOrDefault("MonsterFarm") > 0
                ? ExtractRanchDrops(rowKey, bpClassRows, lotteryItemsByField, mountedSet, bpExportsCache)
                : [];

            var partnerSkillId = partnerSkillParamRows.ContainsKey(rowKey) ? rowKey : null;
            var size = StripEnumPrefix(GetString(fields, "Size"));
            if (string.IsNullOrWhiteSpace(size))
            {
                throw new InvalidDataException($"帕魯 {rowKey} 缺少必填欄位 Size。");
            }

            var rawFirstDefeatReward = NormalizeOptionalString(GetString(fields, "FirstDefeatRewardItemID"));
            string? firstDefeatRewardItemId = null;
            if (rawFirstDefeatReward is not null &&
                canonicalItemIds.TryGetValue(rawFirstDefeatReward, out var canonicalRewardId))
            {
                firstDefeatRewardItemId = canonicalRewardId;
            }

            var friendshipGrowth = new PalFriendshipGrowth(
                Hp: Math.Round(GetRequiredDouble(fields, "Friendship_HP", rowKey), 4),
                ShotAttack: Math.Round(GetRequiredDouble(fields, "Friendship_ShotAttack", rowKey), 4),
                Defense: Math.Round(GetRequiredDouble(fields, "Friendship_Defense", rowKey), 4),
                CraftSpeed: Math.Round(GetRequiredDouble(fields, "Friendship_CraftSpeed", rowKey), 4));
            var captureRateCorrect = Math.Round(GetRequiredDouble(fields, "CaptureRateCorrect", rowKey), 4);
            var expRatio = Math.Round(GetRequiredDouble(fields, "ExpRatio", rowKey), 4);
            var acquisition = acquisitionByPal[rowKey];

            pals.Add(new PalRecord(
                Id: rowKey,
                Tribe: StripEnumPrefix(GetString(fields, "Tribe"))
                    ?? throw new InvalidDataException($"帕魯 {rowKey} 缺少必填欄位 Tribe。"),
                InternalIndex: internalIndex,
                PaldexNumber: isInPaldeck ? zukanIndex : null,
                PaldexSuffix: zukanSuffix,
                OverrideNameTextId: overrideNameTextId,
                IsInPaldeck: isInPaldeck,
                IsBreedable: isBreedable,
                IsStandardBreedable: isStandardBreedable,
                IgnoreCombi: ignoreCombi,
                Elements: elements,
                IsNocturnal: GetBool(fields, "Nocturnal"),
                Size: size,
                GenusCategory: StripEnumPrefix(GetString(fields, "GenusCategory")) ?? "Other",
                FoodAmount: GetRequiredInt(fields, "FoodAmount", rowKey),
                MaxFullStomach: GetRequiredInt(fields, "MaxFullStomach", rowKey),
                FullStomachDecreaseRate: Math.Round(GetDouble(fields, "FullStomachDecreaseRate", 1.0), 4),
                Rarity: rarity,
                Price: GetInt(fields, "Price"),
                Stats: new PalStats(
                    Hp: GetRequiredInt(fields, "HP", rowKey),
                    MeleeAttack: GetRequiredInt(fields, "MeleeAttack", rowKey),
                    ShotAttack: GetRequiredInt(fields, "ShotAttack", rowKey),
                    Defense: GetRequiredInt(fields, "Defense", rowKey),
                    Support: GetInt(fields, "Support"),
                    CraftSpeed: GetInt(fields, "CraftSpeed")),
                MaleProbability: Math.Round(GetRequiredDouble(fields, "MaleProbability", rowKey) / 100.0, 4),
                CombiRank: combiRank,
                CombiDuplicatePriority: GetRequiredInt(fields, "CombiDuplicatePriority", rowKey),
                Egg: eggInfo,
                WorkSuitability: workSuitability,
                Movement: new PalMovement(
                    SlowWalkSpeed: GetInt(fields, "SlowWalkSpeed"),
                    WalkSpeed: GetRequiredInt(fields, "WalkSpeed", rowKey),
                    RunSpeed: GetRequiredInt(fields, "RunSpeed", rowKey),
                    RideSprintSpeed: GetInt(fields, "RideSprintSpeed"),
                    TransportSpeed: GetInt(fields, "TransportSpeed"),
                    SwimSpeed: GetInt(fields, "SwimSpeed"),
                    SwimDashSpeed: GetInt(fields, "SwimDashSpeed"),
                    Stamina: GetRequiredInt(fields, "Stamina", rowKey)),
                DefeatDrops: defeatDrops,
                RanchDrops: ranchDrops,
                PartnerSkillId: partnerSkillId,
                FriendshipGrowth: friendshipGrowth,
                CaptureRateCorrect: captureRateCorrect,
                ExpRatio: expRatio,
                FirstDefeatRewardItemId: firstDefeatRewardItemId,
                Acquisition: acquisition));
        }

        pals.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));

        var breeding = new BreedingDocument(
            Rules: breedingRules,
            Mutation: mutationRules,
            Cakes: cakes,
            UniqueCombos: uniqueCombos);

        var playablePalIdSet = pals.Select(p => p.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var passives = PassiveSkillExtractor.Extract(
            passiveSkillRows,
            operatingTableRows,
            itemRows,
            canonicalItemIds,
            monsterRows,
            playablePalIdSet);

        var techUnlocksByItemId = TechnologyUnlockExtractor.ExtractByItemId(techUnlockRows, canonicalItemIds);

        var partnerSkills = PartnerSkillExtractor.Extract(
            reader,
            mountedSet,
            bpExportsCache,
            pals,
            monsterRows,
            bpClassRows,
            partnerSkillRows,
            partnerSkillParamRows,
            passiveSkillRows,
            canonicalItemIds,
            techUnlocksByItemId,
            gliderComponentExports);

        var partnerSkillWazaIds = partnerSkills
            .Select(ps => ps.ActiveSkillWazaId)
            .Where(w => !string.IsNullOrWhiteSpace(w))
            .Select(w => w!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var activeSkills = ActiveSkillExtractor.Extract(
            wazaRows,
            wazaMasterLevelRows,
            itemRows,
            pals,
            partnerSkillWazaIds);

        var progressionTables = new ProgressionTables(
            CharacterUpgradeRows: characterUpgradeRows,
            FriendshipRankRows: friendshipRankRows,
            AwakeningItemRows: awakeningItemRows,
            TalentUpItemRows: talentUpItemRows,
            ExpTableRows: expTableRows,
            LabResearchRows: labResearchRows);

        var progression = ProgressionExtractor.Extract(
            gameSettingProps,
            breedingRules.WorkSuitabilityMaxRank,
            progressionTables,
            canonicalItemIds);

        var items = PalItemExtractor.Extract(
            itemRows,
            canonicalItemIds,
            gainWorkRankRows,
            pals,
            breeding,
            passives,
            activeSkills,
            partnerSkills,
            progression,
            techUnlocksByItemId);

        var localizations = LocalizationExtractor.Extract(
            reader,
            mountedSet,
            new LocalizationExtractionContext(
                pals,
                passives,
                activeSkills,
                partnerSkills,
                items,
                progression,
                DescriptionPlaceholders.ReadPassiveEffectValues(passiveSkillRows),
                partnerSkills.ToDictionary(
                    ps => ps.Id,
                    ps => DescriptionPlaceholders.ReadPartnerSkillParameters(partnerSkillParamRows[ps.Id]),
                    StringComparer.OrdinalIgnoreCase)),
            localeDescriptors ?? CoreSchemaConstants.DefaultLocaleDescriptors,
            localizationFallbackProvider,
            notes);

        notes.Add("帕魯相關道具子集 (items.json) 除擊敗掉落、家畜牧場產出、5 種配種用蛋糕、12 本應用技術書、35 項植入體／耗材植入體與 93 項技能果實外，為確保跨表參照完整性與涵蓋帕魯手術台變性及數值養成，同步收錄帕魯蛋 (pal_egg)、夥伴技能鞍具／裝備 (pal_gear)、帕魯性轉藥 (PalGenderReverse)、4 種帕魯之魂 (pal_soul)、9 種覺醒晶石 (awakening_item) 與 3 種潛力果實 (talent_fruit)。");
        notes.Add("DT_PalDropItem 與 DT_WazaMasterLevel 之大小寫差異鍵名（如 poppy -> Poppy、GhostAnglerFish -> GhostAnglerfish）已對齊正規主鍵；active-skills.json 同步納入夥伴技能主動觸發之專屬 WazaID 以維持跨表參照零懸空。");

        var palIconAssetPaths = ExtractPalIconAssetPaths(pals, characterIconRows);

        return new ExtractedCoreDataset(
            BuildId: buildId,
            GameVersion: gameVersion,
            UsedUsmap: reader.UsedUsmap,
            Pals: pals,
            Breeding: breeding,
            Passives: passives,
            ActiveSkills: activeSkills,
            PartnerSkills: partnerSkills,
            Items: items,
            Progression: progression,
            Localizations: localizations,
            Notes: notes,
            PalIconAssetPaths: palIconAssetPaths);
    }

    private static IReadOnlyDictionary<string, string> ExtractPalIconAssetPaths(
        IReadOnlyList<PalRecord> pals,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>>? iconRows)
    {
        var map = new SortedDictionary<string, string>(StringComparer.Ordinal);
        if (iconRows is null || iconRows.Count == 0)
        {
            return map;
        }

        var iconByRowKey = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (rowKey, fields) in iconRows)
        {
            var iconPath = NormalizeOptionalString(GetString(fields, "Icon"));
            if (!string.IsNullOrWhiteSpace(iconPath))
            {
                iconByRowKey[rowKey] = iconPath;
            }
        }

        foreach (var pal in pals)
        {
            if (iconByRowKey.TryGetValue(pal.Id, out var iconPath))
            {
                map[pal.Id] = iconPath;
            }
        }

        return map;
    }

    private static bool IsPlayablePalboxSpecies(
        string rowKey,
        IReadOnlyDictionary<string, object?> fields,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> bpClassRows)
    {
        if (!GetBool(fields, "IsPal"))
        {
            return false;
        }

        if (GetBool(fields, "IsBoss") || GetBool(fields, "IsTowerBoss") || GetBool(fields, "IsRaidBoss"))
        {
            return false;
        }

        if (GetBool(fields, "IsUncapturable"))
        {
            return false;
        }

        var combiRank = GetInt(fields, "CombiRank");
        if (combiRank <= 0 || combiRank >= 9999)
        {
            return false;
        }

        // Excludes quest-specific duplicate rows (e.g. Quest_Farmer03_SheepBall) that do not have their own DT_PalBPClass entry.
        return bpClassRows.ContainsKey(rowKey);
    }

    private static Dictionary<string, string> BuildTribeToPlayableIdMap(
        IReadOnlyList<(string RowKey, int InternalIndex, IReadOnlyDictionary<string, object?> Fields)> playableRows)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (rowKey, _, fields) in playableRows)
        {
            var rawTribe = GetString(fields, "Tribe");
            var tribe = StripEnumPrefix(rawTribe);
            if (string.IsNullOrWhiteSpace(tribe))
            {
                continue;
            }

            // Prefer the canonical base species whose RowKey matches the Tribe name (e.g. PlantSlime over PlantSlime_Flower).
            if (!map.ContainsKey(tribe) || rowKey.Equals(tribe, StringComparison.OrdinalIgnoreCase))
            {
                map[tribe] = rowKey;
            }
        }

        return map;
    }

    private static IReadOnlyList<UniqueBreedingCombo> ExtractUniqueCombos(
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> combiRows,
        IReadOnlyDictionary<string, (string RowKey, int InternalIndex, IReadOnlyDictionary<string, object?> Fields)> playableById,
        IReadOnlyDictionary<string, string> tribeToPlayableId,
        List<string> notes)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var combos = new List<UniqueBreedingCombo>();
        var skippedUnreleased = 0;
        var deduplicated = 0;

        foreach (var (_, fields) in combiRows)
        {
            var tribeA = StripEnumPrefix(GetString(fields, "ParentTribeA"));
            var tribeB = StripEnumPrefix(GetString(fields, "ParentTribeB"));
            var childRaw = NormalizeOptionalString(GetString(fields, "ChildCharacterID"));

            if (string.IsNullOrWhiteSpace(tribeA) ||
                string.IsNullOrWhiteSpace(tribeB) ||
                string.IsNullOrWhiteSpace(childRaw) ||
                !tribeToPlayableId.TryGetValue(tribeA, out var parentA) ||
                !tribeToPlayableId.TryGetValue(tribeB, out var parentB) ||
                !playableById.TryGetValue(childRaw, out var childEntry))
            {
                skippedUnreleased++;
                continue;
            }

            var genderA = NormalizeGender(GetString(fields, "ParentGenderA"));
            var genderB = NormalizeGender(GetString(fields, "ParentGenderB"));
            var child = childEntry.RowKey;

            var (canonA, canonGenderA, canonB, canonGenderB) =
                UniqueBreedingCombo.CanonicalizePair(parentA, genderA, parentB, genderB);
            var dedupeKey = UniqueBreedingCombo.CanonicalDedupeKey(canonA, canonGenderA, canonB, canonGenderB);
            if (!seen.Add(dedupeKey))
            {
                deduplicated++;
                continue;
            }

            combos.Add(new UniqueBreedingCombo(canonA, canonB, canonGenderA, canonGenderB, child));
        }

        if (skippedUnreleased > 0)
        {
            notes.Add($"DT_PalCombiUnique 已過濾 {skippedUnreleased} 筆未實裝或不可收錄物種之特殊配種組合。");
        }

        if (deduplicated > 0)
        {
            notes.Add($"DT_PalCombiUnique 已去除 {deduplicated} 筆官方資料表重複配種組合。");
        }

        return combos
            .OrderBy(c => c.Child, StringComparer.Ordinal)
            .ThenBy(c => c.ParentA, StringComparer.Ordinal)
            .ThenBy(c => c.ParentB, StringComparer.Ordinal)
            .ThenBy(c => c.ParentGenderA, StringComparer.Ordinal)
            .ThenBy(c => c.ParentGenderB, StringComparer.Ordinal)
            .ToList();
    }

    private static IReadOnlyDictionary<string, object?> FindGameSettingProperties(IReadOnlyList<AssetExportData> exports)
    {
        var cdo = exports.FirstOrDefault(e => e.Name.StartsWith("Default__", StringComparison.OrdinalIgnoreCase))
            ?? exports.OrderByDescending(e => e.Properties.Count).FirstOrDefault();

        if (cdo is null || cdo.Properties.Count == 0)
        {
            throw new InvalidDataException("BP_PalGameSetting 找不到有效的 CDO 屬性。");
        }

        return cdo.Properties;
    }

    private static (BreedingRules Rules, Dictionary<string, string> EggElementMap) ExtractBreedingRules(
        IReadOnlyDictionary<string, object?> props)
    {
        var talentWeights = GetRequiredDoubleList(props, "Combi_TalentInheritNum");
        var passiveWeights = GetRequiredDoubleList(props, "Combi_PassiveInheritNum");
        var randomAddWeights = GetRequiredDoubleList(props, "Combi_PassiveRandomAddNum");
        var bossPalRate = Math.Round(GetRequiredDouble(props, "Combi_BossPalRate", GameSettingAssetName), 4);
        var workSuitabilityMaxRank = GetRequiredInt(props, "WorkSuitabilityMaxRank", GameSettingAssetName);

        var condensation = ExtractCondensationRequirements(props);
        var eggRankThresholds = ExtractEggRankThresholds(props);
        var eggElementMap = ExtractEggElementMap(props);

        var rules = new BreedingRules(
            TalentInheritWeights: talentWeights,
            PassiveInheritWeights: passiveWeights,
            PassiveRandomAddWeights: randomAddWeights,
            BossPalRate: bossPalRate,
            WorkSuitabilityMaxRank: workSuitabilityMaxRank,
            CondensationRequiredByStar: condensation,
            EggRankThresholds: eggRankThresholds);

        return (rules, eggElementMap);
    }

    private static IReadOnlyList<int> ExtractCondensationRequirements(IReadOnlyDictionary<string, object?> props)
    {
        if (props.TryGetValue("CharacterRankUpRequiredNumMap", out var raw) &&
            raw is IEnumerable<KeyValuePair<object?, object?>> map)
        {
            var sorted = new SortedDictionary<int, int>();
            foreach (var (k, v) in map)
            {
                if (TryToInt(k, out var star) && TryToInt(v, out var count) && star > 0)
                {
                    sorted[star] = count;
                }
            }

            if (sorted.Count > 0)
            {
                return sorted.Values.ToList();
            }
        }

        throw new InvalidDataException($"{GameSettingAssetName} 缺少必填屬性 CharacterRankUpRequiredNumMap。");
    }

    private static IReadOnlyList<EggRankThreshold> ExtractEggRankThresholds(IReadOnlyDictionary<string, object?> props)
    {
        var parsed = new List<(int MaxRarity, double Scale, double DivisionRate)>();
        if (props.TryGetValue("PalEggRankInfoArray", out var raw) && raw is IEnumerable<object?> items)
        {
            foreach (var item in items)
            {
                if (item is IReadOnlyDictionary<string, object?> dict)
                {
                    var maxRarity = GetRequiredInt(dict, "PalRarity", "PalEggRankInfoArray");
                    var scale = Math.Round(GetRequiredDouble(dict, "EggScale", "PalEggRankInfoArray"), 4);
                    var division = Math.Round(GetRequiredDouble(dict, "HatchingSpeedDivisionRate", "PalEggRankInfoArray"), 4);
                    parsed.Add((maxRarity, scale, division));
                }
            }
        }

        if (parsed.Count == 0)
        {
            throw new InvalidDataException($"{GameSettingAssetName} 缺少必填屬性 PalEggRankInfoArray。");
        }

        parsed.Sort((a, b) => a.MaxRarity.CompareTo(b.MaxRarity));
        var thresholds = new List<EggRankThreshold>(parsed.Count);
        for (var i = 0; i < parsed.Count; i++)
        {
            var tier = i + 1;
            var size = tier switch
            {
                <= 2 => "normal",
                <= 4 => "large",
                _ => "huge",
            };
            thresholds.Add(new EggRankThreshold(parsed[i].MaxRarity, tier, size, parsed[i].Scale, parsed[i].DivisionRate));
        }

        return thresholds;
    }

    private static Dictionary<string, string> ExtractEggElementMap(IReadOnlyDictionary<string, object?> props)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (props.TryGetValue("PalEggMapObjectIdMap", out var raw) &&
            raw is IEnumerable<KeyValuePair<object?, object?>> entries)
        {
            foreach (var (k, v) in entries)
            {
                var element = StripEnumPrefix(k?.ToString());
                var eggKey = ExtractStructKey(v);
                if (!string.IsNullOrWhiteSpace(element) && !string.IsNullOrWhiteSpace(eggKey))
                {
                    // Normalize base "PalEgg" -> "PalEgg_Normal" to align with DT_ItemDataTable (PalEgg_Normal_01..05).
                    var normalizedEgg = eggKey.Equals("PalEgg", StringComparison.OrdinalIgnoreCase)
                        ? "PalEgg_Normal"
                        : eggKey;
                    map[element] = normalizedEgg;
                }
            }
        }

        if (map.Count == 0)
        {
            throw new InvalidDataException($"{GameSettingAssetName} 缺少必填屬性 PalEggMapObjectIdMap。");
        }

        return map;
    }

    private static MutationRules ExtractMutationRules(IReadOnlyDictionary<string, object?> props, List<string> notes)
    {
        var eggType = props.TryGetValue("PalEggMapObjectId_Mutation", out var rawEgg)
            ? ExtractStructKey(rawEgg)
            : null;
        if (string.IsNullOrWhiteSpace(eggType))
        {
            throw new InvalidDataException($"{GameSettingAssetName} 缺少必填屬性 PalEggMapObjectId_Mutation。");
        }

        var hasRateOverride = props.ContainsKey("Combi_MutationRate");
        var hasMinTalentOverride = props.ContainsKey("Combi_MutationMinTalent");
        var baseRate = Math.Round(GetDouble(props, "Combi_MutationRate", 0.01), 4);
        var minTalent = GetInt(props, "Combi_MutationMinTalent", 90);

        var source = hasRateOverride && hasMinTalentOverride
            ? "BP_PalGameSetting"
            : "BP_PalGameSetting+cpp-defaults-v1.0.5";

        if (!hasRateOverride || !hasMinTalentOverride)
        {
            notes.Add("突然變異機率與保底潛力值等常數於 BP_PalGameSetting CDO 未覆寫，依 v1.0.5 C++ 預設常數補齊（突變帕魯蛋類型 ID 仍直接取自 BP_PalGameSetting）。");
        }

        return new MutationRules(
            EggType: eggType,
            BaseRate: baseRate,
            MinTalent: minTalent,
            InitialRank: 3,
            GuaranteesAlpha: true,
            SkipsUniqueCombos: true,
            AllowsUniqueOnlyOffspring: true,
            RankCoefficient: 0.5,
            RankDiffPenalty: 0.4,
            RandomCoefficient: 0.1,
            ConstantsSource: source);
    }

    private static IReadOnlyList<BreedingCakeRecord> ExtractCakes(
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> itemRows,
        IReadOnlyList<AssetExportData> effectExports)
    {
        var cakesById = new SortedDictionary<string, BreedingCakeRecord>(StringComparer.Ordinal);

        // Baseline standard cake (no special modifiers in DA_BreedingItemEffectData)
        if (itemRows.ContainsKey("Cake"))
        {
            cakesById["Cake"] = new BreedingCakeRecord(
                Id: "Cake",
                BreedCount: 1,
                TalentBonusMin: 0,
                TalentBonusMax: 0,
                MutationRateBonusPercent: 0.0,
                CombiRankBonus: 0,
                InheritAllActiveSkills: false,
                PassiveInheritCountOverride: 0);
        }

        var effectExport = effectExports.FirstOrDefault(e => e.Properties.ContainsKey("ItemEffectMap"));
        if (effectExport is not null &&
            effectExport.Properties.TryGetValue("ItemEffectMap", out var rawMap) &&
            rawMap is IEnumerable<KeyValuePair<object?, object?>> entries)
        {
            foreach (var (k, v) in entries)
            {
                var cakeId = ExtractStructKey(k);
                if (string.IsNullOrWhiteSpace(cakeId) || v is not IReadOnlyDictionary<string, object?> effect)
                {
                    continue;
                }

                cakesById[cakeId] = new BreedingCakeRecord(
                    Id: cakeId,
                    BreedCount: GetInt(effect, "BreedCount", 1),
                    TalentBonusMin: GetInt(effect, "TalentBonusMin"),
                    TalentBonusMax: GetInt(effect, "TalentBonusMax"),
                    MutationRateBonusPercent: Math.Round(GetDouble(effect, "MutationRateBonusPercent", 0.0), 4),
                    CombiRankBonus: GetInt(effect, "CombiRankBonus"),
                    InheritAllActiveSkills: GetBool(effect, "bInheritAllActiveSkills"),
                    PassiveInheritCountOverride: GetInt(effect, "PassiveInheritCountOverride"));
            }
        }

        return cakesById.Values.ToList();
    }

    private static PalEggInfo ResolveEggInfo(
        string primaryElement,
        int rarity,
        IReadOnlyDictionary<string, string> eggElementMap,
        IReadOnlyList<EggRankThreshold> thresholds)
    {
        if (!eggElementMap.TryGetValue(primaryElement, out var eggType))
        {
            throw new InvalidDataException($"PalEggMapObjectIdMap 找不到元素屬性 {primaryElement} 對應的帕魯蛋類型。");
        }

        var threshold = thresholds.FirstOrDefault(t => rarity <= t.MaxPalRarity) ?? thresholds[^1];
        var itemId = $"{eggType}_{threshold.Tier:D2}";

        return new PalEggInfo(
            Type: eggType,
            ItemId: itemId,
            Tier: threshold.Tier,
            Size: threshold.Size,
            Scale: threshold.EggScale,
            HatchingSpeedDivisionRate: threshold.HatchingSpeedDivisionRate);
    }

    private static IReadOnlyList<string> ExtractElements(IReadOnlyDictionary<string, object?> fields)
    {
        var elements = new List<string>(2);
        foreach (var col in new[] { "ElementType1", "ElementType2" })
        {
            var value = StripEnumPrefix(GetString(fields, col));
            if (!string.IsNullOrWhiteSpace(value) &&
                !value.Equals("None", StringComparison.OrdinalIgnoreCase) &&
                !elements.Contains(value, StringComparer.OrdinalIgnoreCase))
            {
                elements.Add(value);
            }
        }

        return elements;
    }

    private static IReadOnlyDictionary<string, int> ExtractWorkSuitability(
        string rowKey,
        IReadOnlyDictionary<string, object?> fields)
    {
        var result = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var workType in CoreSchemaConstants.ImplementedWorkSuitabilities)
        {
            result[workType] = GetRequiredInt(fields, $"WorkSuitability_{workType}", rowKey);
        }

        return result;
    }

    private static void ValidateRequiredMonsterColumns(string rowKey, IReadOnlyDictionary<string, object?> fields)
    {
        foreach (var col in RequiredMonsterColumns)
        {
            if (!fields.ContainsKey(col))
            {
                throw new InvalidDataException($"{MonsterTableName} 列 {rowKey} 缺少必填欄位 {col}。");
            }
        }
    }

    private string? TryReadGameVersion(IReadOnlyList<string> mountedFiles)
    {
        var iniPath = mountedFiles.FirstOrDefault(p =>
            p.Equals(DefaultGameIniPath, StringComparison.OrdinalIgnoreCase) ||
            p.EndsWith("/Pal/Config/DefaultGame.ini", StringComparison.OrdinalIgnoreCase));
        if (iniPath is null)
        {
            return null;
        }

        var content = reader.ReadTextFile(iniPath);
        if (string.IsNullOrWhiteSpace(content))
        {
            return null;
        }

        foreach (var rawLine in content.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.StartsWith("ProjectVersion=", StringComparison.OrdinalIgnoreCase))
            {
                var version = line["ProjectVersion=".Length..].Trim();
                if (!string.IsNullOrWhiteSpace(version))
                {
                    return version;
                }
            }
        }

        return null;
    }

    private static Dictionary<string, IReadOnlyList<PalDefeatDrop>> BuildDefeatDropsLookup(
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> dropRows,
        IReadOnlyDictionary<string, string> canonicalItemIds)
    {
        var grouped = new Dictionary<string, List<PalDefeatDrop>>(StringComparer.OrdinalIgnoreCase);

        foreach (var (_, fields) in dropRows)
        {
            var characterId = NormalizeOptionalString(GetString(fields, "CharacterID"));
            if (string.IsNullOrWhiteSpace(characterId))
            {
                continue;
            }

            var minLevel = GetInt(fields, "Level");
            for (var slot = 1; slot <= 10; slot++)
            {
                var rawItemId = NormalizeOptionalString(GetString(fields, $"ItemId{slot}"));
                var rate = Math.Round(GetDouble(fields, $"Rate{slot}", 0.0), 4);
                if (string.IsNullOrWhiteSpace(rawItemId) || rate <= 0)
                {
                    continue;
                }

                var itemId = canonicalItemIds.TryGetValue(rawItemId, out var canonical) ? canonical : rawItemId;
                var minQty = GetInt(fields, $"min{slot}");
                var maxQty = GetInt(fields, $"Max{slot}");

                if (!grouped.TryGetValue(characterId, out var list))
                {
                    list = [];
                    grouped[characterId] = list;
                }

                list.Add(new PalDefeatDrop(itemId, minLevel, rate, minQty, maxQty));
            }
        }

        var result = new Dictionary<string, IReadOnlyList<PalDefeatDrop>>(StringComparer.OrdinalIgnoreCase);
        foreach (var (characterId, drops) in grouped)
        {
            result[characterId] = drops
                .OrderBy(d => d.MinLevel)
                .ThenBy(d => d.ItemId, StringComparer.Ordinal)
                .ThenByDescending(d => d.Rate)
                .ThenBy(d => d.MinQty)
                .ThenBy(d => d.MaxQty)
                .ToList();
        }

        return result;
    }

    private static Dictionary<string, HashSet<string>> BuildItemLotteryLookup(
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> lotteryRows,
        IReadOnlyDictionary<string, string> canonicalItemIds)
    {
        var map = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var (_, fields) in lotteryRows)
        {
            var fieldName = NormalizeOptionalString(GetString(fields, "FieldName"));
            var rawItemId = NormalizeOptionalString(GetString(fields, "StaticItemId"));
            if (string.IsNullOrWhiteSpace(fieldName) || string.IsNullOrWhiteSpace(rawItemId))
            {
                continue;
            }

            var itemId = canonicalItemIds.TryGetValue(rawItemId, out var canonical) ? canonical : rawItemId;
            if (!map.TryGetValue(fieldName, out var items))
            {
                items = new HashSet<string>(StringComparer.Ordinal);
                map[fieldName] = items;
            }

            items.Add(itemId);
        }

        return map;
    }

    private IReadOnlyList<string> ExtractRanchDrops(
        string palId,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> bpClassRows,
        IReadOnlyDictionary<string, HashSet<string>> lotteryItemsByField,
        IReadOnlySet<string> mountedSet,
        Dictionary<string, AssetExportsReadResult> bpExportsCache)
    {
        foreach (var exports in EnumeratePalBlueprintChain(palId, bpClassRows, mountedSet, reader, bpExportsCache, maxDepth: 5, stopAtMonsterBase: false))
        {
            var items = new HashSet<string>(StringComparer.Ordinal);
            foreach (var export in exports)
            {
                if (!export.Properties.TryGetValue("SpawnItem", out var rawSpawnItem) ||
                    rawSpawnItem is not IReadOnlyDictionary<string, object?> spawnItemDict)
                {
                    continue;
                }

                if (!spawnItemDict.TryGetValue("FieldLotteryNameByRank", out var rawRankMap) ||
                    rawRankMap is not IEnumerable<KeyValuePair<object?, object?>> rankEntries)
                {
                    continue;
                }

                foreach (var (_, value) in rankEntries)
                {
                    var lotteryName = ExtractStructKey(value);
                    if (!string.IsNullOrWhiteSpace(lotteryName) &&
                        lotteryItemsByField.TryGetValue(lotteryName, out var lotItems))
                    {
                        foreach (var item in lotItems)
                        {
                            items.Add(item);
                        }
                    }
                }
            }

            if (items.Count > 0)
            {
                return items.OrderBy(x => x, StringComparer.Ordinal).ToList();
            }
        }

        return [];
    }

    private IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> ReadRequiredTable(
        IReadOnlyList<string> uassetFiles,
        string tableName,
        bool structured = false)
    {
        var path = FindAssetPathByBaseName(uassetFiles, tableName)
            ?? throw new FileNotFoundException($"封裝檔中找不到必要資料表：{tableName}");

        var result = structured
            ? reader.ReadStructuredDataTable(path)
            : reader.ReadDataTable(path);
        if (!result.Succeeded)
        {
            throw new InvalidDataException($"讀取資料表 {tableName} ({path}) 失敗：{result.Error}");
        }

        return result.Rows;
    }

    private IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>>? TryReadOptionalTable(
        IReadOnlyList<string> uassetFiles,
        string tableName,
        bool structured = false)
    {
        var path = FindAssetPathByBaseName(uassetFiles, tableName);
        if (path is null)
        {
            return null;
        }

        var result = structured
            ? reader.ReadStructuredDataTable(path)
            : reader.ReadDataTable(path);
        return result.Succeeded ? result.Rows : null;
    }

    private IReadOnlyList<AssetExportData> ReadRequiredAssetExports(
        IReadOnlyList<string> uassetFiles,
        string assetName)
    {
        var path = FindAssetPathByBaseName(uassetFiles, assetName)
            ?? throw new FileNotFoundException($"封裝檔中找不到必要資產：{assetName}");

        var result = reader.ReadAssetExports(path);
        if (!result.Succeeded)
        {
            throw new InvalidDataException($"讀取資產 {assetName} ({path}) 失敗：{result.Error}");
        }

        return result.Exports;
    }

    private static string? FindAssetPathByBaseName(IReadOnlyList<string> uassetFiles, string assetName)
    {
        var suffix = $"/{assetName}.uasset";
        var matches = uassetFiles
            .Where(p =>
                p.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) ||
                p.Equals($"{assetName}.uasset", StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (matches.Count == 0)
        {
            return null;
        }

        return matches.FirstOrDefault(p => !p.Contains("/L10N/", StringComparison.OrdinalIgnoreCase))
            ?? matches[0];
    }

    private static string NormalizeGender(string? raw)
    {
        var stripped = StripEnumPrefix(raw);
        if (string.IsNullOrWhiteSpace(stripped) || stripped.Equals("None", StringComparison.OrdinalIgnoreCase))
        {
            return "any";
        }

        if (stripped.Equals("Male", StringComparison.OrdinalIgnoreCase))
        {
            return "male";
        }

        if (stripped.Equals("Female", StringComparison.OrdinalIgnoreCase))
        {
            return "female";
        }

        return "any";
    }

    private static IReadOnlyList<double> GetRequiredDoubleList(
        IReadOnlyDictionary<string, object?> fields,
        string key)
    {
        if (fields.TryGetValue(key, out var raw) && raw is IEnumerable<object?> list)
        {
            var result = new List<double>();
            foreach (var item in list)
            {
                if (TryToDouble(item, out var val))
                {
                    result.Add(Math.Round(val, 4));
                }
            }

            if (result.Count > 0)
            {
                return result;
            }
        }

        throw new InvalidDataException($"{GameSettingAssetName} 缺少必填數值陣列屬性 {key}。");
    }
}
