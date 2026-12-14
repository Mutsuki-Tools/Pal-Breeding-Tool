using System.Text.Json;
using PalworldExtractor.Cli.Assets;
using PalworldExtractor.Cli.Common;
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
        bool allowRegression,
        PalIconAssetBundle? iconAssets = null,
        GameIconSet? gameIcons = null)
    {
        ArgumentNullException.ThrowIfNull(dataset);

        var errors = new List<string>();
        var warnings = new List<string>();

        ValidatePals(dataset.Pals, errors);
        ValidateBreeding(dataset.Breeding, dataset.Pals, errors);
        ValidatePassives(dataset.Passives, dataset.Pals, errors);
        ValidateActiveSkills(dataset.ActiveSkills, dataset.Pals, errors);
        ValidatePartnerSkills(dataset.PartnerSkills, dataset.Pals, errors);
        ValidateItems(dataset.Items, errors);
        ValidateProgression(dataset.Progression, dataset.Breeding.Rules.WorkSuitabilityMaxRank, errors);
        ValidateCrossTableReferences(dataset, errors);
        ValidateLocalizations(dataset, errors);
        ValidateIconAssets(dataset, iconAssets, errors);
        ValidateGameIcons(dataset, gameIcons, errors);
        ValidateRegression(dataset, previousManifest, allowRegression, iconAssets, gameIcons, errors, warnings);

        return new ValidationReport(errors.Count == 0, errors, warnings);
    }

    public static IReadOnlyDictionary<string, int> ComputeCounts(
        ExtractedCoreDataset dataset,
        PalIconAssetBundle? iconAssets = null,
        GameIconSet? gameIcons = null)
    {
        var counts = new SortedDictionary<string, int>(StringComparer.Ordinal)
        {
            ["activeSkills"] = dataset.ActiveSkills.Skills.Count,
            ["activeSkillsEggOnly"] = dataset.ActiveSkills.Skills.Count(s => s.IsEggOnlyMove),
            ["activeSkillsExclusive"] = dataset.ActiveSkills.Skills.Count(s => s.IsExclusive),
            ["activeSkillsWithFruit"] = dataset.ActiveSkills.Skills.Count(s => s.HasSkillFruit),
            ["awakeningItems"] = dataset.Progression.AwakeningItems.Count,
            ["cakes"] = dataset.Breeding.Cakes.Count,
            ["expLevels"] = dataset.Progression.ExpCurve.Count,
            ["friendshipRanks"] = dataset.Progression.FriendshipRanks.Count,
            ["items"] = dataset.Items.Count,
            ["labResearch"] = dataset.Progression.LabResearch.Count,
            ["palGearWithTechUnlock"] = dataset.Items.Count(i => i.Categories.Contains("pal_gear") && i.TechUnlock is not null),
            ["palSoulUpgrades"] = dataset.Progression.PalSoulUpgrades.Count,
            ["pals"] = dataset.Pals.Count,
            ["palsBreedable"] = dataset.Pals.Count(p => p.IsBreedable),
            ["palsInPaldeck"] = dataset.Pals.Count(p => p.IsInPaldeck),
            ["palsStandardBreedable"] = dataset.Pals.Count(p => p.IsStandardBreedable),
            ["partnerSkills"] = dataset.PartnerSkills.Count,
            ["partnerSkillsGliders"] = dataset.PartnerSkills.Count(ps => ps.IsGlider),
            ["partnerSkillsMounts"] = dataset.PartnerSkills.Count(ps => ps.CanRide),
            ["passives"] = dataset.Passives.Count,
            ["passivesSurgerySupported"] = dataset.Passives.Count(p => p.Surgery.Supported),
            ["talentUpFruits"] = dataset.Progression.TalentUpFruits.Count,
            ["uniqueCombos"] = dataset.Breeding.UniqueCombos.Count,
        };

        if (dataset.Localizations is not null)
        {
            foreach (var (locale, doc) in dataset.Localizations)
            {
                counts[CoreSchemaConstants.GetLocaleModuleKey(locale)] = doc.ComputeEntryCount();
            }
        }

        if (iconAssets is not null)
        {
            counts["palIcons"] = iconAssets.Icons.Count;
        }

        if (gameIcons is not null)
        {
            foreach (var (category, icons) in gameIcons.Icons)
            {
                counts[GetIconCountKey(category)] = icons.Count;
            }
        }

        return counts;
    }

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

            if (pal.FriendshipGrowth is null ||
                pal.FriendshipGrowth.Hp < 0 ||
                pal.FriendshipGrowth.ShotAttack < 0 ||
                pal.FriendshipGrowth.Defense < 0 ||
                pal.FriendshipGrowth.CraftSpeed < 0)
            {
                errors.Add($"帕魯 {pal.Id} 的信賴度成長係數 (FriendshipGrowth) 缺失或為負數。");
            }

            if (pal.CaptureRateCorrect <= 0)
            {
                errors.Add($"帕魯 {pal.Id} 的 CaptureRateCorrect 必須大於 0（實際：{pal.CaptureRateCorrect}）。");
            }

            if (pal.ExpRatio <= 0)
            {
                errors.Add($"帕魯 {pal.Id} 的 ExpRatio 必須大於 0（實際：{pal.ExpRatio}）。");
            }

            if (pal.Acquisition is null || pal.Acquisition.Sources is null || pal.Acquisition.Sources.Count == 0)
            {
                errors.Add($"帕魯 {pal.Id} 缺少有效取得方式 (acquisition.sources 不可為空，禁止孤兒帕魯)。");
            }
            else
            {
                foreach (var source in pal.Acquisition.Sources)
                {
                    if (!CoreSchemaConstants.ValidAcquisitionSources.Contains(source))
                    {
                        errors.Add($"帕魯 {pal.Id} 的取得方式 (acquisition) 包含無效標籤：{source}");
                    }
                }

                if (pal.Acquisition.WildLevelMin.HasValue && pal.Acquisition.WildLevelMin.Value < 1)
                {
                    errors.Add($"帕魯 {pal.Id} 的 WildLevelMin 不可小於 1（實際：{pal.Acquisition.WildLevelMin}）。");
                }

                if (pal.Acquisition.WildLevelMin.HasValue &&
                    pal.Acquisition.WildLevelMax.HasValue &&
                    pal.Acquisition.WildLevelMax.Value < pal.Acquisition.WildLevelMin.Value)
                {
                    errors.Add($"帕魯 {pal.Id} 的野外等級區間異常：{pal.Acquisition.WildLevelMin}..{pal.Acquisition.WildLevelMax}");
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
                errors.Add("配種用蛋糕條目缺少主鍵 Id。");
                continue;
            }

            if (!seenCakes.Add(cake.Id))
            {
                errors.Add($"配種用蛋糕清單發現重複主鍵：{cake.Id}");
            }

            if (cake.BreedCount < 1)
            {
                errors.Add($"配種用蛋糕 {cake.Id} 的 BreedCount 不可小於 1（實際：{cake.BreedCount}）。");
            }
        }

        foreach (var expectedCake in CoreSchemaConstants.ExpectedCakeIds)
        {
            if (!seenCakes.Contains(expectedCake))
            {
                errors.Add($"配種用蛋糕清單缺少必要項目：{expectedCake}");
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

    private static void ValidatePassives(
        IReadOnlyList<PassiveSkillRecord> passives,
        IReadOnlyList<PalRecord> pals,
        List<string> errors)
    {
        if (passives is null || passives.Count == 0)
        {
            errors.Add("被動技能清單 (passives) 不可為空。");
            return;
        }

        var palIds = pals.Select(p => p.Id).ToHashSet(StringComparer.Ordinal);
        var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var passive in passives)
        {
            if (string.IsNullOrWhiteSpace(passive.Id))
            {
                errors.Add("被動技能清單發現缺少主鍵 Id 的條目。");
                continue;
            }

            if (!seenIds.Add(passive.Id))
            {
                errors.Add($"被動技能清單發現重複主鍵：{passive.Id}");
            }

            if (!CoreSchemaConstants.ValidPassiveSourceCategories.Contains(passive.SourceCategory))
            {
                errors.Add($"被動技能 {passive.Id} 的 SourceCategory 無效：{passive.SourceCategory}");
            }

            if (passive.Surgery is null || !CoreSchemaConstants.ValidSurgeryTiers.Contains(passive.Surgery.Tier))
            {
                errors.Add($"被動技能 {passive.Id} 的手術台分類 (Surgery.Tier) 無效：{passive.Surgery?.Tier}");
            }
            else
            {
                if (passive.Surgery.Cost < 0)
                {
                    errors.Add($"被動技能 {passive.Id} 的手術費用不可為負數：{passive.Surgery.Cost}");
                }

                var requiresChip = passive.Surgery.Tier is "reusable_chip" or "consumable_chip";
                if (requiresChip && string.IsNullOrWhiteSpace(passive.Surgery.RequiredItemId))
                {
                    errors.Add($"被動技能 {passive.Id} 手術分類為 {passive.Surgery.Tier} 但缺少 RequiredItemId。");
                }
            }

            foreach (var innatePalId in passive.InnatePalIds)
            {
                if (!palIds.Contains(innatePalId))
                {
                    errors.Add($"被動技能 {passive.Id} 的 InnatePalIds 參照了不存在的帕魯：{innatePalId}");
                }
            }
        }
    }

    private static void ValidateActiveSkills(
        ActiveSkillsDocument activeSkills,
        IReadOnlyList<PalRecord> pals,
        List<string> errors)
    {
        if (activeSkills is null || activeSkills.Skills.Count == 0)
        {
            errors.Add("主動技能清單 (activeSkills.skills) 不可為空。");
            return;
        }

        var palIds = pals.Select(p => p.Id).ToHashSet(StringComparer.Ordinal);
        var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var skill in activeSkills.Skills)
        {
            if (string.IsNullOrWhiteSpace(skill.Id))
            {
                errors.Add("主動技能清單發現缺少主鍵 Id 的條目。");
                continue;
            }

            if (!seenIds.Add(skill.Id))
            {
                errors.Add($"主動技能清單發現重複主鍵：{skill.Id}");
            }

            if (!CoreSchemaConstants.ValidElements.Contains(skill.Element))
            {
                errors.Add($"主動技能 {skill.Id} 包含無效屬性 Element：{skill.Element}");
            }

            if (skill.Power < 0 || skill.CoolTime < 0)
            {
                errors.Add($"主動技能 {skill.Id} 的威力或冷卻時間不可為負數（Power={skill.Power}, CoolTime={skill.CoolTime}）。");
            }

            if (!CoreSchemaConstants.ValidActiveSkillClassifications.Contains(skill.Classification))
            {
                errors.Add($"主動技能 {skill.Id} 的分類 Classification 無效：{skill.Classification}");
            }

            if (skill.HasSkillFruit && string.IsNullOrWhiteSpace(skill.SkillFruitItemId))
            {
                errors.Add($"主動技能 {skill.Id} 標記 HasSkillFruit=true 但缺少 SkillFruitItemId。");
            }

            foreach (var learnerPalId in skill.LearnedByPalIds)
            {
                if (!palIds.Contains(learnerPalId))
                {
                    errors.Add($"主動技能 {skill.Id} 的 LearnedByPalIds 參照了不存在的帕魯：{learnerPalId}");
                }
            }
        }
    }

    private static void ValidatePartnerSkills(
        IReadOnlyList<PartnerSkillRecord> partnerSkills,
        IReadOnlyList<PalRecord> pals,
        List<string> errors)
    {
        if (partnerSkills is null || partnerSkills.Count == 0)
        {
            errors.Add("夥伴技能清單 (partnerSkills) 不可為空。");
            return;
        }

        var palIds = pals.Select(p => p.Id).ToHashSet(StringComparer.Ordinal);
        var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var ps in partnerSkills)
        {
            if (string.IsNullOrWhiteSpace(ps.Id))
            {
                errors.Add("夥伴技能清單發現缺少主鍵 Id 的條目。");
                continue;
            }

            if (!seenIds.Add(ps.Id))
            {
                errors.Add($"夥伴技能清單發現重複主鍵：{ps.Id}");
            }

            if (!palIds.Contains(ps.PalId))
            {
                errors.Add($"夥伴技能 {ps.Id} 參照了不存在的帕魯 PalId：{ps.PalId}");
            }

            if (!CoreSchemaConstants.ValidMountTypes.Contains(ps.MountType))
            {
                errors.Add($"夥伴技能 {ps.Id} 的坐騎類型 MountType 無效：{ps.MountType}");
            }

            if (string.IsNullOrWhiteSpace(ps.NameTextId) || string.IsNullOrWhiteSpace(ps.DescTextId))
            {
                errors.Add($"夥伴技能 {ps.Id} 缺少 NameTextId 或 DescTextId。");
            }
        }
    }

    private static void ValidateItems(IReadOnlyList<ItemRecord> items, List<string> errors)
    {
        if (items is null || items.Count == 0)
        {
            errors.Add("帕魯相關道具清單 (items) 不可為空。");
            return;
        }

        var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in items)
        {
            if (string.IsNullOrWhiteSpace(item.Id))
            {
                errors.Add("道具清單發現缺少主鍵 Id 的條目。");
                continue;
            }

            if (!seenIds.Add(item.Id))
            {
                errors.Add($"道具清單發現重複主鍵：{item.Id}");
            }

            if (string.IsNullOrWhiteSpace(item.TypeA))
            {
                errors.Add($"道具 {item.Id} 缺少必填欄位 TypeA。");
            }

            if (item.Categories is null || item.Categories.Count == 0)
            {
                errors.Add($"道具 {item.Id} 缺少帕魯領域分類 Categories（不得收錄未分類之無關道具）。");
            }
            else
            {
                foreach (var cat in item.Categories)
                {
                    if (!CoreSchemaConstants.ValidItemCategories.Contains(cat))
                    {
                        errors.Add($"道具 {item.Id} 包含無效分類：{cat}");
                    }
                }

                if (item.Categories.Contains("pal_gear") &&
                    (item.TechUnlock is null || item.TechUnlock.Level < 1 || item.TechUnlock.Cost < 0))
                {
                    errors.Add($"帕魯裝備／鞍具 {item.Id} 缺少有效的科技解鎖資訊 (TechUnlock)。");
                }
            }
        }
    }

    private static void ValidateProgression(
        ProgressionDocument progression,
        int workSuitabilityMaxRank,
        List<string> errors)
    {
        if (progression is null)
        {
            errors.Add("養成數值與公式物件 (progression) 不可為空。");
            return;
        }

        var formulas = progression.StatFormulas;
        if (formulas is null ||
            formulas.CharacterMaxLevel <= 0 ||
            formulas.CharacterMaxRank <= 0 ||
            formulas.AwakeningStatusMultiply <= 0 ||
            formulas.ConstPlusHp <= 0 ||
            formulas.ConstPlusAttack <= 0 ||
            formulas.LevelMultiplyHp <= 0 ||
            formulas.LevelMultiplyAttack <= 0 ||
            formulas.LevelMultiplyDefense <= 0 ||
            formulas.TribeMultiplyCraftSpeed <= 0 ||
            formulas.CondensationPerStarAdd <= 0)
        {
            errors.Add("養成數值公式常數 (progression.statFormulas) 缺失或包含非正數值。");
        }

        if (progression.WorkSuitabilityCraftSpeeds is null)
        {
            errors.Add("工作適應性工速曲線 (progression.workSuitabilityCraftSpeeds) 不可為空。");
        }
        else
        {
            var expectedLen = workSuitabilityMaxRank + 1;
            foreach (var workType in CoreSchemaConstants.ImplementedWorkSuitabilities)
            {
                if (!progression.WorkSuitabilityCraftSpeeds.TryGetValue(workType, out var curve))
                {
                    errors.Add($"工作適應性工速曲線缺少必要項目：{workType}");
                }
                else if (curve.Count != expectedLen)
                {
                    errors.Add($"工作適應性 {workType} 工速曲線長度無效（預期 {expectedLen}，實際 {curve.Count}）。");
                }
            }
        }

        if (progression.TransportItemAbsorbRangeByRank is null || progression.TransportItemAbsorbRangeByRank.Count == 0)
        {
            errors.Add("搬運吸附半徑曲線 (progression.transportItemAbsorbRangeByRank) 不可為空。");
        }

        if (progression.CaptureSphereLevelMap is null || progression.CaptureSphereLevelMap.Count == 0)
        {
            errors.Add("帕魯球捕捉等級對照表 (progression.captureSphereLevelMap) 不可為空。");
        }

        if (progression.FriendshipSettings is null ||
            progression.FriendshipSettings.IntervalMinutes <= 0 ||
            progression.FriendshipSettings.WorkHardRateByMode.Count == 0)
        {
            errors.Add("信賴度自動成長常數 (progression.friendshipSettings) 缺失或無效。");
        }

        if (progression.PalSoulUpgrades is null || progression.PalSoulUpgrades.Count == 0)
        {
            errors.Add("帕魯之魂強化表 (progression.palSoulUpgrades) 不可為空。");
        }
        else
        {
            var seenRanks = new HashSet<int>();
            foreach (var rank in progression.PalSoulUpgrades)
            {
                if (!seenRanks.Add(rank.Rank))
                {
                    errors.Add($"帕魯之魂強化表發現重複等級：{rank.Rank}");
                }

                if (rank.Rank < 1 || rank.RequiredItemNum < 1 || string.IsNullOrWhiteSpace(rank.RequiredItemId))
                {
                    errors.Add($"帕魯之魂強化表等級 {rank.Rank} 數值無效。");
                }
            }
        }

        if (progression.FriendshipRanks is null || progression.FriendshipRanks.Count == 0)
        {
            errors.Add("信賴度等級門檻表 (progression.friendshipRanks) 不可為空。");
        }
        else
        {
            var seenRanks = new HashSet<int>();
            foreach (var rank in progression.FriendshipRanks)
            {
                if (!seenRanks.Add(rank.Rank))
                {
                    errors.Add($"信賴度等級門檻表發現重複等級：{rank.Rank}");
                }
            }
        }

        if (progression.AwakeningItems is null || progression.AwakeningItems.Count == 0)
        {
            errors.Add("覺醒晶石對照表 (progression.awakeningItems) 不可為空。");
        }
        else
        {
            var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in progression.AwakeningItems)
            {
                if (!seenIds.Add(item.ItemId))
                {
                    errors.Add($"覺醒晶石表發現重複道具：{item.ItemId}");
                }

                if (!CoreSchemaConstants.ValidElements.Contains(item.Element))
                {
                    errors.Add($"覺醒晶石 {item.ItemId} 的屬性無效：{item.Element}");
                }
            }
        }

        if (progression.TalentUpFruits is null || progression.TalentUpFruits.Count == 0)
        {
            errors.Add("潛力果實對照表 (progression.talentUpFruits) 不可為空。");
        }
        else
        {
            var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var fruit in progression.TalentUpFruits)
            {
                if (!seenIds.Add(fruit.ItemId))
                {
                    errors.Add($"潛力果實表發現重複道具：{fruit.ItemId}");
                }

                if (!CoreSchemaConstants.ValidTalentTypes.Contains(fruit.TalentType) || fruit.AddValue <= 0)
                {
                    errors.Add($"潛力果實 {fruit.ItemId} 的屬性或數值無效（{fruit.TalentType}, +{fruit.AddValue}）。");
                }
            }
        }

        if (progression.ExpCurve is null || progression.ExpCurve.Count == 0)
        {
            errors.Add("帕魯升級經驗曲線 (progression.expCurve) 不可為空。");
        }
        else
        {
            var seenLevels = new HashSet<int>();
            foreach (var entry in progression.ExpCurve)
            {
                if (!seenLevels.Add(entry.Level))
                {
                    errors.Add($"帕魯升級經驗曲線發現重複等級：{entry.Level}");
                }

                if (entry.Level < 1 || entry.PalNextExp < 0 || entry.PalTotalExp < 0 || entry.DropExp < 0)
                {
                    errors.Add($"帕魯升級經驗曲線等級 {entry.Level} 包含無效數值。");
                }
            }
        }

        if (progression.LabResearch is null || progression.LabResearch.Count == 0)
        {
            errors.Add("帕魯工作研究所資料表 (progression.labResearch) 不可為空。");
        }
        else
        {
            var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var research in progression.LabResearch)
            {
                if (string.IsNullOrWhiteSpace(research.Id) || !seenIds.Add(research.Id))
                {
                    errors.Add($"帕魯工作研究所發現無效或重複主鍵：{research.Id}");
                }

                if (string.IsNullOrWhiteSpace(research.TextId) || research.RequiredWorkAmount <= 0)
                {
                    errors.Add($"帕魯工作研究所 {research.Id} 缺少有效 TextId 或 RequiredWorkAmount。");
                }
            }
        }
    }

    private static void ValidateCrossTableReferences(ExtractedCoreDataset dataset, List<string> errors)
    {
        var palIds = dataset.Pals.Select(p => p.Id).ToHashSet(StringComparer.Ordinal);
        var itemIds = dataset.Items.Select(i => i.Id).ToHashSet(StringComparer.Ordinal);
        var passiveIds = dataset.Passives.Select(p => p.Id).ToHashSet(StringComparer.Ordinal);
        var activeSkillIds = dataset.ActiveSkills.Skills.Select(s => s.Id).ToHashSet(StringComparer.Ordinal);
        var partnerSkillIds = dataset.PartnerSkills.Select(ps => ps.Id).ToHashSet(StringComparer.Ordinal);
        var implementedWork = new HashSet<string>(CoreSchemaConstants.ImplementedWorkSuitabilities, StringComparer.Ordinal);

        // 1. Pals -> Items (defeatDrops, ranchDrops, egg.itemId) & PartnerSkills
        foreach (var pal in dataset.Pals)
        {
            foreach (var drop in pal.DefeatDrops)
            {
                if (!itemIds.Contains(drop.ItemId))
                {
                    errors.Add($"帕魯 {pal.Id} 的擊敗掉落物參照了不存在的道具：{drop.ItemId}");
                }
            }

            foreach (var ranchItemId in pal.RanchDrops)
            {
                if (!itemIds.Contains(ranchItemId))
                {
                    errors.Add($"帕魯 {pal.Id} 的牧場產出參照了不存在的道具：{ranchItemId}");
                }
            }

            if (pal.Egg is not null && !string.IsNullOrWhiteSpace(pal.Egg.ItemId) && !itemIds.Contains(pal.Egg.ItemId))
            {
                errors.Add($"帕魯 {pal.Id} 的帕魯蛋參照了不存在的道具：{pal.Egg.ItemId}");
            }

            if (string.IsNullOrWhiteSpace(pal.PartnerSkillId) || !partnerSkillIds.Contains(pal.PartnerSkillId))
            {
                errors.Add($"帕魯 {pal.Id} 的夥伴技能參照不存在：{pal.PartnerSkillId ?? "<null>"}");
            }

            if (!dataset.ActiveSkills.PalLearnsets.TryGetValue(pal.Id, out var learnset) || learnset.Count == 0)
            {
                errors.Add($"帕魯 {pal.Id} 在 active-skills.palLearnsets 中缺少升級習得表。");
            }

            if (!string.IsNullOrWhiteSpace(pal.FirstDefeatRewardItemId) &&
                !itemIds.Contains(pal.FirstDefeatRewardItemId))
            {
                errors.Add($"帕魯 {pal.Id} 的首勝獎勵道具 FirstDefeatRewardItemId 不存在於 items：{pal.FirstDefeatRewardItemId}");
            }
        }

        // 2. Breeding Cakes -> Items
        foreach (var cake in dataset.Breeding.Cakes)
        {
            if (!itemIds.Contains(cake.Id))
            {
                errors.Add($"配種蛋糕 {cake.Id} 不存在於道具模組 (items) 中。");
            }
        }

        // 3. Passives -> Surgery Items
        foreach (var passive in dataset.Passives)
        {
            if (!string.IsNullOrWhiteSpace(passive.Surgery.RequiredItemId) &&
                !itemIds.Contains(passive.Surgery.RequiredItemId))
            {
                errors.Add($"被動技能 {passive.Id} 的手術台植入體參照了不存在的道具：{passive.Surgery.RequiredItemId}");
            }
        }

        // 4. ActiveSkills -> Skill Fruits & PalLearnsets -> Pals / ActiveSkills
        foreach (var skill in dataset.ActiveSkills.Skills)
        {
            if (!string.IsNullOrWhiteSpace(skill.SkillFruitItemId) && !itemIds.Contains(skill.SkillFruitItemId))
            {
                errors.Add($"主動技能 {skill.Id} 的技能果實參照了不存在的道具：{skill.SkillFruitItemId}");
            }
        }

        foreach (var (palId, entries) in dataset.ActiveSkills.PalLearnsets)
        {
            if (!palIds.Contains(palId))
            {
                errors.Add($"主動技能升級習得表 (palLearnsets) 參照了不存在的帕魯：{palId}");
            }

            foreach (var entry in entries)
            {
                if (!activeSkillIds.Contains(entry.SkillId))
                {
                    errors.Add($"帕魯 {palId} 的升級習得表參照了不存在的主動技能：{entry.SkillId}");
                }

                if (entry.Level < 1)
                {
                    errors.Add($"帕魯 {palId} 習得技能 {entry.SkillId} 的等級無效：{entry.Level}");
                }
            }
        }

        // 5. PartnerSkills -> Restriction Items (Saddles / Pal Gear), SaddleUnlockLevel & ActiveSkillWazaId
        foreach (var ps in dataset.PartnerSkills)
        {
            foreach (var itemId in ps.RestrictionItemIds)
            {
                if (!itemIds.Contains(itemId))
                {
                    errors.Add($"夥伴技能 {ps.Id} 的鞍具／裝備需求參照了不存在的道具：{itemId}");
                }
            }

            if (ps.RestrictionItemIds.Count > 0 && (!ps.SaddleUnlockLevel.HasValue || ps.SaddleUnlockLevel.Value < 1))
            {
                errors.Add($"夥伴技能 {ps.Id} 具備帕魯裝備需求但缺少有效的科技解鎖等級 SaddleUnlockLevel。");
            }

            if (!string.IsNullOrWhiteSpace(ps.ActiveSkillWazaId) && !activeSkillIds.Contains(ps.ActiveSkillWazaId))
            {
                errors.Add($"夥伴技能 {ps.Id} 觸發的主動技能 WazaID 不存在於 active-skills：{ps.ActiveSkillWazaId}");
            }
        }

        // 6. Items -> ActiveSkills / Passives / WorkSuitability
        foreach (var item in dataset.Items)
        {
            if (!string.IsNullOrWhiteSpace(item.WazaId) && !activeSkillIds.Contains(item.WazaId))
            {
                errors.Add($"道具 {item.Id} 參照了不存在的主動技能 WazaId：{item.WazaId}");
            }

            if (!string.IsNullOrWhiteSpace(item.PassiveSkillId) && !passiveIds.Contains(item.PassiveSkillId))
            {
                errors.Add($"道具 {item.Id} 參照了不存在的被動技能 PassiveSkillId：{item.PassiveSkillId}");
            }

            if (!string.IsNullOrWhiteSpace(item.WorkSuitability) && !implementedWork.Contains(item.WorkSuitability))
            {
                errors.Add($"道具 {item.Id} 參照了未實裝或無效的工作適應性 WorkSuitability：{item.WorkSuitability}");
            }
        }

        // 7. Progression -> Items & LabResearch prerequisites (plus TechUnlock.RequireResearchId)
        if (dataset.Progression is not null)
        {
            var itemsById = dataset.Items.ToDictionary(i => i.Id, StringComparer.Ordinal);

            void ValidateProgressionItemRef(string itemId, string expectedCategory, string label)
            {
                if (!itemsById.TryGetValue(itemId, out var matchedItem) ||
                    !matchedItem.Categories.Contains(expectedCategory))
                {
                    errors.Add($"{label} {itemId} 不存在於 items 或缺少 {expectedCategory} 分類。");
                }
            }

            foreach (var soulRank in dataset.Progression.PalSoulUpgrades)
            {
                ValidateProgressionItemRef(soulRank.RequiredItemId, "pal_soul", $"帕魯之魂強化等級 {soulRank.Rank} 參照的道具");
            }

            foreach (var awakening in dataset.Progression.AwakeningItems)
            {
                ValidateProgressionItemRef(awakening.ItemId, "awakening_item", "覺醒晶石");
            }

            foreach (var fruit in dataset.Progression.TalentUpFruits)
            {
                ValidateProgressionItemRef(fruit.ItemId, "talent_fruit", "潛力果實");
            }

            var researchIds = dataset.Progression.LabResearch.Select(r => r.Id).ToHashSet(StringComparer.Ordinal);
            foreach (var research in dataset.Progression.LabResearch)
            {
                if (!string.IsNullOrWhiteSpace(research.RequiredResearchId) &&
                    !researchIds.Contains(research.RequiredResearchId))
                {
                    errors.Add($"帕魯工作研究所 {research.Id} 的前置研究 RequiredResearchId 不存在：{research.RequiredResearchId}");
                }
            }

            foreach (var item in dataset.Items)
            {
                if (!string.IsNullOrWhiteSpace(item.TechUnlock?.RequireResearchId) &&
                    !researchIds.Contains(item.TechUnlock.RequireResearchId))
                {
                    errors.Add($"道具 {item.Id} 的科技解鎖前置研究 RequireResearchId 不存在：{item.TechUnlock.RequireResearchId}");
                }
            }
        }
    }

    private static void ValidateLocalizations(ExtractedCoreDataset dataset, List<string> errors)
    {
        if (dataset.Localizations is null || dataset.Localizations.Count == 0)
        {
            errors.Add("三語本地化資料 (localizations) 不可為空。");
            return;
        }

        foreach (var requiredLocale in CoreSchemaConstants.RequiredLocales)
        {
            if (!dataset.Localizations.ContainsKey(requiredLocale))
            {
                errors.Add($"本地化資料缺少必要語系：{requiredLocale}");
            }
        }

        foreach (var (localeKey, doc) in dataset.Localizations.OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            if (doc is null)
            {
                errors.Add($"本地化語系 {localeKey} 的文件為空。");
                continue;
            }

            ValidateNoUnresolvedPlaceholders(localeKey, doc, errors);

            if (!string.Equals(doc.Locale, localeKey, StringComparison.Ordinal))
            {
                errors.Add($"本地化語系鍵 {localeKey} 與文件內 Locale 欄位 ({doc.Locale}) 不一致。");
            }

            if (string.IsNullOrWhiteSpace(doc.Source))
            {
                errors.Add($"本地化語系 {localeKey} 缺少資料出處標記 (Source)。");
            }

            // 1. Elements (9) & System UI enum maps (statusEffects, workModes, captureSpheres, stats)
            ValidateStringEntries(
                localeKey,
                "elements",
                "屬性",
                CoreSchemaConstants.ValidElements.OrderBy(e => e, StringComparer.Ordinal),
                doc.Elements,
                errors);

            if (dataset.ActiveSkills is not null)
            {
                var expectedEffects = dataset.ActiveSkills.Skills
                    .SelectMany(s => s.Effects)
                    .Select(e => e.EffectType)
                    .Where(t => !string.IsNullOrWhiteSpace(t))
                    .Distinct(StringComparer.Ordinal)
                    .OrderBy(t => t, StringComparer.Ordinal);
                ValidateStringEntries(localeKey, "statusEffects", "異常狀態", expectedEffects, doc.StatusEffects, errors);
            }

            if (dataset.Progression is not null)
            {
                ValidateStringEntries(
                    localeKey,
                    "workModes",
                    "工作體制",
                    dataset.Progression.FriendshipSettings.WorkHardRateByMode.Keys.OrderBy(k => k, StringComparer.Ordinal),
                    doc.WorkModes,
                    errors);
                ValidateStringEntries(
                    localeKey,
                    "captureSpheres",
                    "帕魯球",
                    dataset.Progression.CaptureSphereLevelMap.Keys.OrderBy(k => k, StringComparer.Ordinal),
                    doc.CaptureSpheres,
                    errors);
            }

            ValidateStringEntries(
                localeKey,
                "stats",
                "基礎能力值",
                LocalizationSystemKeys.StatUiKeys.Keys,
                doc.Stats,
                errors);

            // 2. Work Suitabilities (12), 3. Pals, 6. Partner Skills, 7. Items (shared LocalizedNameDesc check)
            ValidateNameDescEntries(
                localeKey,
                "workSuitabilities",
                "工作適應性",
                CoreSchemaConstants.ImplementedWorkSuitabilities.OrderBy(w => w, StringComparer.Ordinal),
                doc.WorkSuitabilities,
                errors);
            ValidateNameDescEntries(
                localeKey,
                "pals",
                "帕魯",
                dataset.Pals.Select(p => p.Id),
                doc.Pals,
                errors);

            // 4. Passives
            foreach (var passive in dataset.Passives)
            {
                if (doc.Passives is null || !doc.Passives.TryGetValue(passive.Id, out var entry))
                {
                    errors.Add($"本地化 [{localeKey}] 缺少被動技能翻譯：passives.{passive.Id}");
                    continue;
                }

                if (LocalizationTextQuality.IsMissingOrPlaceholder(entry.Name))
                {
                    errors.Add($"本地化 [{localeKey}] 被動技能名稱空白或為佔位符：passives.{passive.Id}.name");
                }

                if (!string.IsNullOrWhiteSpace(passive.OverrideDescMsgId) && LocalizationTextQuality.IsMissingOrPlaceholder(entry.Description))
                {
                    errors.Add($"本地化 [{localeKey}] 被動技能覆寫說明缺漏或為佔位符：passives.{passive.Id}.description ({passive.OverrideDescMsgId})");
                }
                else if (entry.Description is not null && LocalizationTextQuality.IsMissingOrPlaceholder(entry.Description))
                {
                    errors.Add($"本地化 [{localeKey}] 被動技能說明為空白或佔位符：passives.{passive.Id}.description");
                }

                if (!string.IsNullOrWhiteSpace(passive.OverrideSummaryTextId) && LocalizationTextQuality.IsMissingOrPlaceholder(entry.Summary))
                {
                    errors.Add($"本地化 [{localeKey}] 被動技能摘要覆寫缺漏或為佔位符：passives.{passive.Id}.summary ({passive.OverrideSummaryTextId})");
                }
                else if (entry.Summary is not null && LocalizationTextQuality.IsMissingOrPlaceholder(entry.Summary))
                {
                    errors.Add($"本地化 [{localeKey}] 被動技能摘要為空白或佔位符：passives.{passive.Id}.summary");
                }
            }

            // 5. Active Skills
            if (dataset.ActiveSkills is not null)
            {
                foreach (var skill in dataset.ActiveSkills.Skills)
                {
                    if (doc.ActiveSkills is null || !doc.ActiveSkills.TryGetValue(skill.Id, out var entry))
                    {
                        errors.Add($"本地化 [{localeKey}] 缺少主動技能翻譯：activeSkills.{skill.Id}");
                        continue;
                    }

                    if (LocalizationTextQuality.IsMissingOrPlaceholder(entry.Name))
                    {
                        errors.Add($"本地化 [{localeKey}] 主動技能名稱空白或為佔位符：activeSkills.{skill.Id}.name");
                    }

                    var requiresDescription = skill.LearnedByPalIds.Count > 0 || skill.HasSkillFruit;
                    if (requiresDescription && LocalizationTextQuality.IsMissingOrPlaceholder(entry.Description))
                    {
                        errors.Add($"本地化 [{localeKey}] 主動技能說明缺漏或為佔位符：activeSkills.{skill.Id}.description");
                    }
                    else if (entry.Description is not null && LocalizationTextQuality.IsMissingOrPlaceholder(entry.Description))
                    {
                        errors.Add($"本地化 [{localeKey}] 主動技能說明為空白或佔位符：activeSkills.{skill.Id}.description");
                    }
                }
            }

            // 6. Partner Skills & 7. Items
            ValidateNameDescEntries(
                localeKey,
                "partnerSkills",
                "夥伴技能",
                dataset.PartnerSkills.Select(ps => ps.Id),
                doc.PartnerSkills?.ToDictionary(
                    kv => kv.Key,
                    kv => new LocalizedNameDesc(kv.Value.Name, kv.Value.Description),
                    StringComparer.Ordinal),
                errors);
            ValidateNameDescEntries(
                localeKey,
                "items",
                "道具",
                dataset.Items.Select(i => i.Id),
                doc.Items,
                errors);

            // 8. Lab Research
            if (dataset.Progression is not null)
            {
                foreach (var research in dataset.Progression.LabResearch)
                {
                    if (doc.LabResearch is null || !doc.LabResearch.TryGetValue(research.Id, out var entry))
                    {
                        errors.Add($"本地化 [{localeKey}] 缺少研究所條目翻譯：labResearch.{research.Id}");
                        continue;
                    }

                    if (LocalizationTextQuality.IsMissingOrPlaceholder(entry.Name))
                    {
                        errors.Add($"本地化 [{localeKey}] 研究所名稱空白或為佔位符：labResearch.{research.Id}.name ({research.TextId})");
                    }

                    if (!string.IsNullOrWhiteSpace(research.EffectDescriptionTextIdOverride) &&
                        LocalizationTextQuality.IsMissingOrPlaceholder(entry.EffectDescription))
                    {
                        errors.Add($"本地化 [{localeKey}] 研究所覆寫效果說明缺漏或為佔位符：labResearch.{research.Id}.effectDescription ({research.EffectDescriptionTextIdOverride})");
                    }
                    else if (entry.EffectDescription is not null && LocalizationTextQuality.IsMissingOrPlaceholder(entry.EffectDescription))
                    {
                        errors.Add($"本地化 [{localeKey}] 研究所效果說明為空白或佔位符：labResearch.{research.Id}.effectDescription");
                    }
                }
            }
        }
    }

    /// <summary>藍圖 §4.3-4：輸出的每一段文字都不得殘留未代入的 {...} 佔位符。</summary>
    private static void ValidateNoUnresolvedPlaceholders(string localeKey, LocalizationLocaleDocument doc, List<string> errors)
    {
        var element = JsonSerializer.SerializeToElement(doc, JsonDefaults.PrettyUtf8);
        Walk(element, string.Empty);

        void Walk(JsonElement node, string path)
        {
            switch (node.ValueKind)
            {
                case JsonValueKind.Object:
                    foreach (var property in node.EnumerateObject())
                    {
                        Walk(property.Value, path.Length == 0 ? property.Name : $"{path}.{property.Name}");
                    }

                    break;
                case JsonValueKind.Array:
                    var index = 0;
                    foreach (var item in node.EnumerateArray())
                    {
                        Walk(item, $"{path}[{index++}]");
                    }

                    break;
                case JsonValueKind.String:
                    var placeholders = DescriptionPlaceholders.FindPlaceholders(node.GetString()!);
                    if (placeholders.Count > 0)
                    {
                        errors.Add($"本地化 [{localeKey}] 文字殘留未代入的佔位符：{path} {string.Join(" ", placeholders)}");
                    }

                    break;
            }
        }
    }

    private static void ValidateStringEntries(
        string localeKey,
        string sectionKey,
        string sectionLabel,
        IEnumerable<string> expectedKeys,
        IReadOnlyDictionary<string, string>? entries,
        List<string> errors)
    {
        foreach (var key in expectedKeys)
        {
            if (entries is null ||
                !entries.TryGetValue(key, out var text) ||
                LocalizationTextQuality.IsMissingOrPlaceholder(text))
            {
                errors.Add($"本地化 [{localeKey}] 缺少或空白{sectionLabel}翻譯：{sectionKey}.{key}");
            }
        }
    }

    private static void ValidateNameDescEntries(
        string localeKey,
        string sectionKey,
        string sectionLabel,
        IEnumerable<string> expectedIds,
        IReadOnlyDictionary<string, LocalizedNameDesc>? entries,
        List<string> errors)
    {
        foreach (var id in expectedIds)
        {
            if (entries is null || !entries.TryGetValue(id, out var entry))
            {
                errors.Add($"本地化 [{localeKey}] 缺少{sectionLabel}翻譯：{sectionKey}.{id}");
                continue;
            }

            if (LocalizationTextQuality.IsMissingOrPlaceholder(entry.Name))
            {
                errors.Add($"本地化 [{localeKey}] {sectionLabel}名稱空白或為佔位符：{sectionKey}.{id}.name");
            }

            if (LocalizationTextQuality.IsMissingOrPlaceholder(entry.Description))
            {
                errors.Add($"本地化 [{localeKey}] {sectionLabel}說明空白或為佔位符：{sectionKey}.{id}.description");
            }
        }
    }

    private static void ValidateIconAssets(
        ExtractedCoreDataset dataset,
        PalIconAssetBundle? iconAssets,
        List<string> errors)
    {
        if (iconAssets is null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(iconAssets.SourceName))
        {
            errors.Add("帕魯頭像資產缺少來源名稱 (SourceName)。");
        }

        if (!AssetLicensePolicy.IsAllowed(iconAssets.LicenseId))
        {
            errors.Add($"帕魯頭像來源「{iconAssets.SourceName}」授權「{iconAssets.LicenseId}」不符合 ADR-0001 規範。");
        }

        if (!string.Equals(iconAssets.Format, "webp", StringComparison.OrdinalIgnoreCase))
        {
            errors.Add($"帕魯頭像格式必須為輕量 WebP（實際：{iconAssets.Format}）。");
        }

        var palIds = dataset.Pals.Select(p => p.Id).ToHashSet(StringComparer.Ordinal);
        var missingPalIds = new List<string>();

        foreach (var pal in dataset.Pals)
        {
            if (iconAssets.Icons is null || !iconAssets.Icons.TryGetValue(pal.Id, out var icon))
            {
                missingPalIds.Add(pal.Id);
                continue;
            }

            if (icon.WebpBytes is null || icon.WebpBytes.Length == 0 || !PalIconProcessor.IsValidWebp(icon.WebpBytes))
            {
                errors.Add($"帕魯 {pal.Id} 的頭像檔案不是有效的 WebP 格式。");
            }
            else if (icon.WebpBytes.Length > PalIconProcessor.MaxAllowedSingleIconBytes)
            {
                errors.Add($"帕魯 {pal.Id} 的頭像體積過大（{icon.WebpBytes.Length:N0} bytes，上限 {PalIconProcessor.MaxAllowedSingleIconBytes:N0} bytes）。");
            }

            if (icon.Width <= 0 || icon.Height <= 0)
            {
                errors.Add($"帕魯 {pal.Id} 的頭像尺寸無效（{icon.Width}x{icon.Height}）。");
            }

            if (string.IsNullOrWhiteSpace(icon.Sha256))
            {
                errors.Add($"帕魯 {pal.Id} 的頭像缺少 SHA-256 校驗值。");
            }
        }

        if (missingPalIds.Count > 0)
        {
            var sample = string.Join(", ", missingPalIds.Take(10));
            var suffix = missingPalIds.Count > 10 ? $" ...等共 {missingPalIds.Count} 隻" : "";
            errors.Add($"帕魯頭像覆蓋率未達 100%（實際 {dataset.Pals.Count - missingPalIds.Count}/{dataset.Pals.Count}），缺少頭像：{sample}{suffix}");
        }

        if (iconAssets.Icons is not null)
        {
            foreach (var iconPalId in iconAssets.Icons.Keys.OrderBy(k => k, StringComparer.Ordinal))
            {
                if (!palIds.Contains(iconPalId))
                {
                    errors.Add($"帕魯頭像包含不存在於 pals.json 的孤兒檔案：{iconPalId}");
                }
            }
        }
    }

    public const string IconCountKeyPrefix = "icons.";

    public static string GetIconCountKey(string category) => IconCountKeyPrefix + category;

    /// <summary>
    /// 圖示閘門（工單 03）：五類圖示覆蓋率 100%、每個檔案是有效的 WebP、沒有孤兒檔；
    /// 借用別隻帕魯的頭像只允許出現在 <see cref="GameIconCatalog.PalPortraitSubstitutes"/> 例外清單裡。
    /// 應有的鍵由資料集自行推出，不採信圖示集自己宣告的清單。
    /// </summary>
    private static void ValidateGameIcons(ExtractedCoreDataset dataset, GameIconSet? gameIcons, List<string> errors)
    {
        if (gameIcons is null)
        {
            return;
        }

        var expectedByCategory = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
        {
            [GameIconCategories.Pals] = dataset.Pals.Select(p => p.Id).ToList(),
            [GameIconCategories.Items] = dataset.Items
                .Select(i => i.IconName)
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Select(n => n!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList(),
            [GameIconCategories.Elements] = CoreSchemaConstants.ValidElements.ToList(),
            [GameIconCategories.Work] = CoreSchemaConstants.ImplementedWorkSuitabilities.ToList(),
            [GameIconCategories.Ui] = GameIconCatalog.UiTextures.Keys.ToList(),
        };

        foreach (var (category, expectedKeys) in expectedByCategory)
        {
            var icons = gameIcons.Icons.GetValueOrDefault(category) ?? new Dictionary<string, GameIcon>();
            // 道具的 iconName 在資料表與 items.json 間可能只差大小寫
            var keyComparer = category == GameIconCategories.Items ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
            var iconKeys = icons.Keys.ToHashSet(keyComparer);
            var expectedSet = expectedKeys.ToHashSet(keyComparer);

            var missing = expectedKeys.Where(k => !iconKeys.Contains(k)).Order(StringComparer.Ordinal).ToList();
            if (missing.Count > 0)
            {
                var sample = string.Join(", ", missing.Take(10));
                var suffix = missing.Count > 10 ? $" ...等共 {missing.Count} 個" : "";
                errors.Add($"圖示覆蓋率未達 100%：{category} 實際 {expectedKeys.Count - missing.Count}/{expectedKeys.Count}，缺少：{sample}{suffix}");
            }

            foreach (var (key, icon) in icons.OrderBy(kv => kv.Key, StringComparer.Ordinal))
            {
                if (!expectedSet.Contains(key))
                {
                    errors.Add($"圖示 {category}/{key} 不對應任何資料，是孤兒檔。");
                }

                if (!PalIconProcessor.IsValidWebp(icon.WebpBytes))
                {
                    errors.Add($"圖示 {category}/{key} 不是有效的 WebP。");
                }
                else if (icon.WebpBytes.Length > PalIconProcessor.MaxAllowedSingleIconBytes)
                {
                    errors.Add($"圖示 {category}/{key} 體積過大（{icon.WebpBytes.Length:N0} bytes）。");
                }

                if (icon.Width <= 0 || icon.Height <= 0 || icon.Width > GameIconPipeline.MaxSize || icon.Height > GameIconPipeline.MaxSize)
                {
                    errors.Add($"圖示 {category}/{key} 尺寸不合規定（{icon.Width}x{icon.Height}，上限 {GameIconPipeline.MaxSize}）。");
                }

                if (string.IsNullOrWhiteSpace(icon.SourceTexture))
                {
                    errors.Add($"圖示 {category}/{key} 沒有記錄來源貼圖。");
                }

                if (icon.SubstituteOf is not null &&
                    !(category == GameIconCategories.Pals &&
                      GameIconCatalog.PalPortraitSubstitutes.TryGetValue(key, out var allowed) &&
                      allowed == icon.SubstituteOf))
                {
                    errors.Add($"圖示 {category}/{key} 借用了 {icon.SubstituteOf} 的貼圖，但不在例外清單中。");
                }
            }
        }
    }

    private static void ValidateRegression(
        ExtractedCoreDataset dataset,
        ManifestDocument? previousManifest,
        bool allowRegression,
        PalIconAssetBundle? iconAssets,
        GameIconSet? gameIcons,
        List<string> errors,
        List<string> warnings)
    {
        if (previousManifest is null)
        {
            return;
        }

        var currentCounts = ComputeCounts(dataset, iconAssets, gameIcons);
        var guardedKeys = new List<string>
        {
            "pals",
            "uniqueCombos",
            "cakes",
            "passives",
            "passivesSurgerySupported",
            "activeSkills",
            "partnerSkills",
            "items",
            "palSoulUpgrades",
            "friendshipRanks",
            "awakeningItems",
            "talentUpFruits",
            "expLevels",
            "labResearch",
            "palGearWithTechUnlock",
        };

        if (iconAssets is not null || previousManifest.Counts.ContainsKey("palIcons"))
        {
            guardedKeys.Add("palIcons");
        }

        foreach (var prevKey in previousManifest.Counts.Keys.OrderBy(k => k, StringComparer.Ordinal))
        {
            if ((prevKey.StartsWith(CoreSchemaConstants.LocalizationModuleKeyPrefix, StringComparison.Ordinal) ||
                 prevKey.StartsWith(IconCountKeyPrefix, StringComparison.Ordinal)) &&
                !guardedKeys.Contains(prevKey))
            {
                guardedKeys.Add(prevKey);
            }
        }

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
