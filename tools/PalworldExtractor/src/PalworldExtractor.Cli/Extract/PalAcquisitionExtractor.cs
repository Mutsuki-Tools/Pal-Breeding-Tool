using PalworldExtractor.Cli.Probe;
using static PalworldExtractor.Cli.Extract.DataTableValueHelper;

namespace PalworldExtractor.Cli.Extract;

internal sealed record PalBreedingCapability(
    string Id,
    int CombiRank,
    bool IgnoreCombi,
    bool IsBreedable,
    bool IsStandardBreedable,
    int CombiDuplicatePriority = 0,
    int InternalIndex = 0);

internal sealed record PalAcquisitionTables(
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> MonsterRows,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> PaldexDistributionRows,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> WildSpawnerRows,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> BossSpawnerLocationRows,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> DungeonEnemySpawnRows,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> FishingSpotPalSpawnerRows,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> FishPondLotteryRows,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>>? FishingSpotLotteryRows,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>>? FishShadowRows,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> RaidBossRows,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> CapturedCageRows,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> PalShopRows,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> PalRecruitIndexRows);

internal static class PalAcquisitionExtractor
{
    private sealed class AcquisitionAccumulator(IReadOnlyList<PalBreedingCapability> playablePals)
    {
        private readonly Dictionary<string, string> _playableMap =
            playablePals.ToDictionary(p => p.Id, p => p.Id, StringComparer.OrdinalIgnoreCase);

        public Dictionary<string, HashSet<string>> SourcesByPal { get; } =
            playablePals.ToDictionary(p => p.Id, _ => new HashSet<string>(StringComparer.Ordinal), StringComparer.Ordinal);

        public Dictionary<string, int> LevelMinByPal { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, int> LevelMaxByPal { get; } = new(StringComparer.Ordinal);

        public string? ResolvePalId(string? raw, out bool hadBossPrefix)
        {
            hadBossPrefix = false;
            var cleaned = NormalizeOptionalString(raw);
            if (cleaned is null || cleaned.Equals("RowName", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            if (_playableMap.TryGetValue(cleaned, out var exact))
            {
                return exact;
            }

            if (cleaned.StartsWith("BOSS_", StringComparison.OrdinalIgnoreCase))
            {
                hadBossPrefix = true;
                var stripped = cleaned["BOSS_".Length..];
                if (_playableMap.TryGetValue(stripped, out var bossExact))
                {
                    return bossExact;
                }
            }

            return null;
        }

        public bool AddSource(string palId, string sourceTag) => SourcesByPal[palId].Add(sourceTag);

        public void RecordWildLevel(string palId, int minLv, int maxLv)
        {
            if (minLv > 0)
            {
                LevelMinByPal[palId] = LevelMinByPal.TryGetValue(palId, out var existingMin)
                    ? Math.Min(existingMin, minLv)
                    : minLv;
            }

            if (maxLv > 0)
            {
                LevelMaxByPal[palId] = LevelMaxByPal.TryGetValue(palId, out var existingMax)
                    ? Math.Max(existingMax, maxLv)
                    : maxLv;
            }
        }
    }

    public static IReadOnlyDictionary<string, PalAcquisition> Extract(
        IAssetArchiveReader reader,
        IReadOnlyList<string> uassetFiles,
        IReadOnlySet<string> mountedSet,
        IReadOnlyList<PalBreedingCapability> playablePals,
        IReadOnlyList<UniqueBreedingCombo> uniqueCombos,
        MutationRules mutationRules,
        PalAcquisitionTables tables,
        List<string> notes)
    {
        var acc = new AcquisitionAccumulator(playablePals);

        CollectPaldexDistribution(acc, tables.PaldexDistributionRows);
        CollectWildAndDungeonSpawns(acc, tables.WildSpawnerRows, tables.DungeonEnemySpawnRows);
        CollectBossLocations(acc, tables.BossSpawnerLocationRows);
        var supplyIncidentAdded = CollectSupplyIncidents(acc, reader, uassetFiles);
        var levelPlacedBossCount = CollectCapturableBossVariants(acc, tables.MonsterRows);
        CollectFishingSources(acc, tables.FishingSpotPalSpawnerRows, tables.FishPondLotteryRows, tables.FishingSpotLotteryRows, tables.FishShadowRows);
        CollectRaidBossEggs(acc, tables.RaidBossRows);
        CollectCageAndMerchantSources(acc, tables.CapturedCageRows, tables.PalShopRows);
        CollectRecruitSources(acc, reader, mountedSet, tables.PalRecruitIndexRows);

        if (supplyIncidentAdded > 0 || levelPlacedBossCount > 0)
        {
            notes.Add(
                $"帕魯取得方式 (acquisition) 已整合隕石／空投事件表 (DT_SupplyIncident_Pal_*) 與場景專屬可捕獲頭目定義（補充 {levelPlacedBossCount} 隻地圖配置頭目之 field_boss 標籤），並對 DT_PaldexDistributionData 僅擷取日夜分布布林標記而不輸出 3D 座標。");
        }

        var reachability = BreedingReachability.Compute(playablePals, uniqueCombos, mutationRules);
        return BuildFinalAcquisitions(acc, playablePals, uniqueCombos, reachability);
    }

    private static void CollectPaldexDistribution(
        AcquisitionAccumulator acc,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> paldexDistributionRows)
    {
        // Only inspect whether day/night location lists are non-empty; never serialize raw 3D coordinates.
        foreach (var (rowKey, fields) in paldexDistributionRows)
        {
            var palId = acc.ResolvePalId(rowKey, out _);
            if (palId is null)
            {
                continue;
            }

            if (HasNonEmptyLocations(fields, "dayTimeLocations"))
            {
                acc.AddSource(palId, "wild_day");
            }

            if (HasNonEmptyLocations(fields, "nightTimeLocations"))
            {
                acc.AddSource(palId, "wild_night");
            }
        }
    }

    private static void CollectWildAndDungeonSpawns(
        AcquisitionAccumulator acc,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> wildSpawnerRows,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> dungeonEnemySpawnRows)
    {
        var dungeonSpawnerNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (_, fields) in dungeonEnemySpawnRows)
        {
            var spawnerName = NormalizeOptionalString(GetString(fields, "SpawnerName"));
            if (spawnerName is not null)
            {
                dungeonSpawnerNames.Add(spawnerName);
            }
        }

        foreach (var (_, fields) in wildSpawnerRows)
        {
            if (GetDouble(fields, "Weight") <= 0)
            {
                continue;
            }

            var spawnerName = NormalizeOptionalString(GetString(fields, "SpawnerName")) ?? string.Empty;
            var spawnerType = NormalizeOptionalString(StripEnumPrefix(GetString(fields, "SpawnerType"))) ?? string.Empty;
            var onlyTime = NormalizeOptionalString(StripEnumPrefix(GetString(fields, "OnlyTime"))) ?? string.Empty;

            var isDungeon = dungeonSpawnerNames.Contains(spawnerName) ||
                spawnerType.Equals("RandomDungeonBoss", StringComparison.OrdinalIgnoreCase) ||
                spawnerName.Contains("dungeon", StringComparison.OrdinalIgnoreCase);
            var isBossSpawner = spawnerType.Equals("FieldBoss", StringComparison.OrdinalIgnoreCase) ||
                spawnerType.Equals("ImprisonmentBoss", StringComparison.OrdinalIgnoreCase);

            for (var slot = 1; slot <= 3; slot++)
            {
                var palId = acc.ResolvePalId(GetString(fields, $"Pal_{slot}"), out var hadBossPrefix);
                if (palId is null)
                {
                    continue;
                }

                var minLv = GetInt(fields, $"LvMin_{slot}");
                var maxLv = GetInt(fields, $"LvMax_{slot}");

                if (isDungeon)
                {
                    acc.AddSource(palId, "dungeon");
                }
                else if (isBossSpawner || hadBossPrefix)
                {
                    acc.AddSource(palId, "field_boss");
                }
                else if (onlyTime.Equals("Night", StringComparison.OrdinalIgnoreCase))
                {
                    acc.AddSource(palId, "wild_night");
                }
                else if (onlyTime.Equals("Day", StringComparison.OrdinalIgnoreCase))
                {
                    acc.AddSource(palId, "wild_day");
                }
                else
                {
                    acc.AddSource(palId, "wild_day");
                    acc.AddSource(palId, "wild_night");
                }

                acc.RecordWildLevel(palId, minLv, maxLv);
            }
        }
    }

    private static void CollectBossLocations(
        AcquisitionAccumulator acc,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> bossSpawnerLocationRows)
    {
        foreach (var (_, fields) in bossSpawnerLocationRows)
        {
            var palId = acc.ResolvePalId(GetString(fields, "CharacterID"), out _);
            if (palId is null)
            {
                continue;
            }

            acc.AddSource(palId, "field_boss");
            var level = GetInt(fields, "Level");
            acc.RecordWildLevel(palId, level, level);
        }
    }

    private static int CollectSupplyIncidents(
        AcquisitionAccumulator acc,
        IAssetArchiveReader reader,
        IReadOnlyList<string> uassetFiles)
    {
        var added = 0;
        var supplyIncidentPaths = uassetFiles
            .Where(p =>
                p.Contains("/DT_SupplyIncident_Pal_", StringComparison.OrdinalIgnoreCase) &&
                !p.Contains("/L10N/", StringComparison.OrdinalIgnoreCase));

        foreach (var supplyPath in supplyIncidentPaths)
        {
            var supplyResult = reader.ReadStructuredDataTable(supplyPath);
            if (!supplyResult.Succeeded)
            {
                continue;
            }

            foreach (var (_, fields) in supplyResult.Rows)
            {
                var rawChar = fields.TryGetValue("CharacterId", out var rawCid) ? ExtractStructKey(rawCid) : null;
                var palId = acc.ResolvePalId(rawChar, out var hadBossPrefix);
                if (palId is null)
                {
                    continue;
                }

                if (hadBossPrefix)
                {
                    if (acc.AddSource(palId, "field_boss"))
                    {
                        added++;
                    }
                }
                else
                {
                    acc.AddSource(palId, "wild_day");
                    acc.AddSource(palId, "wild_night");
                }

                var level = GetInt(fields, "Level");
                acc.RecordWildLevel(palId, level, level);
            }
        }

        return added;
    }

    private static int CollectCapturableBossVariants(
        AcquisitionAccumulator acc,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> monsterRows)
    {
        var added = 0;
        foreach (var (rowKey, fields) in monsterRows)
        {
            if (!rowKey.StartsWith("BOSS_", StringComparison.OrdinalIgnoreCase) ||
                !GetBool(fields, "IsBoss") ||
                GetBool(fields, "IsUncapturable"))
            {
                continue;
            }

            var hasFirstDefeatReward = NormalizeOptionalString(GetString(fields, "FirstDefeatRewardItemID")) is not null;
            var isCapturableTowerBoss = GetBool(fields, "IsTowerBoss");
            if (!hasFirstDefeatReward && !isCapturableTowerBoss)
            {
                continue;
            }

            var palId = acc.ResolvePalId(rowKey, out _);
            if (palId is not null && acc.AddSource(palId, "field_boss"))
            {
                added++;
            }
        }

        return added;
    }

    private static void CollectFishingSources(
        AcquisitionAccumulator acc,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> fishingSpotPalSpawnerRows,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> fishPondLotteryRows,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>>? fishingSpotLotteryRows,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>>? fishShadowRows)
    {
        foreach (var (_, fields) in fishingSpotPalSpawnerRows)
        {
            var rawPal = fields.TryGetValue("PalName", out var rawName) ? ExtractStructKey(rawName) : null;
            var palId = acc.ResolvePalId(rawPal, out _);
            if (palId is not null)
            {
                acc.AddSource(palId, "fishing");
            }
        }

        foreach (var (_, fields) in fishPondLotteryRows)
        {
            if (GetDouble(fields, "Weight") <= 0)
            {
                continue;
            }

            var palId = acc.ResolvePalId(GetString(fields, "CharacterId"), out _);
            if (palId is not null)
            {
                acc.AddSource(palId, "fishing");
            }
        }

        if (fishingSpotLotteryRows is null || fishShadowRows is null)
        {
            return;
        }

        var shadowToPal = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (shadowId, fields) in fishShadowRows)
        {
            var palId = acc.ResolvePalId(GetString(fields, "PalId"), out _);
            if (palId is not null)
            {
                shadowToPal[shadowId] = palId;
            }
        }

        foreach (var (_, fields) in fishingSpotLotteryRows)
        {
            if (GetDouble(fields, "Weight") <= 0)
            {
                continue;
            }

            var lotteryName = NormalizeOptionalString(GetString(fields, "LotteryName")) ?? string.Empty;
            if (IsDebugFishingLottery(lotteryName))
            {
                continue;
            }

            var shadowId = NormalizeOptionalString(GetString(fields, "FishShadowId"));
            if (shadowId is not null && shadowToPal.TryGetValue(shadowId, out var palId))
            {
                acc.AddSource(palId, "fishing");
            }
        }
    }

    private static void CollectRaidBossEggs(
        AcquisitionAccumulator acc,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> raidBossRows)
    {
        foreach (var (_, fields) in raidBossRows)
        {
            if (!fields.TryGetValue("EggPalIDAndWeight", out var rawMap) ||
                rawMap is not IEnumerable<KeyValuePair<object?, object?>> entries)
            {
                continue;
            }

            foreach (var (k, v) in entries)
            {
                if (!TryToDouble(v, out var weight) || weight <= 0)
                {
                    continue;
                }

                var palId = acc.ResolvePalId(ExtractStructKey(k), out _);
                if (palId is not null)
                {
                    acc.AddSource(palId, "raid_egg");
                }
            }
        }
    }

    private static void CollectCageAndMerchantSources(
        AcquisitionAccumulator acc,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> capturedCageRows,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> palShopRows)
    {
        foreach (var (_, fields) in capturedCageRows)
        {
            if (GetDouble(fields, "Weight") <= 0)
            {
                continue;
            }

            var palId = acc.ResolvePalId(GetString(fields, "PalID"), out _);
            if (palId is not null)
            {
                acc.AddSource(palId, "cage");
            }
        }

        foreach (var (_, fields) in palShopRows)
        {
            if (!fields.TryGetValue("CharacterIDArray", out var rawArr) ||
                rawArr is not IEnumerable<object?> list)
            {
                continue;
            }

            foreach (var entry in list)
            {
                var palId = acc.ResolvePalId(ExtractStructKey(entry), out _);
                if (palId is not null)
                {
                    acc.AddSource(palId, "merchant");
                }
            }
        }
    }

    private static void CollectRecruitSources(
        AcquisitionAccumulator acc,
        IAssetArchiveReader reader,
        IReadOnlySet<string> mountedSet,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> palRecruitIndexRows)
    {
        var visitedRecruitTables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (_, fields) in palRecruitIndexRows)
        {
            var childPath = ConvertObjectPathToVirtualUasset(GetString(fields, "PalRecruitMonsterInfo"));
            if (string.IsNullOrWhiteSpace(childPath) ||
                !visitedRecruitTables.Add(childPath) ||
                !mountedSet.Contains(childPath))
            {
                continue;
            }

            var childResult = reader.ReadStructuredDataTable(childPath);
            if (!childResult.Succeeded)
            {
                continue;
            }

            foreach (var (_, childFields) in childResult.Rows)
            {
                if (GetDouble(childFields, "Weight") <= 0)
                {
                    continue;
                }

                var rawPal = childFields.TryGetValue("PalName", out var rawName) ? ExtractStructKey(rawName) : null;
                var palId = acc.ResolvePalId(rawPal, out _);
                if (palId is not null)
                {
                    acc.AddSource(palId, "recruit");
                }
            }
        }
    }

    private static IReadOnlyDictionary<string, PalAcquisition> BuildFinalAcquisitions(
        AcquisitionAccumulator acc,
        IReadOnlyList<PalBreedingCapability> playablePals,
        IReadOnlyList<UniqueBreedingCombo> uniqueCombos,
        BreedingReachability.Result reachability)
    {
        // 子代等於任一親代的列（同種列、貝菈諾娃 × 貝菈露潔 → 貝菈諾娃等）不算「可由配種取得」。
        var crossSpeciesUniqueChildren = uniqueCombos
            .Where(c => !c.ParentA.Equals(c.Child, StringComparison.OrdinalIgnoreCase) &&
                        !c.ParentB.Equals(c.Child, StringComparison.OrdinalIgnoreCase))
            .Select(c => c.Child)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var result = new Dictionary<string, PalAcquisition>(StringComparer.Ordinal);
        foreach (var pal in playablePals)
        {
            var tagSet = acc.SourcesByPal[pal.Id];
            if (reachability.Standard.Contains(pal.Id))
            {
                tagSet.Add("breeding_standard");
            }

            if (crossSpeciesUniqueChildren.Contains(pal.Id))
            {
                tagSet.Add("breeding_unique");
            }

            if (reachability.Mutation.Contains(pal.Id))
            {
                tagSet.Add("breeding_mutation");
            }

            var hasWorldSource = tagSet.Any(CoreSchemaConstants.WorldAcquisitionSources.Contains);
            var hasBreedingSource = tagSet.Any(CoreSchemaConstants.BreedingAcquisitionSources.Contains);
            if (!hasWorldSource && hasBreedingSource)
            {
                tagSet.Add("breeding_only");
            }

            int? minLv = acc.LevelMinByPal.TryGetValue(pal.Id, out var minVal) ? minVal : null;
            int? maxLv = acc.LevelMaxByPal.TryGetValue(pal.Id, out var maxVal) ? maxVal : null;
            if (minLv.HasValue && maxLv.HasValue && maxLv < minLv)
            {
                maxLv = minLv;
            }

            result[pal.Id] = new PalAcquisition(
                Sources: tagSet.OrderBy(s => s, StringComparer.Ordinal).ToList(),
                WildLevelMin: minLv,
                WildLevelMax: maxLv);
        }

        return result;
    }

    private static bool HasNonEmptyLocations(IReadOnlyDictionary<string, object?> fields, string propertyName)
    {
        if (!fields.TryGetValue(propertyName, out var rawSection) ||
            rawSection is not IReadOnlyDictionary<string, object?> sectionDict)
        {
            return false;
        }

        if (!sectionDict.TryGetValue("locations", out var rawLocations) ||
            rawLocations is not IEnumerable<object?> locations)
        {
            return false;
        }

        return locations.Any();
    }

    private static bool IsDebugFishingLottery(string lotteryName) =>
        lotteryName.StartsWith("ShadowCheck", StringComparison.OrdinalIgnoreCase) ||
        lotteryName.StartsWith("Spot_", StringComparison.OrdinalIgnoreCase) ||
        lotteryName.Contains("Test", StringComparison.OrdinalIgnoreCase);
}
