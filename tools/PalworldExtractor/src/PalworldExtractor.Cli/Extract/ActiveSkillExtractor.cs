using static PalworldExtractor.Cli.Extract.DataTableValueHelper;

namespace PalworldExtractor.Cli.Extract;

internal static class ActiveSkillExtractor
{
    private const string WazaTableName = "DT_WazaDataTable";
    private const string WazaMasterLevelTableName = "DT_WazaMasterLevel";

    public static ActiveSkillsDocument Extract(
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> wazaRows,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> masterLevelRows,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> itemRows,
        IReadOnlyList<PalRecord> playablePals,
        IReadOnlySet<string> partnerSkillWazaIds)
    {
        var canonicalPalIds = playablePals.ToDictionary(p => p.Id, p => p.Id, StringComparer.OrdinalIgnoreCase);

        // 1. Index skill fruit items (DT_ItemDataTable.WazaID != None)
        var skillFruitByWazaId = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (itemId, fields) in itemRows)
        {
            var rawWaza = StripEnumPrefix(GetString(fields, "WazaID"));
            var wazaId = NormalizeOptionalString(rawWaza);
            if (wazaId is null)
            {
                continue;
            }

            if (!skillFruitByWazaId.ContainsKey(wazaId) ||
                string.CompareOrdinal(itemId, skillFruitByWazaId[wazaId]) < 0)
            {
                skillFruitByWazaId[wazaId] = itemId;
            }
        }

        // 2. Index level-up learnsets for playable pals (case-insensitive PalID normalization)
        var learnsetsRaw = new Dictionary<string, List<PalActiveSkillLearnEntry>>(StringComparer.Ordinal);
        var learnedByWaza = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var (rowKey, fields) in masterLevelRows)
        {
            var rawPalId = NormalizeOptionalString(GetString(fields, "PalID"));
            if (rawPalId is null || !canonicalPalIds.TryGetValue(rawPalId, out var canonicalPalId))
            {
                continue;
            }

            var wazaId = NormalizeOptionalString(StripEnumPrefix(GetString(fields, "WazaID")))
                ?? throw new InvalidDataException($"{WazaMasterLevelTableName} 列 {rowKey} 缺少必填欄位 WazaID。");
            var level = GetRequiredInt(fields, "Level", $"{WazaMasterLevelTableName}[{rowKey}]");

            if (!learnsetsRaw.TryGetValue(canonicalPalId, out var list))
            {
                list = [];
                learnsetsRaw[canonicalPalId] = list;
            }

            list.Add(new PalActiveSkillLearnEntry(wazaId, level));

            if (!learnedByWaza.TryGetValue(wazaId, out var palSet))
            {
                palSet = new HashSet<string>(StringComparer.Ordinal);
                learnedByWaza[wazaId] = palSet;
            }

            palSet.Add(canonicalPalId);
        }

        // 3. Extract active skills from DT_WazaDataTable
        var skills = new List<ActiveSkillRecord>();
        var canonicalWazaIds = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var (rowKey, fields) in wazaRows)
        {
            if (GetBool(fields, "DisabledData"))
            {
                continue;
            }

            var wazaId = NormalizeOptionalString(StripEnumPrefix(GetString(fields, "WazaType")));
            if (wazaId is null)
            {
                continue;
            }

            var ignoreRandomInherit = GetBool(fields, "IgnoreRandomInherit");
            var canInherit = !ignoreRandomInherit;
            var hasSkillFruit = skillFruitByWazaId.TryGetValue(wazaId, out var skillFruitItemId);
            var hasPlayableLearner = learnedByWaza.ContainsKey(wazaId);
            var isPartnerSkillWaza = partnerSkillWazaIds.Contains(wazaId);

            // Include skills that playable pals can learn, obtain via skill fruit, inherit via breeding, or invoke via partner skill.
            if (!canInherit && !hasSkillFruit && !hasPlayableLearner && !isPartnerSkillWaza)
            {
                continue;
            }

            var element = NormalizeOptionalString(StripEnumPrefix(GetString(fields, "Element")))
                ?? throw new InvalidDataException($"{WazaTableName} 列 {rowKey} ({wazaId}) 缺少必填欄位 Element。");
            var category = NormalizeOptionalString(StripEnumPrefix(GetString(fields, "Category"))) ?? "Unknown";
            var power = GetRequiredInt(fields, "Power", $"{WazaTableName}[{wazaId}]");
            var displayPower = GetInt(fields, "DisplayPower", power);
            var coolTime = Math.Round(GetRequiredDouble(fields, "CoolTime", $"{WazaTableName}[{wazaId}]"), 4);
            var minRange = GetInt(fields, "MinRange");
            var maxRange = GetInt(fields, "MaxRange");

            var isExclusive = !canInherit && !hasSkillFruit;
            var isEggOnlyMove = canInherit && !hasSkillFruit;
            var classification = (canInherit, hasSkillFruit) switch
            {
                (true, true) => "inheritable_with_fruit",
                (true, false) => "egg_only",
                (false, false) => "exclusive",
                (false, true) => "fruit_only",
            };

            var effects = ExtractEffects(fields);
            var learners = learnedByWaza.TryGetValue(wazaId, out var learnerSet)
                ? learnerSet.OrderBy(id => id, StringComparer.Ordinal).ToList()
                : [];

            canonicalWazaIds[wazaId] = wazaId;
            skills.Add(new ActiveSkillRecord(
                Id: wazaId,
                Element: element,
                Category: category,
                Power: power,
                DisplayPower: displayPower,
                CoolTime: coolTime,
                MinRange: minRange,
                MaxRange: maxRange,
                CanInherit: canInherit,
                IsExclusive: isExclusive,
                HasSkillFruit: hasSkillFruit,
                SkillFruitItemId: hasSkillFruit ? skillFruitItemId : null,
                IsEggOnlyMove: isEggOnlyMove,
                Classification: classification,
                Effects: effects,
                LearnedByPalIds: learners));
        }

        skills.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));

        // 4. Canonicalize & sort palLearnsets deterministically
        var palLearnsets = new SortedDictionary<string, IReadOnlyList<PalActiveSkillLearnEntry>>(StringComparer.Ordinal);
        foreach (var pal in playablePals)
        {
            if (!learnsetsRaw.TryGetValue(pal.Id, out var entries))
            {
                palLearnsets[pal.Id] = [];
                continue;
            }

            palLearnsets[pal.Id] = entries
                .Select(e => new PalActiveSkillLearnEntry(
                    canonicalWazaIds.TryGetValue(e.SkillId, out var canon) ? canon : e.SkillId,
                    e.Level))
                .Distinct()
                .OrderBy(e => e.Level)
                .ThenBy(e => e.SkillId, StringComparer.Ordinal)
                .ToList();
        }

        return new ActiveSkillsDocument(skills, palLearnsets);
    }

    private static IReadOnlyList<ActiveSkillEffect> ExtractEffects(IReadOnlyDictionary<string, object?> fields)
    {
        var effects = new List<ActiveSkillEffect>(2);
        for (var slot = 1; slot <= 2; slot++)
        {
            var effectType = NormalizeOptionalString(StripEnumPrefix(GetString(fields, $"EffectType{slot}")));
            if (effectType is null)
            {
                continue;
            }

            var value = GetInt(fields, $"EffectValue{slot}");
            var valueEx = GetInt(fields, $"EffectValueEx{slot}");
            effects.Add(new ActiveSkillEffect(effectType, value, valueEx));
        }

        return effects;
    }
}
