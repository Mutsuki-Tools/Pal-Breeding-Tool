using static PalworldExtractor.Cli.Extract.DataTableValueHelper;

namespace PalworldExtractor.Cli.Extract;

internal static class PalItemExtractor
{
    private const string ItemTableName = "DT_ItemDataTable";
    private const string GenderReversalItemId = "PalGenderReverse";

    public static IReadOnlyList<ItemRecord> Extract(
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> itemRows,
        IReadOnlyDictionary<string, string> canonicalItemIds,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> gainWorkRankRows,
        IReadOnlyList<PalRecord> pals,
        BreedingDocument breeding,
        IReadOnlyList<PassiveSkillRecord> passives,
        ActiveSkillsDocument activeSkills,
        IReadOnlyList<PartnerSkillRecord> partnerSkills,
        ProgressionDocument progression,
        IReadOnlyDictionary<string, TechUnlockInfo> techUnlocksByItemId)
    {
        var implementedWorkSet = new HashSet<string>(CoreSchemaConstants.ImplementedWorkSuitabilities, StringComparer.Ordinal);

        var categoriesByItem = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        var wazaByItem = new Dictionary<string, string>(StringComparer.Ordinal);
        var passiveByItem = new Dictionary<string, string>(StringComparer.Ordinal);
        var workSuitabilityByItem = new Dictionary<string, string>(StringComparer.Ordinal);

        void Register(string rawItemId, string category)
        {
            if (!canonicalItemIds.TryGetValue(rawItemId, out var canonicalId))
            {
                throw new InvalidDataException($"帕魯相關道具 ({category}) 參照的道具 ID {rawItemId} 不存在於 {ItemTableName}。");
            }

            if (!categoriesByItem.TryGetValue(canonicalId, out var cats))
            {
                cats = new HashSet<string>(StringComparer.Ordinal);
                categoriesByItem[canonicalId] = cats;
            }

            cats.Add(category);
        }

        // 1. Defeat drops, ranch drops, and Pal eggs
        foreach (var pal in pals)
        {
            foreach (var drop in pal.DefeatDrops)
            {
                Register(drop.ItemId, "defeat_drop");
            }

            foreach (var ranchItem in pal.RanchDrops)
            {
                Register(ranchItem, "ranch_drop");
            }

            Register(pal.Egg.ItemId, "pal_egg");

            if (!string.IsNullOrWhiteSpace(pal.FirstDefeatRewardItemId))
            {
                Register(pal.FirstDefeatRewardItemId, "first_defeat_reward");
            }
        }

        // 2. Mutation egg items if present in DT_ItemDataTable (e.g. PalEgg_MutationPal_01..05)
        var mutationEggPrefix = $"{breeding.Mutation.EggType}_";
        foreach (var itemId in itemRows.Keys)
        {
            if (itemId.StartsWith(mutationEggPrefix, StringComparison.OrdinalIgnoreCase))
            {
                Register(itemId, "pal_egg");
            }
        }

        // 3. Breeding cakes
        foreach (var cake in breeding.Cakes)
        {
            Register(cake.Id, "breeding_cake");
        }

        // 4. Applied technique books (only implemented work suitabilities present in DT_ItemDataTable)
        foreach (var (bookItemId, fields) in gainWorkRankRows)
        {
            var workType = NormalizeOptionalString(StripEnumPrefix(GetString(fields, "WorkSuitability")));
            if (workType is null || !implementedWorkSet.Contains(workType))
            {
                continue;
            }

            Register(bookItemId, "work_book");
            var canonicalBookId = canonicalItemIds[bookItemId];
            workSuitabilityByItem[canonicalBookId] = workType;
        }

        // 5. Surgery implants & gender reversal utility item
        foreach (var passive in passives)
        {
            if (!string.IsNullOrWhiteSpace(passive.Surgery.RequiredItemId))
            {
                Register(passive.Surgery.RequiredItemId, "surgery_implant");
                var canonicalChipId = canonicalItemIds[passive.Surgery.RequiredItemId];
                passiveByItem[canonicalChipId] = passive.Id;
            }
        }

        if (canonicalItemIds.ContainsKey(GenderReversalItemId))
        {
            Register(GenderReversalItemId, "surgery_utility");
        }

        // 6. Skill fruits
        foreach (var skill in activeSkills.Skills)
        {
            if (skill.HasSkillFruit && !string.IsNullOrWhiteSpace(skill.SkillFruitItemId))
            {
                Register(skill.SkillFruitItemId, "skill_fruit");
                var canonicalFruitId = canonicalItemIds[skill.SkillFruitItemId];
                wazaByItem[canonicalFruitId] = skill.Id;
            }
        }

        // 7. Partner skill saddles / Pal gear
        foreach (var partnerSkill in partnerSkills)
        {
            foreach (var gearId in partnerSkill.RestrictionItemIds)
            {
                Register(gearId, "pal_gear");
            }
        }

        // 8. Progression items: Pal souls, elemental awakening items, IV talent fruits
        foreach (var soulRank in progression.PalSoulUpgrades)
        {
            Register(soulRank.RequiredItemId, "pal_soul");
        }

        foreach (var awakening in progression.AwakeningItems)
        {
            Register(awakening.ItemId, "awakening_item");
        }

        foreach (var fruit in progression.TalentUpFruits)
        {
            Register(fruit.ItemId, "talent_fruit");
        }

        // Build deterministic ItemRecord list
        var items = new List<ItemRecord>(categoriesByItem.Count);
        foreach (var (itemId, categories) in categoriesByItem)
        {
            var fields = itemRows[itemId];
            var typeA = NormalizeOptionalString(StripEnumPrefix(GetString(fields, "TypeA")))
                ?? throw new InvalidDataException($"{ItemTableName} 道具 {itemId} 缺少必填欄位 TypeA。");
            var typeB = NormalizeOptionalString(StripEnumPrefix(GetString(fields, "TypeB"))) ?? "None";

            var rarity = GetInt(fields, "Rarity");
            var rank = GetInt(fields, "Rank");
            var price = GetInt(fields, "Price");
            var weight = Math.Round(GetDouble(fields, "Weight"), 4);
            var maxStackCount = GetInt(fields, "MaxStackCount", 1);
            var iconName = NormalizeOptionalString(GetString(fields, "IconName"));
            var overrideName = NormalizeOptionalString(GetString(fields, "OverrideName"));
            var overrideDesc = NormalizeOptionalString(GetString(fields, "OverrideDescription"));

            wazaByItem.TryGetValue(itemId, out var wazaId);
            passiveByItem.TryGetValue(itemId, out var passiveSkillId);
            workSuitabilityByItem.TryGetValue(itemId, out var workSuitability);

            var isConsumable = !GetBool(fields, "bNotConsumed") &&
                typeA is "Consume" or "Food";

            techUnlocksByItemId.TryGetValue(itemId, out var techUnlock);

            items.Add(new ItemRecord(
                Id: itemId,
                TypeA: typeA,
                TypeB: typeB,
                Categories: categories.OrderBy(c => c, StringComparer.Ordinal).ToList(),
                Rarity: rarity,
                Rank: rank,
                Price: price,
                Weight: weight,
                MaxStackCount: maxStackCount,
                IconName: iconName,
                OverrideNameTextId: overrideName,
                OverrideDescriptionTextId: overrideDesc,
                WazaId: wazaId,
                PassiveSkillId: passiveSkillId,
                WorkSuitability: workSuitability,
                IsConsumable: isConsumable,
                TechUnlock: techUnlock));
        }

        items.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
        return items;
    }
}
