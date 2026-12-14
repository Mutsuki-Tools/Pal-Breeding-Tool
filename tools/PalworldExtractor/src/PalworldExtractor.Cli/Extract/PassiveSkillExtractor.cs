using static PalworldExtractor.Cli.Extract.DataTableValueHelper;

namespace PalworldExtractor.Cli.Extract;

internal static class PassiveSkillExtractor
{
    private const string PassiveTableName = "DT_PassiveSkill_Main";
    private const string OperatingTableName = "DT_OperatingTablePassiveSkillDataTable";
    private const string DisplayableCategory = "SortDisplayable";

    private static readonly (string FieldName, string ConditionName)[] InvokeFlags =
    [
        ("InvokeAlways", "always"),
        ("InvokeInOtomo", "in_party"),
        ("InvokeActiveOtomo", "active_in_party"),
        ("InvokeRiding", "riding"),
        ("InvokeReserve", "reserve"),
        ("InvokeInBaseCamp", "in_base"),
        ("InvokeWorker", "working"),
    ];

    public static IReadOnlyList<PassiveSkillRecord> Extract(
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> passiveRows,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> operatingTableRows,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> itemRows,
        IReadOnlyDictionary<string, string> canonicalItemIds,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> monsterRows,
        IReadOnlySet<string> playablePalIds)
    {
        var surgeryByPassiveId = BuildSurgeryLookup(operatingTableRows, itemRows, canonicalItemIds);
        var (innatePlayablePalsByPassive, raidPassiveIds) = AnalyzeMonsterInnatePassives(monsterRows, playablePalIds);

        var results = new List<PassiveSkillRecord>();
        var rowIndex = -1;
        foreach (var (rowKey, fields) in passiveRows)
        {
            rowIndex++;
            var category = StripEnumPrefix(GetString(fields, "Category"));
            if (!string.Equals(category, DisplayableCategory, StringComparison.Ordinal))
            {
                continue;
            }

            var rank = GetRequiredInt(fields, "Rank", $"{PassiveTableName}[{rowKey}]");
            var lotteryWeight = GetInt(fields, "LotteryWeight");
            var overrideNameTextId = NormalizeOptionalString(GetString(fields, "OverrideNameTextId"));
            var overrideDescMsgId = NormalizeOptionalString(GetString(fields, "OverrideDescMsgID"));
            var overrideSummaryTextId = NormalizeOptionalString(GetString(fields, "OverrideSummaryTextId"));

            var effects = ExtractEffects(fields);
            var invokeConditions = ExtractInvokeConditions(fields);

            var addPal = GetBool(fields, "AddPal");
            var addRarePal = GetBool(fields, "AddRarePal");
            var addMutationPal = GetBool(fields, "AddMutationPal");
            var addWorldTreePal = GetBool(fields, "AddWorldTreePal");

            var surgery = surgeryByPassiveId.TryGetValue(rowKey, out var info)
                ? info
                : new PassiveSurgeryInfo(Supported: false, Tier: "none", Cost: 0, RequiredItemId: null);

            var innatePals = innatePlayablePalsByPassive.TryGetValue(rowKey, out var palSet)
                ? palSet.OrderBy(id => id, StringComparer.Ordinal).ToList()
                : [];

            var sourceCategory = ClassifySourceCategory(
                rowKey,
                rank,
                addPal,
                addRarePal,
                addMutationPal,
                addWorldTreePal,
                raidPassiveIds,
                innatePals);

            var isLegendOrRaidExclusive = !surgery.Supported && sourceCategory is "legend" or "raid";

            results.Add(new PassiveSkillRecord(
                Id: rowKey,
                InternalIndex: rowIndex,
                Rank: rank,
                LotteryWeight: lotteryWeight,
                OverrideNameTextId: overrideNameTextId,
                OverrideDescMsgId: overrideDescMsgId,
                OverrideSummaryTextId: overrideSummaryTextId,
                Effects: effects,
                InvokeConditions: invokeConditions,
                CanRandomRoll: addPal,
                IsRareExclusive: addRarePal,
                IsMutationExclusive: addMutationPal,
                IsWorldTreeExclusive: addWorldTreePal,
                IsLegendOrRaidExclusive: isLegendOrRaidExclusive,
                SourceCategory: sourceCategory,
                InnatePalIds: innatePals,
                Surgery: surgery));
        }

        results.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
        return results;
    }

    private static Dictionary<string, PassiveSurgeryInfo> BuildSurgeryLookup(
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> operatingTableRows,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> itemRows,
        IReadOnlyDictionary<string, string> canonicalItemIds)
    {
        var map = new Dictionary<string, PassiveSurgeryInfo>(StringComparer.OrdinalIgnoreCase);
        foreach (var (rowKey, fields) in operatingTableRows)
        {
            var passiveId = NormalizeOptionalString(GetString(fields, "PassiveSkill"))
                ?? throw new InvalidDataException($"{OperatingTableName} 列 {rowKey} 缺少必填欄位 PassiveSkill。");
            var price = GetRequiredInt(fields, "Price", $"{OperatingTableName}[{rowKey}]");
            var rawReqItem = NormalizeOptionalString(GetString(fields, "RequireItemId"));

            if (rawReqItem is null)
            {
                map[passiveId] = new PassiveSurgeryInfo(Supported: true, Tier: "base", Cost: price, RequiredItemId: null);
                continue;
            }

            if (!canonicalItemIds.TryGetValue(rawReqItem, out var canonicalItemId))
            {
                throw new InvalidDataException($"{OperatingTableName} 列 {rowKey} 參照的植入體道具 {rawReqItem} 不存在於 DT_ItemDataTable。");
            }

            var itemFields = itemRows[canonicalItemId];
            var typeA = StripEnumPrefix(GetString(itemFields, "TypeA"));
            var typeB = StripEnumPrefix(GetString(itemFields, "TypeB"));

            string tier;
            if (string.Equals(typeB, "ConsumePassiveSkillChange", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(typeA, "Consume", StringComparison.OrdinalIgnoreCase))
            {
                tier = "consumable_chip";
            }
            else if (string.Equals(typeB, "Essential_PassiveSkillChange", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(typeA, "Essential", StringComparison.OrdinalIgnoreCase))
            {
                tier = "reusable_chip";
            }
            else
            {
                throw new InvalidDataException($"{OperatingTableName} 列 {rowKey} 的植入體道具 {canonicalItemId} 類型無法識別（TypeA={typeA}, TypeB={typeB}）。");
            }

            map[passiveId] = new PassiveSurgeryInfo(
                Supported: true,
                Tier: tier,
                Cost: price,
                RequiredItemId: canonicalItemId);
        }

        return map;
    }

    private static (Dictionary<string, HashSet<string>> InnatePlayable, HashSet<string> RaidPassives)
        AnalyzeMonsterInnatePassives(
            IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> monsterRows,
            IReadOnlySet<string> playablePalIds)
    {
        var innatePlayable = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        var raidTribes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var raidPassives = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // First collect all tribes that have a RAID boss entry in DT_PalMonsterParameter.
        foreach (var (rowKey, fields) in monsterRows)
        {
            if (GetBool(fields, "IsRaidBoss") || rowKey.StartsWith("RAID_", StringComparison.OrdinalIgnoreCase))
            {
                var tribe = StripEnumPrefix(GetString(fields, "Tribe"));
                if (!string.IsNullOrWhiteSpace(tribe))
                {
                    raidTribes.Add(tribe);
                }

                for (var slot = 1; slot <= 4; slot++)
                {
                    var passive = NormalizeOptionalString(GetString(fields, $"PassiveSkill{slot}"));
                    if (passive is not null)
                    {
                        raidPassives.Add(passive);
                    }
                }
            }
        }

        foreach (var (rowKey, fields) in monsterRows)
        {
            var isPlayable = playablePalIds.Contains(rowKey);
            var tribe = StripEnumPrefix(GetString(fields, "Tribe"));
            var isRaidSpecies = !string.IsNullOrWhiteSpace(tribe) && raidTribes.Contains(tribe);

            for (var slot = 1; slot <= 4; slot++)
            {
                var passive = NormalizeOptionalString(GetString(fields, $"PassiveSkill{slot}"));
                if (passive is null)
                {
                    continue;
                }

                if (isRaidSpecies)
                {
                    raidPassives.Add(passive);
                }

                if (isPlayable)
                {
                    if (!innatePlayable.TryGetValue(passive, out var pals))
                    {
                        pals = new HashSet<string>(StringComparer.Ordinal);
                        innatePlayable[passive] = pals;
                    }

                    pals.Add(rowKey);
                }
            }
        }

        return (innatePlayable, raidPassives);
    }

    private static IReadOnlyList<PassiveSkillEffect> ExtractEffects(IReadOnlyDictionary<string, object?> fields)
    {
        var effects = new List<PassiveSkillEffect>(4);
        for (var slot = 1; slot <= 4; slot++)
        {
            var effectType = StripEnumPrefix(GetString(fields, $"EffectType{slot}"));
            if (string.IsNullOrWhiteSpace(effectType) ||
                effectType.Equals("no", StringComparison.OrdinalIgnoreCase) ||
                effectType.Equals("None", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var value = Math.Round(GetDouble(fields, $"EffectValue{slot}"), 4);
            var targetType = StripEnumPrefix(GetString(fields, $"TargetType{slot}")) ?? "None";
            effects.Add(new PassiveSkillEffect(effectType, value, targetType));
        }

        return effects;
    }

    private static IReadOnlyList<string> ExtractInvokeConditions(IReadOnlyDictionary<string, object?> fields)
    {
        var list = new List<string>();
        foreach (var (fieldName, conditionName) in InvokeFlags)
        {
            if (GetBool(fields, fieldName))
            {
                list.Add(conditionName);
            }
        }

        return list;
    }

    private static string ClassifySourceCategory(
        string passiveId,
        int rank,
        bool addPal,
        bool addRarePal,
        bool addMutationPal,
        bool addWorldTreePal,
        HashSet<string> raidPassiveIds,
        IReadOnlyList<string> innatePals)
    {
        if (addRarePal)
        {
            return "rare";
        }

        if (addMutationPal)
        {
            return "mutation";
        }

        if (addWorldTreePal)
        {
            return "world_tree";
        }

        if (addPal)
        {
            return "standard";
        }

        if (passiveId.Equals("Legend", StringComparison.OrdinalIgnoreCase))
        {
            return "legend";
        }

        if (rank >= 4 &&
            (raidPassiveIds.Contains(passiveId) ||
             (!passiveId.Equals("Nushi", StringComparison.OrdinalIgnoreCase) && innatePals.Count > 0)))
        {
            return "raid";
        }

        if (rank == 3 && passiveId.StartsWith("ElementBoost_", StringComparison.OrdinalIgnoreCase))
        {
            return "emperor";
        }

        return "special";
    }
}
