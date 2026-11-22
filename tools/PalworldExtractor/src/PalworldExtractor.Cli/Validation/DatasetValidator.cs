using PalworldExtractor.Cli.Extract;

namespace PalworldExtractor.Cli.Validation;

public sealed record ValidationReport(
    bool IsValid,
    IReadOnlyList<string> Errors,
    IReadOnlyList<string> Warnings);

public static class DatasetValidator
{
    public static ValidationReport Validate(
        ExtractedCoreDataset dataset,
        ManifestDocument? previousManifest,
        bool allowRegression)
    {
        ArgumentNullException.ThrowIfNull(dataset);

        var errors = new List<string>();
        var warnings = new List<string>();

        ValidatePals(dataset.Pals, errors);
        ValidateBreeding(dataset.Breeding, dataset.Pals, errors);
        ValidateRegression(dataset, previousManifest, allowRegression, errors, warnings);

        return new ValidationReport(errors.Count == 0, errors, warnings);
    }

    public static IReadOnlyDictionary<string, int> ComputeCounts(ExtractedCoreDataset dataset) =>
        new SortedDictionary<string, int>(StringComparer.Ordinal)
        {
            ["cakes"] = dataset.Breeding.Cakes.Count,
            ["pals"] = dataset.Pals.Count,
            ["palsBreedable"] = dataset.Pals.Count(p => p.IsBreedable),
            ["palsInPaldeck"] = dataset.Pals.Count(p => p.IsInPaldeck),
            ["palsStandardBreedable"] = dataset.Pals.Count(p => p.IsStandardBreedable),
            ["uniqueCombos"] = dataset.Breeding.UniqueCombos.Count,
        };

    private static void ValidatePals(IReadOnlyList<PalRecord> pals, List<string> errors)
    {
        if (pals.Count == 0)
        {
            errors.Add("帕魯清單 (pals) 不可為空。");
            return;
        }

        var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pal in pals)
        {
            if (string.IsNullOrWhiteSpace(pal.Id))
            {
                errors.Add("發現缺少主鍵 (Id) 的帕魯條目。");
                continue;
            }

            if (!seenIds.Add(pal.Id))
            {
                errors.Add($"帕魯清單發現重複主鍵 (Id)：{pal.Id}");
            }

            if (string.IsNullOrWhiteSpace(pal.Tribe))
            {
                errors.Add($"帕魯 {pal.Id} 缺少必填欄位 Tribe。");
            }

            if (pal.Elements is null || pal.Elements.Count == 0 || pal.Elements.Count > 2)
            {
                errors.Add($"帕魯 {pal.Id} 的屬性 (Elements) 數量無效（預期 1–2 項，實際 {pal.Elements?.Count ?? 0} 項）。");
            }
            else
            {
                foreach (var element in pal.Elements)
                {
                    if (!CoreSchemaConstants.ValidElements.Contains(element))
                    {
                        errors.Add($"帕魯 {pal.Id} 包含無效屬性 (Elements)：{element}");
                    }
                }
            }

            if (pal.CombiRank <= 0)
            {
                errors.Add($"帕魯 {pal.Id} 的 CombiRank 必須大於 0（實際：{pal.CombiRank}）。");
            }

            if (pal.MaleProbability < 0.0 || pal.MaleProbability > 1.0)
            {
                errors.Add($"帕魯 {pal.Id} 的 MaleProbability 超出 [0, 1] 範圍（實際：{pal.MaleProbability}）。");
            }

            if (pal.FoodAmount <= 0)
            {
                errors.Add($"帕魯 {pal.Id} 的 FoodAmount 必須大於 0（實際：{pal.FoodAmount}）。");
            }

            if (pal.MaxFullStomach <= 0)
            {
                errors.Add($"帕魯 {pal.Id} 的 MaxFullStomach 必須大於 0（實際：{pal.MaxFullStomach}）。");
            }

            if (pal.Egg is null || string.IsNullOrWhiteSpace(pal.Egg.Type) || string.IsNullOrWhiteSpace(pal.Egg.ItemId) || pal.Egg.Tier <= 0)
            {
                errors.Add($"帕魯 {pal.Id} 缺少有效的蛋種資訊 (Egg)。");
            }

            if (pal.Stats is null || pal.Stats.Hp <= 0 || pal.Stats.Defense <= 0 ||
                pal.Stats.MeleeAttack < 0 || pal.Stats.ShotAttack < 0 || pal.Stats.Support < 0 || pal.Stats.CraftSpeed < 0)
            {
                errors.Add($"帕魯 {pal.Id} 的基礎數值 (Stats) 缺失或異常。");
            }

            if (pal.Movement is null || pal.Movement.WalkSpeed < 0 || pal.Movement.RunSpeed <= 0 || pal.Movement.Stamina <= 0)
            {
                errors.Add($"帕魯 {pal.Id} 的移動／耐力數值 (Movement) 缺失或異常。");
            }

            if (pal.WorkSuitability is null)
            {
                errors.Add($"帕魯 {pal.Id} 缺少必填欄位 WorkSuitability。");
            }
            else
            {
                foreach (var workKey in CoreSchemaConstants.ImplementedWorkSuitabilities)
                {
                    if (!pal.WorkSuitability.TryGetValue(workKey, out var level))
                    {
                        errors.Add($"帕魯 {pal.Id} 的 WorkSuitability 缺少必要鍵：{workKey}");
                    }
                    else if (level < 0)
                    {
                        errors.Add($"帕魯 {pal.Id} 的 WorkSuitability.{workKey} 不可為負數（實際：{level}）。");
                    }
                }
            }
        }
    }

    private static void ValidateBreeding(
        BreedingDocument breeding,
        IReadOnlyList<PalRecord> pals,
        List<string> errors)
    {
        if (breeding is null)
        {
            errors.Add("配種規則物件 (breeding) 不可為空。");
            return;
        }

        if (breeding.Rules.TalentInheritWeights.Count == 0 ||
            breeding.Rules.PassiveInheritWeights.Count == 0 ||
            breeding.Rules.PassiveRandomAddWeights.Count == 0)
        {
            errors.Add("配種遺傳權重陣列不可為空。");
        }

        if (breeding.Rules.WorkSuitabilityMaxRank < 5)
        {
            errors.Add($"WorkSuitabilityMaxRank 異常偏低：{breeding.Rules.WorkSuitabilityMaxRank}");
        }

        if (string.IsNullOrWhiteSpace(breeding.Mutation.EggType) || breeding.Mutation.BaseRate <= 0)
        {
            errors.Add("突變規則缺少有效的 EggType 或 BaseRate。");
        }

        // Validate cakes
        var seenCakes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var cake in breeding.Cakes)
        {
            if (string.IsNullOrWhiteSpace(cake.Id))
            {
                errors.Add("功能蛋糕條目缺少主鍵 Id。");
                continue;
            }

            if (!seenCakes.Add(cake.Id))
            {
                errors.Add($"功能蛋糕清單發現重複主鍵：{cake.Id}");
            }

            if (cake.BreedCount < 1)
            {
                errors.Add($"功能蛋糕 {cake.Id} 的 BreedCount 不可小於 1（實際：{cake.BreedCount}）。");
            }
        }

        foreach (var expectedCake in CoreSchemaConstants.ExpectedCakeIds)
        {
            if (!seenCakes.Contains(expectedCake))
            {
                errors.Add($"功能蛋糕清單缺少必要項目：{expectedCake}");
            }
        }

        // Validate unique combos
        var palIds = pals.Select(p => p.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var seenCombos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var combo in breeding.UniqueCombos)
        {
            if (!palIds.Contains(combo.ParentA))
            {
                errors.Add($"特殊配種組合參照了不存在的 ParentA：{combo.ParentA}");
            }

            if (!palIds.Contains(combo.ParentB))
            {
                errors.Add($"特殊配種組合參照了不存在的 ParentB：{combo.ParentB}");
            }

            if (!palIds.Contains(combo.Child))
            {
                errors.Add($"特殊配種組合參照了不存在的 Child：{combo.Child}");
            }

            if (!CoreSchemaConstants.ValidGenderValues.Contains(combo.ParentGenderA))
            {
                errors.Add($"特殊配種組合 ({combo.ParentA} + {combo.ParentB}) 包含無效 ParentGenderA：{combo.ParentGenderA}");
            }

            if (!CoreSchemaConstants.ValidGenderValues.Contains(combo.ParentGenderB))
            {
                errors.Add($"特殊配種組合 ({combo.ParentA} + {combo.ParentB}) 包含無效 ParentGenderB：{combo.ParentGenderB}");
            }

            var key = UniqueBreedingCombo.CanonicalDedupeKey(combo.ParentA, combo.ParentGenderA, combo.ParentB, combo.ParentGenderB);
            if (!seenCombos.Add(key))
            {
                errors.Add($"特殊配種組合發現重複親代條件：{combo.ParentA}({combo.ParentGenderA}) + {combo.ParentB}({combo.ParentGenderB})");
            }
        }
    }

    private static void ValidateRegression(
        ExtractedCoreDataset dataset,
        ManifestDocument? previousManifest,
        bool allowRegression,
        List<string> errors,
        List<string> warnings)
    {
        if (previousManifest is null)
        {
            return;
        }

        var currentCounts = ComputeCounts(dataset);
        string[] guardedKeys = ["pals", "uniqueCombos", "cakes"];

        foreach (var key in guardedKeys)
        {
            if (!previousManifest.Counts.TryGetValue(key, out var previousCount))
            {
                continue;
            }

            var currentCount = currentCounts.GetValueOrDefault(key);
            if (currentCount < previousCount)
            {
                var message = $"模組 {key} 筆數相對前版下降：{previousCount} -> {currentCount}（若為預期的官方清理或篩選調整，請加上 --allow-regression 旗標放行）。";
                if (allowRegression)
                {
                    warnings.Add($"[已放行退化] {message}");
                }
                else
                {
                    errors.Add(message);
                }
            }
        }
    }
}
