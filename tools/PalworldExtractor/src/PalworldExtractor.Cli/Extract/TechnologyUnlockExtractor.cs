using static PalworldExtractor.Cli.Extract.DataTableValueHelper;

namespace PalworldExtractor.Cli.Extract;

internal static class TechnologyUnlockExtractor
{
    private const string TableName = "DT_TechnologyRecipeUnlock";

    public static IReadOnlyDictionary<string, TechUnlockInfo> ExtractByItemId(
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> techRows,
        IReadOnlyDictionary<string, string> canonicalItemIds)
    {
        if (techRows.Count == 0)
        {
            throw new InvalidDataException($"{TableName} 不可為空。");
        }

        var result = new Dictionary<string, TechUnlockInfo>(StringComparer.Ordinal);

        void Register(string rawItemId, TechUnlockInfo info)
        {
            if (!canonicalItemIds.TryGetValue(rawItemId, out var canonicalId))
            {
                return;
            }

            if (!result.TryGetValue(canonicalId, out var existing) || info.Level < existing.Level)
            {
                result[canonicalId] = info;
            }
        }

        foreach (var (rowKey, fields) in techRows)
        {
            var context = $"{TableName}[{rowKey}]";
            var info = new TechUnlockInfo(
                Level: GetRequiredInt(fields, "LevelCap", context),
                Cost: GetRequiredInt(fields, "Cost", context),
                IsAncientTech: GetBool(fields, "IsBossTechnology"),
                RequireTowerBoss: NormalizeOptionalString(StripEnumPrefix(GetString(fields, "RequireDefeatTowerBoss"))),
                RequireResearchId: NormalizeOptionalString(GetString(fields, "RequireResearchId")));

            var mappedFromRecipes = false;
            if (fields.TryGetValue("UnlockItemRecipes", out var rawRecipes) &&
                rawRecipes is IEnumerable<object?> recipeList)
            {
                foreach (var entry in recipeList)
                {
                    var itemId = ExtractStructKey(entry);
                    if (!string.IsNullOrWhiteSpace(itemId))
                    {
                        Register(itemId, info);
                        mappedFromRecipes = true;
                    }
                }
            }

            if (!mappedFromRecipes && canonicalItemIds.ContainsKey(rowKey))
            {
                Register(rowKey, info);
            }
        }

        return result;
    }
}
