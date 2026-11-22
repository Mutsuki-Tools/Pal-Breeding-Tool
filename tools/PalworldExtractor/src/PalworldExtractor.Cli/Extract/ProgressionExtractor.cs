using System.Globalization;
using static PalworldExtractor.Cli.Extract.DataTableValueHelper;

namespace PalworldExtractor.Cli.Extract;

internal sealed record ProgressionTables(
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> CharacterUpgradeRows,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> FriendshipRankRows,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> AwakeningItemRows,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> TalentUpItemRows,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> ExpTableRows,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> LabResearchRows);

internal static class ProgressionExtractor
{
    private const string GameSettingContext = "BP_PalGameSetting";

    private static readonly (string WorkType, string PropertyName)[] StandaloneWorkSuitabilityCurves =
    [
        ("Collection", "WorkSuitabilityDefineData_Collection"),
        ("Deforest", "WorkSuitabilityDefineData_Deforest"),
        ("Mining", "WorkSuitabilityDefineData_Mining"),
    ];

    public static ProgressionDocument Extract(
        IReadOnlyDictionary<string, object?> gameSettingProps,
        int workSuitabilityMaxRank,
        ProgressionTables tables,
        IReadOnlyDictionary<string, string> canonicalItemIds)
    {
        var statFormulas = ExtractStatFormulas(gameSettingProps);
        var craftSpeeds = ExtractWorkSuitabilityCraftSpeeds(gameSettingProps, workSuitabilityMaxRank);
        var transportAbsorbRanges = ExtractRequiredDoubleList(gameSettingProps, "TransportItemAbsorbRangeByWorkSuitabilityRank");
        var captureSpheres = ExtractCaptureSphereLevelMap(gameSettingProps);
        var friendshipSettings = ExtractFriendshipSettings(gameSettingProps);

        var palSoulUpgrades = ExtractPalSoulUpgrades(tables.CharacterUpgradeRows, canonicalItemIds);
        var friendshipRanks = ExtractFriendshipRanks(tables.FriendshipRankRows);
        var awakeningItems = ExtractAwakeningItems(tables.AwakeningItemRows, canonicalItemIds);
        var talentUpFruits = ExtractTalentUpFruits(tables.TalentUpItemRows, canonicalItemIds);
        var expCurve = ExtractExpCurve(tables.ExpTableRows);
        var labResearch = ExtractLabResearch(tables.LabResearchRows, canonicalItemIds);

        return new ProgressionDocument(
            StatFormulas: statFormulas,
            WorkSuitabilityCraftSpeeds: craftSpeeds,
            TransportItemAbsorbRangeByRank: transportAbsorbRanges,
            CaptureSphereLevelMap: captureSpheres,
            FriendshipSettings: friendshipSettings,
            PalSoulUpgrades: palSoulUpgrades,
            FriendshipRanks: friendshipRanks,
            AwakeningItems: awakeningItems,
            TalentUpFruits: talentUpFruits,
            ExpCurve: expCurve,
            LabResearch: labResearch);
    }

    private static StatFormulaConstants ExtractStatFormulas(IReadOnlyDictionary<string, object?> props) =>
        new(
            CharacterMaxLevel: GetRequiredInt(props, "CharacterMaxLevel", GameSettingContext),
            CharacterMaxRank: GetRequiredInt(props, "CharacterMaxRank", GameSettingContext),
            AwakeningStatusMultiply: Math.Round(GetRequiredDouble(props, "AwakeningStatusMultiply", GameSettingContext), 4),
            ConstPlusHp: Math.Round(GetRequiredDouble(props, "StatusCalculate_ConstPlus_HP", GameSettingContext), 4),
            ConstPlusAttack: Math.Round(GetRequiredDouble(props, "StatusCalculate_ConstPlus_Attack", GameSettingContext), 4),
            LevelMultiplyHp: Math.Round(GetRequiredDouble(props, "StatusCalculate_LevelMultiply_HP", GameSettingContext), 4),
            LevelMultiplyAttack: Math.Round(GetRequiredDouble(props, "StatusCalculate_LevelMultiply_Attack", GameSettingContext), 4),
            LevelMultiplyDefense: Math.Round(GetRequiredDouble(props, "StatusCalculate_LevelMultiply_Defense", GameSettingContext), 4),
            TribeMultiplyCraftSpeed: Math.Round(GetRequiredDouble(props, "StatusCalculate_TribeMultiply_CraftSpeed", GameSettingContext), 4),
            CondensationPerStarAdd: Math.Round(GetRequiredDouble(props, "StatusCalculate_GenkaiToppa_PerAdd", GameSettingContext), 4));

    private static IReadOnlyDictionary<string, IReadOnlyList<int>> ExtractWorkSuitabilityCraftSpeeds(
        IReadOnlyDictionary<string, object?> props,
        int workSuitabilityMaxRank)
    {
        var implemented = new HashSet<string>(CoreSchemaConstants.ImplementedWorkSuitabilities, StringComparer.Ordinal);
        var curves = new SortedDictionary<string, IReadOnlyList<int>>(StringComparer.Ordinal);

        if (!props.TryGetValue("WorkSuitabilityDefineDataMap", out var rawMap) ||
            rawMap is not IEnumerable<KeyValuePair<object?, object?>> mapEntries)
        {
            throw new InvalidDataException($"{GameSettingContext} 缺少必填屬性 WorkSuitabilityDefineDataMap。");
        }

        foreach (var (k, v) in mapEntries)
        {
            var workType = NormalizeOptionalString(StripEnumPrefix(k?.ToString()));
            if (workType is null || !implemented.Contains(workType))
            {
                continue;
            }

            if (v is IReadOnlyDictionary<string, object?> entryDict &&
                TryReadIntList(entryDict, "CraftSpeeds", out var speeds))
            {
                curves[workType] = speeds;
            }
        }

        // Collection, Deforest, and Mining are stored in dedicated standalone properties on BP_PalGameSetting.
        foreach (var (workType, propertyName) in StandaloneWorkSuitabilityCurves)
        {
            if (!props.TryGetValue(propertyName, out var rawStruct) ||
                rawStruct is not IReadOnlyDictionary<string, object?> structDict)
            {
                throw new InvalidDataException($"{GameSettingContext} 缺少工作適應性 {workType} 對應的必填屬性 {propertyName}。");
            }

            IReadOnlyList<int>? speeds = null;
            if (structDict.TryGetValue("CommonDefineData", out var rawCommon) &&
                rawCommon is IReadOnlyDictionary<string, object?> commonDict &&
                TryReadIntList(commonDict, "CraftSpeeds", out var nestedSpeeds))
            {
                speeds = nestedSpeeds;
            }
            else if (TryReadIntList(structDict, "CraftSpeeds", out var directSpeeds))
            {
                speeds = directSpeeds;
            }

            if (speeds is null || speeds.Count == 0)
            {
                throw new InvalidDataException($"{GameSettingContext} 的 {propertyName} 缺少有效 CraftSpeeds 曲線資料。");
            }

            curves[workType] = speeds;
        }

        var expectedLength = workSuitabilityMaxRank + 1;
        foreach (var workType in CoreSchemaConstants.ImplementedWorkSuitabilities)
        {
            if (!curves.TryGetValue(workType, out var speeds))
            {
                throw new InvalidDataException($"{GameSettingContext} 缺少已實裝工作適應性 {workType} 的工速曲線。");
            }

            if (speeds.Count != expectedLength)
            {
                throw new InvalidDataException(
                    $"{GameSettingContext} 的工作適應性 {workType} 工速曲線長度異常（預期 {expectedLength} 格，實際 {speeds.Count} 格）。");
            }
        }

        return curves;
    }

    private static IReadOnlyDictionary<string, int> ExtractCaptureSphereLevelMap(IReadOnlyDictionary<string, object?> props)
    {
        if (!props.TryGetValue("CaptureSphereLevelMap", out var rawMap) ||
            rawMap is not IEnumerable<KeyValuePair<object?, object?>> entries)
        {
            throw new InvalidDataException($"{GameSettingContext} 缺少必填屬性 CaptureSphereLevelMap。");
        }

        var result = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var (k, v) in entries)
        {
            var sphereType = NormalizeOptionalString(StripEnumPrefix(k?.ToString()));
            if (sphereType is not null && TryToInt(v, out var level))
            {
                result[sphereType] = level;
            }
        }

        if (result.Count == 0)
        {
            throw new InvalidDataException($"{GameSettingContext} 的 CaptureSphereLevelMap 不可為空。");
        }

        return result;
    }

    private static FriendshipAutoIncrementSettings ExtractFriendshipSettings(IReadOnlyDictionary<string, object?> props)
    {
        int intervalMinutes;
        if (props.TryGetValue("FriendshipPoint_AutoIncrementInteravalMinutes", out var typoVal) && TryToInt(typoVal, out var parsedTypo))
        {
            intervalMinutes = parsedTypo;
        }
        else if (props.TryGetValue("FriendshipPoint_AutoIncrementIntervalMinutes", out var fixedVal) && TryToInt(fixedVal, out var parsedFixed))
        {
            intervalMinutes = parsedFixed;
        }
        else
        {
            throw new InvalidDataException($"{GameSettingContext} 缺少必填屬性 FriendshipPoint_AutoIncrementInteravalMinutes。");
        }

        if (!props.TryGetValue("FriendshipPoint_WorkHardRate", out var rawRates) ||
            rawRates is not IEnumerable<KeyValuePair<object?, object?>> rateEntries)
        {
            throw new InvalidDataException($"{GameSettingContext} 缺少必填屬性 FriendshipPoint_WorkHardRate。");
        }

        var workHardRates = new SortedDictionary<string, double>(StringComparer.Ordinal);
        foreach (var (k, v) in rateEntries)
        {
            var mode = NormalizeOptionalString(StripEnumPrefix(k?.ToString()));
            if (mode is not null && TryToDouble(v, out var rate))
            {
                workHardRates[mode] = Math.Round(rate, 4);
            }
        }

        if (workHardRates.Count == 0)
        {
            throw new InvalidDataException($"{GameSettingContext} 的 FriendshipPoint_WorkHardRate 不可為空。");
        }

        return new FriendshipAutoIncrementSettings(
            IntervalMinutes: intervalMinutes,
            ActiveOtomoPoints: GetRequiredInt(props, "FriendshipPoint_AutoIncrementActiveOtomo", GameSettingContext),
            OtomoPoints: GetRequiredInt(props, "FriendshipPoint_AutoIncrementOtomo", GameSettingContext),
            WorkerPoints: GetRequiredInt(props, "FriendshipPoint_AutoIncrementWorker", GameSettingContext),
            RequireSanity: GetRequiredInt(props, "FriendshipPoint_AutoIncrementRequireSanity", GameSettingContext),
            PettingPoints: GetRequiredInt(props, "FriendshipPoint_Petting", GameSettingContext),
            MinPoints: GetRequiredInt(props, "FriendshipPoint_Min", GameSettingContext),
            WorkHardRateByMode: workHardRates);
    }

    private static IReadOnlyList<PalSoulUpgradeRank> ExtractPalSoulUpgrades(
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> rows,
        IReadOnlyDictionary<string, string> canonicalItemIds)
    {
        if (rows.Count == 0)
        {
            throw new InvalidDataException("DT_CharacterUpgradeMasterDataTable 不可為空。");
        }

        var results = new List<PalSoulUpgradeRank>(rows.Count);
        foreach (var (rowKey, fields) in rows)
        {
            var context = $"DT_CharacterUpgradeMasterDataTable[{rowKey}]";
            var rank = GetRequiredInt(fields, "Rank", context);
            var rawItemId = NormalizeOptionalString(GetString(fields, "RequiredStaticItemId"))
                ?? throw new InvalidDataException($"{context} 缺少必填欄位 RequiredStaticItemId。");
            if (!canonicalItemIds.TryGetValue(rawItemId, out var canonicalId))
            {
                throw new InvalidDataException($"{context} 參照的帕魯之魂道具 {rawItemId} 不存在於 DT_ItemDataTable。");
            }

            var itemNum = GetRequiredInt(fields, "RequiredItemNum", context);
            var resetMoney = GetRequiredInt(fields, "ResetRequiredMoney", context);
            results.Add(new PalSoulUpgradeRank(rank, canonicalId, itemNum, resetMoney));
        }

        results.Sort((a, b) => a.Rank.CompareTo(b.Rank));
        return results;
    }

    private static IReadOnlyList<FriendshipRankThreshold> ExtractFriendshipRanks(
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> rows)
    {
        if (rows.Count == 0)
        {
            throw new InvalidDataException("DT_FriendshipRankTable 不可為空。");
        }

        var results = new List<FriendshipRankThreshold>(rows.Count);
        foreach (var (rowKey, fields) in rows)
        {
            var context = $"DT_FriendshipRankTable[{rowKey}]";
            int rank;
            if (fields.TryGetValue("FriendShipRank", out var rawRank) && TryToInt(rawRank, out var parsedRank))
            {
                rank = parsedRank;
            }
            else if (fields.TryGetValue("FriendshipRank", out var altRank) && TryToInt(altRank, out var parsedAlt))
            {
                rank = parsedAlt;
            }
            else
            {
                throw new InvalidDataException($"{context} 缺少必填整數欄位 FriendShipRank。");
            }

            var requiredPoint = GetRequiredInt(fields, "RequiredPoint", context);
            results.Add(new FriendshipRankThreshold(rank, requiredPoint));
        }

        results.Sort((a, b) => a.Rank.CompareTo(b.Rank));
        return results;
    }

    private static IReadOnlyList<AwakeningItemMapping> ExtractAwakeningItems(
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> rows,
        IReadOnlyDictionary<string, string> canonicalItemIds)
    {
        if (rows.Count == 0)
        {
            throw new InvalidDataException("DT_PalAwakeningItemElement 不可為空。");
        }

        var results = new List<AwakeningItemMapping>(rows.Count);
        foreach (var (rowKey, fields) in rows)
        {
            if (!canonicalItemIds.TryGetValue(rowKey, out var canonicalId))
            {
                throw new InvalidDataException($"DT_PalAwakeningItemElement 道具 {rowKey} 不存在於 DT_ItemDataTable。");
            }

            var element = NormalizeOptionalString(StripEnumPrefix(GetString(fields, "ElementType")))
                ?? throw new InvalidDataException($"DT_PalAwakeningItemElement[{rowKey}] 缺少必填欄位 ElementType。");

            results.Add(new AwakeningItemMapping(canonicalId, element));
        }

        return results
            .OrderBy(a => a.Element, StringComparer.Ordinal)
            .ThenBy(a => a.ItemId, StringComparer.Ordinal)
            .ToList();
    }

    private static IReadOnlyList<TalentUpFruitMapping> ExtractTalentUpFruits(
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> rows,
        IReadOnlyDictionary<string, string> canonicalItemIds)
    {
        if (rows.Count == 0)
        {
            throw new InvalidDataException("DT_TalentUpItem 不可為空。");
        }

        var results = new List<TalentUpFruitMapping>(rows.Count);
        foreach (var (rowKey, fields) in rows)
        {
            // Dynamically preserve exact RowKey (including official double-underscore "Fruit__defense_01").
            if (!canonicalItemIds.TryGetValue(rowKey, out var canonicalId))
            {
                throw new InvalidDataException($"DT_TalentUpItem 道具 {rowKey} 不存在於 DT_ItemDataTable。");
            }

            var talentType = NormalizeOptionalString(StripEnumPrefix(GetString(fields, "TalentType")))
                ?? throw new InvalidDataException($"DT_TalentUpItem[{rowKey}] 缺少必填欄位 TalentType。");
            var addValue = GetRequiredInt(fields, "AddValue", $"DT_TalentUpItem[{rowKey}]");
            results.Add(new TalentUpFruitMapping(canonicalId, talentType, addValue));
        }

        return results
            .OrderBy(f => f.TalentType, StringComparer.Ordinal)
            .ThenBy(f => f.ItemId, StringComparer.Ordinal)
            .ToList();
    }

    private static IReadOnlyList<PalExpCurveEntry> ExtractExpCurve(
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> rows)
    {
        if (rows.Count == 0)
        {
            throw new InvalidDataException("DT_PalExpTable_V1 不可為空。");
        }

        var results = new List<PalExpCurveEntry>(rows.Count);
        foreach (var (rowKey, fields) in rows)
        {
            if (!int.TryParse(rowKey, NumberStyles.Integer, CultureInfo.InvariantCulture, out var level) || level < 1)
            {
                throw new InvalidDataException($"DT_PalExpTable_V1 列鍵 {rowKey} 無法解析為有效等級。");
            }

            var context = $"DT_PalExpTable_V1[{rowKey}]";
            var palNextExp = GetRequiredLong(fields, "PalNextEXP", context);
            var palTotalExp = GetRequiredLong(fields, "PalTotalEXP", context);
            var dropExp = GetRequiredLong(fields, "DropEXP", context);
            results.Add(new PalExpCurveEntry(level, palNextExp, palTotalExp, dropExp));
        }

        results.Sort((a, b) => a.Level.CompareTo(b.Level));
        return results;
    }

    private static IReadOnlyList<LabResearchRecord> ExtractLabResearch(
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> rows,
        IReadOnlyDictionary<string, string> canonicalItemIds)
    {
        if (rows.Count == 0)
        {
            throw new InvalidDataException("DT_LabResearchDataTable 不可為空。");
        }

        var results = new List<LabResearchRecord>(rows.Count);
        foreach (var (rowKey, fields) in rows)
        {
            var context = $"DT_LabResearchDataTable[{rowKey}]";
            var textId = NormalizeOptionalString(GetString(fields, "TextId"))
                ?? throw new InvalidDataException($"{context} 缺少必填欄位 TextId。");
            var categoryWork = NormalizeOptionalString(StripEnumPrefix(GetString(fields, "LabCategoryWorkSuitability")))
                ?? throw new InvalidDataException($"{context} 缺少必填欄位 LabCategoryWorkSuitability。");
            var subType = NormalizeOptionalString(StripEnumPrefix(GetString(fields, "LabCategorySubType")))
                ?? throw new InvalidDataException($"{context} 缺少必填欄位 LabCategorySubType。");
            var requiredWorkAmount = GetRequiredInt(fields, "RequiredWorkAmount", context);
            var requiredResearchId = NormalizeOptionalString(GetString(fields, "RequiredResearchId"));
            var effectType = NormalizeOptionalString(StripEnumPrefix(GetString(fields, "EffectType"))) ?? "no";
            var effectValue = Math.Round(GetDouble(fields, "EffectValue"), 4);

            var effectWork = NormalizeOptionalString(StripEnumPrefix(GetString(fields, "EffectOptionWorkSuitability")));
            var effectItemType = NormalizeOptionalString(StripEnumPrefix(GetString(fields, "EffectOptionItemType")));
            var effectDescOverride = NormalizeOptionalString(GetString(fields, "EffectDescriptionTextIdOverwrite"));
            var isEssential = GetBool(fields, "bIsEssential");

            var materials = new List<LabResearchMaterial>();
            for (var slot = 1; slot <= 4; slot++)
            {
                var rawMatId = NormalizeOptionalString(GetString(fields, $"Material{slot}_Id"));
                var count = GetInt(fields, $"Material{slot}_Count");
                if (rawMatId is null || count <= 0)
                {
                    continue;
                }

                var canonicalMatId = canonicalItemIds.TryGetValue(rawMatId, out var cId) ? cId : rawMatId;
                materials.Add(new LabResearchMaterial(canonicalMatId, count));
            }

            results.Add(new LabResearchRecord(
                Id: rowKey,
                TextId: textId,
                CategoryWorkSuitability: categoryWork,
                SubType: subType,
                RequiredWorkAmount: requiredWorkAmount,
                RequiredResearchId: requiredResearchId,
                EffectType: effectType,
                EffectValue: effectValue,
                EffectWorkSuitability: effectWork,
                EffectItemType: effectItemType,
                EffectDescriptionTextIdOverride: effectDescOverride,
                IsEssential: isEssential,
                Materials: materials));
        }

        results.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
        return results;
    }

    private static bool TryReadIntList(
        IReadOnlyDictionary<string, object?> dict,
        string key,
        out IReadOnlyList<int> values)
    {
        if (dict.TryGetValue(key, out var raw) && raw is IEnumerable<object?> list)
        {
            var parsedList = new List<int>();
            foreach (var item in list)
            {
                if (TryToInt(item, out var parsed))
                {
                    parsedList.Add(parsed);
                }
            }

            if (parsedList.Count > 0)
            {
                values = parsedList;
                return true;
            }
        }

        values = [];
        return false;
    }

    private static IReadOnlyList<double> ExtractRequiredDoubleList(
        IReadOnlyDictionary<string, object?> props,
        string key)
    {
        if (props.TryGetValue(key, out var raw) && raw is IEnumerable<object?> list)
        {
            var parsedList = new List<double>();
            foreach (var item in list)
            {
                if (TryToDouble(item, out var val))
                {
                    parsedList.Add(Math.Round(val, 4));
                }
            }

            if (parsedList.Count > 0)
            {
                return parsedList;
            }
        }

        throw new InvalidDataException($"{GameSettingContext} 缺少必填數值陣列屬性 {key}。");
    }
}
