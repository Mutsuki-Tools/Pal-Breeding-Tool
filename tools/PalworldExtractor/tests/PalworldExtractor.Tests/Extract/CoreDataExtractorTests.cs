using PalworldExtractor.Cli.Extract;
using PalworldExtractor.Cli.Probe;

namespace PalworldExtractor.Tests.Extract;

public sealed class CoreDataExtractorTests
{
    [Fact]
    public void Extract_FiltersToPlayablePalboxSpeciesAndSetsPaldeckAndBreedingFlags()
    {
        var reader = CreateFixtureReader();

        var dataset = new CoreDataExtractor(reader).Extract(buildId: "25247047");

        Assert.Equal("25247047", dataset.BuildId);
        Assert.Equal("1.0.5.102999", dataset.GameVersion);
        Assert.False(dataset.UsedUsmap);

        // Deterministic ordinal sorting by Id
        var ids = dataset.Pals.Select(p => p.Id).ToList();
        Assert.Equal(
            ["Alpaca", "Anubis", "CatMage", "CatMage_Fire", "FoxMage", "FoxMage_Dark", "SheepBall", "YakushimaMonster001"],
            ids);

        // Excluded entries must never appear
        Assert.DoesNotContain(dataset.Pals, p => p.Id == "BOSS_SheepBall");
        Assert.DoesNotContain(dataset.Pals, p => p.Id == "GYM_ElecPanda");
        Assert.DoesNotContain(dataset.Pals, p => p.Id == "RAID_NightLady");
        Assert.DoesNotContain(dataset.Pals, p => p.Id == "WorldTreeDragon");
        Assert.DoesNotContain(dataset.Pals, p => p.Id == "ElecLion");
        Assert.DoesNotContain(dataset.Pals, p => p.Id == "LizardMan_Oilrig");
        Assert.DoesNotContain(dataset.Pals, p => p.Id == "Quest_Farmer03_SheepBall");

        // Regular paldeck pal
        var sheep = dataset.Pals.Single(p => p.Id == "SheepBall");
        Assert.True(sheep.IsInPaldeck);
        Assert.Equal(1, sheep.PaldexNumber);
        Assert.Equal("", sheep.PaldexSuffix);
        Assert.Null(sheep.OverrideNameTextId); // "None" normalized to null
        Assert.True(sheep.IsBreedable);
        Assert.True(sheep.IsStandardBreedable);

        // Subspecies unique-only child
        var catMageFire = dataset.Pals.Single(p => p.Id == "CatMage_Fire");
        Assert.True(catMageFire.IsInPaldeck);
        Assert.Equal(56, catMageFire.PaldexNumber);
        Assert.Equal("B", catMageFire.PaldexSuffix);
        Assert.True(catMageFire.IsBreedable);
        Assert.False(catMageFire.IsStandardBreedable); // appears as child in DT_PalCombiUnique

        // Non-Paldeck Terraria collab pal
        var slime = dataset.Pals.Single(p => p.Id == "YakushimaMonster001");
        Assert.False(slime.IsInPaldeck);
        Assert.Null(slime.PaldexNumber);
        Assert.True(slime.IsBreedable);
        Assert.False(slime.IsStandardBreedable);
        Assert.True(slime.IgnoreCombi);
    }

    [Fact]
    public void Extract_ExtractsUncappedWorkSuitabilityStatsMovementEggsDropsAndInheritedRanchDrops()
    {
        var reader = CreateFixtureReader();

        var dataset = new CoreDataExtractor(reader).Extract(buildId: "25247047");

        var anubis = dataset.Pals.Single(p => p.Id == "Anubis");
        Assert.Equal(["Earth"], anubis.Elements);
        Assert.Equal(8, anubis.FoodAmount);
        Assert.Equal(540, anubis.MaxFullStomach);
        Assert.Equal(0.5, anubis.MaleProbability, precision: 4);
        Assert.Equal(10, anubis.Rarity);
        Assert.Equal("M", anubis.Size);
        Assert.Equal("Humanoid", anubis.GenusCategory);

        // Uncapped v1.0 work suitability (> 5 preserved) and OilExtraction excluded
        Assert.Equal(12, anubis.WorkSuitability.Count);
        Assert.False(anubis.WorkSuitability.ContainsKey("OilExtraction"));
        Assert.Equal(8, anubis.WorkSuitability["Handcraft"]);
        Assert.Equal(6, anubis.WorkSuitability["Mining"]);
        Assert.Equal(2, anubis.WorkSuitability["Transport"]);

        // Egg derived from BP_PalGameSetting (Rarity 10 -> Tier 5 huge, Element Earth -> PalEgg_Earth)
        Assert.Equal("PalEgg_Earth", anubis.Egg.Type);
        Assert.Equal("PalEgg_Earth_05", anubis.Egg.ItemId);
        Assert.Equal(5, anubis.Egg.Tier);
        Assert.Equal("huge", anubis.Egg.Size);
        Assert.Equal(2.0, anubis.Egg.Scale, precision: 2);

        // Multi-level defeat drops (Lv 0 and Lv 80)
        Assert.Equal(2, anubis.DefeatDrops.Count);
        Assert.Contains(anubis.DefeatDrops, d => d.ItemId == "Bone" && d.MinLevel == 0 && d.Rate == 100 && d.MinQty == 3 && d.MaxQty == 5);
        Assert.Contains(anubis.DefeatDrops, d => d.ItemId == "PalAwakening_Material_Ground" && d.MinLevel == 80 && d.MinQty == 10 && d.MaxQty == 20);
        Assert.Equal("Anubis", anubis.PartnerSkillId);

        // Direct ranch drop from BP_SheepBall
        var sheep = dataset.Pals.Single(p => p.Id == "SheepBall");
        Assert.Equal(["Wool"], sheep.RanchDrops);
        Assert.Equal("PalEgg_Normal", sheep.Egg.Type);
        Assert.Equal("PalEgg_Normal_01", sheep.Egg.ItemId);
        Assert.Equal("normal", sheep.Egg.Size);

        // Inherited ranch drop via SuperStructPath (BP_Alpaca_Normal -> BP_Alpaca)
        var alpaca = dataset.Pals.Single(p => p.Id == "Alpaca");
        Assert.Equal(["Wool"], alpaca.RanchDrops);
    }

    [Fact]
    public void Extract_ExtractsBreedingRulesMutationFiveCakesAndDeduplicatedUniqueCombos()
    {
        var reader = CreateFixtureReader();

        var dataset = new CoreDataExtractor(reader).Extract(buildId: "25247047");
        var breeding = dataset.Breeding;

        // Rules from BP_PalGameSetting
        Assert.True(breeding.Rules.SameSpeciesProducesSelf);
        Assert.Equal([3.0, 2.0, 1.0], breeding.Rules.TalentInheritWeights);
        Assert.Equal([4.0, 3.0, 2.0, 1.0], breeding.Rules.PassiveInheritWeights);
        Assert.Equal([4.0, 3.0, 2.0, 1.0], breeding.Rules.PassiveRandomAddWeights);
        Assert.Equal(0.05, breeding.Rules.BossPalRate, precision: 4);
        Assert.Equal(10, breeding.Rules.WorkSuitabilityMaxRank);
        Assert.Equal([4, 8, 12, 24], breeding.Rules.CondensationRequiredByStar);
        Assert.Equal(5, breeding.Rules.EggRankThresholds.Count);

        // Mutation rules
        Assert.Equal("PalEgg_MutationPal", breeding.Mutation.EggType);
        Assert.Equal(0.01, breeding.Mutation.BaseRate, precision: 4);
        Assert.Equal(90, breeding.Mutation.MinTalent);
        Assert.Equal(3, breeding.Mutation.InitialRank);
        Assert.True(breeding.Mutation.GuaranteesAlpha);
        Assert.True(breeding.Mutation.SkipsUniqueCombos);
        Assert.True(breeding.Mutation.AllowsUniqueOnlyOffspring);

        // All 5 functional cakes
        Assert.Equal(["Cake", "Cake02", "Cake03", "Cake04", "Cake05"], breeding.Cakes.Select(c => c.Id).ToList());
        var cake3 = breeding.Cakes.Single(c => c.Id == "Cake03");
        Assert.Equal(2, cake3.BreedCount);
        var cake4 = breeding.Cakes.Single(c => c.Id == "Cake04");
        Assert.Equal(1, cake4.TalentBonusMin);
        Assert.Equal(5, cake4.TalentBonusMax);
        Assert.Equal(2.0, cake4.MutationRateBonusPercent, precision: 2);
        var cake5 = breeding.Cakes.Single(c => c.Id == "Cake05");
        Assert.True(cake5.InheritAllActiveSkills);
        Assert.Equal(4, cake5.PassiveInheritCountOverride);

        // Unique combos: ElecLion excluded, duplicate CatMage+FoxMage row deduplicated, genders normalized
        Assert.Equal(3, breeding.UniqueCombos.Count);
        Assert.Contains(breeding.UniqueCombos, c => c.ParentA == "CatMage" && c.ParentGenderA == "male" && c.ParentB == "FoxMage" && c.ParentGenderB == "female" && c.Child == "FoxMage_Dark");
        Assert.Contains(breeding.UniqueCombos, c => c.ParentA == "CatMage" && c.ParentGenderA == "female" && c.ParentB == "FoxMage" && c.ParentGenderB == "male" && c.Child == "CatMage_Fire");
        Assert.Contains(breeding.UniqueCombos, c => c.ParentA == "YakushimaMonster001" && c.ParentGenderA == "any" && c.ParentB == "YakushimaMonster001" && c.ParentGenderB == "any" && c.Child == "YakushimaMonster001");
        Assert.Contains(dataset.Notes, n => n.Contains("重複") || n.Contains("deduplicat", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Extract_WhenRequiredColumnOrGameSettingPropertyIsMissing_ThrowsInsteadOfSilentFallback()
    {
        var readerMissingCol = CreateFixtureReader(omitMonsterColumn: "WorkSuitability_Handcraft");
        var ex1 = Assert.Throws<InvalidDataException>(() => new CoreDataExtractor(readerMissingCol).Extract("25247047"));
        Assert.Contains("WorkSuitability_Handcraft", ex1.Message);

        var readerMissingSetting = CreateFixtureReader(omitGameSettingProperty: "PalEggRankInfoArray");
        var ex2 = Assert.Throws<InvalidDataException>(() => new CoreDataExtractor(readerMissingSetting).Extract("25247047"));
        Assert.Contains("PalEggRankInfoArray", ex2.Message);
    }

    internal static InMemoryArchiveReader CreateFixtureReader(
        string? omitMonsterColumn = null,
        string? omitGameSettingProperty = null)
    {
        var monsters = new Dictionary<string, IReadOnlyDictionary<string, object?>>(StringComparer.Ordinal)
        {
            ["BOSS_SheepBall"] = MonsterRow("SheepBall", isPal: true, isBoss: true, zukan: 1, combiRank: 3050),
            ["GYM_ElecPanda"] = MonsterRow("ElecPanda", isPal: true, isTowerBoss: true, zukan: 185, combiRank: 1020),
            ["RAID_NightLady"] = MonsterRow("NightLady", isPal: true, isRaidBoss: true, zukan: 195, combiRank: 620),
            ["WorldTreeDragon"] = MonsterRow("WorldTreeDragon", isPal: true, isUncapturable: true, zukan: 204, combiRank: 10, ignoreCombi: true),
            ["ElecLion"] = MonsterRow("ElecLion", isPal: true, zukan: -1, combiRank: 9999, ignoreCombi: true),
            ["LizardMan_Oilrig"] = MonsterRow("LizardMan", isPal: true, zukan: 73, combiRank: 9999, ignoreCombi: true),
            ["Quest_Farmer03_SheepBall"] = MonsterRow("SheepBall", isPal: true, zukan: 1, combiRank: 3050),
            ["SheepBall"] = MonsterRow("SheepBall", isPal: true, zukan: 1, combiRank: 3050, priority: 305000, rarity: 1, food: 1, stomach: 100, monsterFarm: 1, element1: "EPalElementType::Normal"),
            ["Alpaca"] = MonsterRow("Alpaca", isPal: true, zukan: 36, combiRank: 1780, priority: 178000, rarity: 2, food: 3, stomach: 220, monsterFarm: 1, element1: "EPalElementType::Normal"),
            ["Anubis"] = MonsterRow("Anubis", isPal: true, zukan: 100, combiRank: 1140, priority: 114000, rarity: 10, food: 8, stomach: 540, handcraft: 8, mining: 6, transport: 2, element1: "EPalElementType::Earth", size: "EPalSizeType::M"),
            ["CatMage"] = MonsterRow("CatMage", isPal: true, zukan: 56, combiRank: 700, priority: 70000, rarity: 5, food: 4, stomach: 300, element1: "EPalElementType::Dark"),
            ["CatMage_Fire"] = MonsterRow("CatMage_Fire", isPal: true, zukan: 56, suffix: "B", combiRank: 680, priority: 68000, rarity: 6, food: 4, stomach: 300, element1: "EPalElementType::Fire", element2: "EPalElementType::Dark"),
            ["FoxMage"] = MonsterRow("FoxMage", isPal: true, zukan: 57, combiRank: 1160, priority: 116000, rarity: 5, food: 4, stomach: 300, element1: "EPalElementType::Fire"),
            ["FoxMage_Dark"] = MonsterRow("FoxMage_Dark", isPal: true, zukan: 57, suffix: "B", combiRank: 1100, priority: 110000, rarity: 6, food: 4, stomach: 300, element1: "EPalElementType::Dark"),
            ["YakushimaMonster001"] = MonsterRow("YakushimaMonster001", isPal: true, zukan: -1, combiRank: 3100, priority: 310000, ignoreCombi: true, rarity: 1, food: 2, stomach: 180, element1: "EPalElementType::Leaf"),
        };

        if (!string.IsNullOrEmpty(omitMonsterColumn))
        {
            foreach (var row in monsters.Values)
            {
                ((Dictionary<string, object?>)row).Remove(omitMonsterColumn);
            }
        }

        var combiUnique = new Dictionary<string, IReadOnlyDictionary<string, object?>>(StringComparer.Ordinal)
        {
            ["1"] = ComboRow("EPalTribeID::ElecLion", "EPalGenderType::None", "EPalTribeID::ElecLion", "EPalGenderType::None", "ElecLion"),
            ["2"] = ComboRow("EPalTribeID::CatMage", "EPalGenderType::Male", "EPalTribeID::FoxMage", "EPalGenderType::Female", "FoxMage_Dark"),
            ["3"] = ComboRow("EPalTribeID::CatMage", "EPalGenderType::Female", "EPalTribeID::FoxMage", "EPalGenderType::Male", "CatMage_Fire"),
            // Official-style duplicate row
            ["4"] = ComboRow("EPalTribeID::YakushimaMonster001", "EPalGenderType::None", "EPalTribeID::YakushimaMonster001", "EPalGenderType::None", "YakushimaMonster001"),
            ["5"] = ComboRow("EPalTribeID::YakushimaMonster001", "EPalGenderType::None", "EPalTribeID::YakushimaMonster001", "EPalGenderType::None", "YakushimaMonster001"),
        };

        var bpClasses = new Dictionary<string, IReadOnlyDictionary<string, object?>>(StringComparer.Ordinal)
        {
            ["SheepBall"] = new Dictionary<string, object?> { ["BPClass"] = "/Game/Pal/Blueprint/Character/Monster/PalActorBP/SheepBall/BP_SheepBall.BP_SheepBall_C" },
            ["Alpaca"] = new Dictionary<string, object?> { ["BPClass"] = "/Game/Pal/Blueprint/Character/Monster/PalActorBP/Alpaca/BP_Alpaca_Normal.BP_Alpaca_Normal_C" },
            ["Anubis"] = new Dictionary<string, object?> { ["BPClass"] = "/Game/Pal/Blueprint/Character/Monster/PalActorBP/Anubis/BP_Anubis.BP_Anubis_C" },
            ["CatMage"] = new Dictionary<string, object?> { ["BPClass"] = "/Game/Pal/Blueprint/Character/Monster/PalActorBP/CatMage/BP_CatMage.BP_CatMage_C" },
            ["CatMage_Fire"] = new Dictionary<string, object?> { ["BPClass"] = "/Game/Pal/Blueprint/Character/Monster/PalActorBP/CatMage/BP_CatMage_Fire.BP_CatMage_Fire_C" },
            ["FoxMage"] = new Dictionary<string, object?> { ["BPClass"] = "/Game/Pal/Blueprint/Character/Monster/PalActorBP/FoxMage/BP_FoxMage.BP_FoxMage_C" },
            ["FoxMage_Dark"] = new Dictionary<string, object?> { ["BPClass"] = "/Game/Pal/Blueprint/Character/Monster/PalActorBP/FoxMage/BP_FoxMage_Dark.BP_FoxMage_Dark_C" },
            ["YakushimaMonster001"] = new Dictionary<string, object?> { ["BPClass"] = "/Game/Pal/Blueprint/Character/Monster/PalActorBP/Yakushima/BP_YakushimaMonster001.BP_YakushimaMonster001_C" },
        };

        var dropItems = new Dictionary<string, IReadOnlyDictionary<string, object?>>(StringComparer.Ordinal)
        {
            ["Anubis000"] = new Dictionary<string, object?>
            {
                ["CharacterID"] = "Anubis",
                ["Level"] = 0,
                ["ItemId1"] = "Bone",
                ["Rate1"] = 100.0f,
                ["min1"] = 3,
                ["Max1"] = 5,
                ["ItemId2"] = "None",
                ["Rate2"] = 0.0f,
                ["min2"] = 0,
                ["Max2"] = 0,
            },
            ["Anubis080"] = new Dictionary<string, object?>
            {
                ["CharacterID"] = "Anubis",
                ["Level"] = 80,
                ["ItemId1"] = "PalAwakening_Material_Ground",
                ["Rate1"] = 100.0f,
                ["min1"] = 10,
                ["Max1"] = 20,
            },
        };

        var itemLottery = new Dictionary<string, IReadOnlyDictionary<string, object?>>(StringComparer.Ordinal)
        {
            ["Wool1"] = new Dictionary<string, object?> { ["FieldName"] = "CharacterSpawnItem_Wool_1", ["StaticItemId"] = "Wool" },
            ["Alpaca1"] = new Dictionary<string, object?> { ["FieldName"] = "CharacterSpawnItem_Alpaca_1", ["StaticItemId"] = "Wool" },
        };

        var items = new Dictionary<string, IReadOnlyDictionary<string, object?>>(StringComparer.Ordinal)
        {
            ["Cake"] = new Dictionary<string, object?> { ["TypeA"] = "EPalItemTypeA::Food" },
            ["Cake02"] = new Dictionary<string, object?> { ["TypeA"] = "EPalItemTypeA::Food" },
            ["Cake03"] = new Dictionary<string, object?> { ["TypeA"] = "EPalItemTypeA::Food" },
            ["Cake04"] = new Dictionary<string, object?> { ["TypeA"] = "EPalItemTypeA::Food" },
            ["Cake05"] = new Dictionary<string, object?> { ["TypeA"] = "EPalItemTypeA::Food" },
        };

        var partnerSkillParam = bpClasses.Keys.ToDictionary(
            k => k,
            _ => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>(),
            StringComparer.Ordinal);

        var tables = new Dictionary<string, TableReadResult>(StringComparer.OrdinalIgnoreCase)
        {
            ["Pal/Content/Pal/DataTable/Character/DT_PalMonsterParameter.uasset"] = TableReadResult.Ok(monsters),
            ["Pal/Content/Pal/DataTable/Character/DT_PalCombiUnique.uasset"] = TableReadResult.Ok(combiUnique),
            ["Pal/Content/Pal/DataTable/Character/DT_PalBPClass.uasset"] = TableReadResult.Ok(bpClasses),
            ["Pal/Content/Pal/DataTable/Character/DT_PalDropItem.uasset"] = TableReadResult.Ok(dropItems),
            ["Pal/Content/Pal/DataTable/Item/DT_ItemLotteryDataTable.uasset"] = TableReadResult.Ok(itemLottery),
            ["Pal/Content/Pal/DataTable/Item/DT_ItemDataTable.uasset"] = TableReadResult.Ok(items),
            ["Pal/Content/Pal/DataTable/PassiveSkill/DT_PartnerSkillParameter.uasset"] = TableReadResult.Ok(partnerSkillParam),
        };

        var gameSettingProps = new Dictionary<string, object?>
        {
            ["Combi_TalentInheritNum"] = new List<object?> { 3.0f, 2.0f, 1.0f },
            ["Combi_PassiveInheritNum"] = new List<object?> { 4.0f, 3.0f, 2.0f, 1.0f },
            ["Combi_PassiveRandomAddNum"] = new List<object?> { 4.0f, 3.0f, 2.0f, 1.0f },
            ["Combi_BossPalRate"] = 0.05f,
            ["WorkSuitabilityMaxRank"] = 10,
            ["CharacterRankUpRequiredNumMap"] = new List<KeyValuePair<object?, object?>>
            {
                new(1, 4), new(2, 8), new(3, 12), new(4, 24),
            },
            ["PalEggRankInfoArray"] = new List<object?>
            {
                new Dictionary<string, object?> { ["PalRarity"] = 2, ["EggScale"] = 0.7f, ["HatchingSpeedDivisionRate"] = 12.0f },
                new Dictionary<string, object?> { ["PalRarity"] = 4, ["EggScale"] = 0.9f, ["HatchingSpeedDivisionRate"] = 12.0f },
                new Dictionary<string, object?> { ["PalRarity"] = 6, ["EggScale"] = 1.1f, ["HatchingSpeedDivisionRate"] = 2.0f },
                new Dictionary<string, object?> { ["PalRarity"] = 7, ["EggScale"] = 1.5f, ["HatchingSpeedDivisionRate"] = 2.0f },
                new Dictionary<string, object?> { ["PalRarity"] = 99, ["EggScale"] = 2.0f, ["HatchingSpeedDivisionRate"] = 1.0f },
            },
            ["PalEggMapObjectIdMap"] = new List<KeyValuePair<object?, object?>>
            {
                new("EPalElementType::Normal", new Dictionary<string, object?> { ["Key"] = "PalEgg" }),
                new("EPalElementType::Fire", new Dictionary<string, object?> { ["Key"] = "PalEgg_Fire" }),
                new("EPalElementType::Water", new Dictionary<string, object?> { ["Key"] = "PalEgg_Water" }),
                new("EPalElementType::Leaf", new Dictionary<string, object?> { ["Key"] = "PalEgg_Leaf" }),
                new("EPalElementType::Electricity", new Dictionary<string, object?> { ["Key"] = "PalEgg_Electricity" }),
                new("EPalElementType::Ice", new Dictionary<string, object?> { ["Key"] = "PalEgg_Ice" }),
                new("EPalElementType::Earth", new Dictionary<string, object?> { ["Key"] = "PalEgg_Earth" }),
                new("EPalElementType::Dark", new Dictionary<string, object?> { ["Key"] = "PalEgg_Dark" }),
                new("EPalElementType::Dragon", new Dictionary<string, object?> { ["Key"] = "PalEgg_Dragon" }),
            },
            ["PalEggMapObjectId_Mutation"] = new Dictionary<string, object?> { ["Key"] = "PalEgg_MutationPal" },
        };

        if (!string.IsNullOrEmpty(omitGameSettingProperty))
        {
            gameSettingProps.Remove(omitGameSettingProperty);
        }

        var assets = new Dictionary<string, AssetExportsReadResult>(StringComparer.OrdinalIgnoreCase)
        {
            ["Pal/Content/Pal/DataAsset/MapObject/Breeding/DA_BreedingItemEffectData.uasset"] = AssetExportsReadResult.Ok(
            [
                new AssetExportData("DA_BreedingItemEffectData", "PalBreedingItemEffectDataAsset", null, new Dictionary<string, object?>
                {
                    ["ItemEffectMap"] = new List<KeyValuePair<object?, object?>>
                    {
                        new(new Dictionary<string, object?> { ["Key"] = "Cake02" }, new Dictionary<string, object?>
                        {
                            ["TalentBonusMin"] = 1, ["TalentBonusMax"] = 5, ["MutationRateBonusPercent"] = 0.0f,
                            ["CombiRankBonus"] = 0, ["BreedCount"] = 1, ["bInheritAllActiveSkills"] = false, ["PassiveInheritCountOverride"] = 0,
                        }),
                        new(new Dictionary<string, object?> { ["Key"] = "Cake03" }, new Dictionary<string, object?>
                        {
                            ["TalentBonusMin"] = 0, ["TalentBonusMax"] = 0, ["MutationRateBonusPercent"] = 0.0f,
                            ["CombiRankBonus"] = 0, ["BreedCount"] = 2, ["bInheritAllActiveSkills"] = false, ["PassiveInheritCountOverride"] = 0,
                        }),
                        new(new Dictionary<string, object?> { ["Key"] = "Cake04" }, new Dictionary<string, object?>
                        {
                            ["TalentBonusMin"] = 1, ["TalentBonusMax"] = 5, ["MutationRateBonusPercent"] = 2.0f,
                            ["CombiRankBonus"] = 0, ["BreedCount"] = 1, ["bInheritAllActiveSkills"] = false, ["PassiveInheritCountOverride"] = 0,
                        }),
                        new(new Dictionary<string, object?> { ["Key"] = "Cake05" }, new Dictionary<string, object?>
                        {
                            ["TalentBonusMin"] = 0, ["TalentBonusMax"] = 0, ["MutationRateBonusPercent"] = 0.0f,
                            ["CombiRankBonus"] = 0, ["BreedCount"] = 1, ["bInheritAllActiveSkills"] = true, ["PassiveInheritCountOverride"] = 4,
                        }),
                    },
                }),
            ]),
            ["Pal/Content/Pal/Blueprint/System/BP_PalGameSetting.uasset"] = AssetExportsReadResult.Ok(
            [
                new AssetExportData("Default__BP_PalGameSetting_C", "BP_PalGameSetting_C", null, gameSettingProps),
            ]),
            ["Pal/Content/Pal/Blueprint/Character/Monster/PalActorBP/SheepBall/BP_SheepBall.uasset"] = AssetExportsReadResult.Ok(
            [
                new AssetExportData("StaticCharacterParameterComponent", "PalStaticCharacterParameterComponent", null, new Dictionary<string, object?>
                {
                    ["SpawnItem"] = new Dictionary<string, object?>
                    {
                        ["FieldLotteryNameByRank"] = new List<KeyValuePair<object?, object?>>
                        {
                            new(1, new Dictionary<string, object?> { ["Key"] = "CharacterSpawnItem_Wool_1" }),
                        },
                    },
                }),
            ]),
            ["Pal/Content/Pal/Blueprint/Character/Monster/PalActorBP/Alpaca/BP_Alpaca_Normal.uasset"] = AssetExportsReadResult.Ok(
            [
                new AssetExportData("BP_Alpaca_Normal_C", "BlueprintGeneratedClass", "Pal/Content/Pal/Blueprint/Character/Monster/PalActorBP/Alpaca/BP_Alpaca.BP_Alpaca_C", new Dictionary<string, object?>()),
            ]),
            ["Pal/Content/Pal/Blueprint/Character/Monster/PalActorBP/Alpaca/BP_Alpaca.uasset"] = AssetExportsReadResult.Ok(
            [
                new AssetExportData("StaticCharacterParameterComponent", "PalStaticCharacterParameterComponent", null, new Dictionary<string, object?>
                {
                    ["SpawnItem"] = new Dictionary<string, object?>
                    {
                        ["FieldLotteryNameByRank"] = new List<KeyValuePair<object?, object?>>
                        {
                            new(1, new Dictionary<string, object?> { ["Key"] = "CharacterSpawnItem_Alpaca_1" }),
                        },
                    },
                }),
            ]),
        };

        var textFiles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Pal/Config/DefaultGame.ini"] = "[/Script/EngineSettings.GeneralProjectSettings]\nProjectVersion=1.0.5.102999\n",
        };

        var mountedFiles = tables.Keys.Concat(assets.Keys).Concat(textFiles.Keys).ToList();
        return new InMemoryArchiveReader(mountedFiles, tables, assets, textFiles);
    }

    private static Dictionary<string, object?> MonsterRow(
        string tribe,
        bool isPal = true,
        bool isBoss = false,
        bool isTowerBoss = false,
        bool isRaidBoss = false,
        bool isUncapturable = false,
        int zukan = 1,
        string suffix = "",
        int combiRank = 1000,
        int priority = 100000,
        bool ignoreCombi = false,
        int rarity = 1,
        int food = 2,
        int stomach = 150,
        int handcraft = 0,
        int mining = 0,
        int transport = 0,
        int monsterFarm = 0,
        string element1 = "EPalElementType::Normal",
        string element2 = "EPalElementType::None",
        string size = "EPalSizeType::XS") =>
        new(StringComparer.Ordinal)
        {
            ["Tribe"] = $"EPalTribeID::{tribe}",
            ["IsPal"] = isPal,
            ["IsBoss"] = isBoss,
            ["IsTowerBoss"] = isTowerBoss,
            ["IsRaidBoss"] = isRaidBoss,
            ["IsUncapturable"] = isUncapturable,
            ["ZukanIndex"] = zukan,
            ["ZukanIndexSuffix"] = suffix,
            ["OverrideNameTextID"] = "None",
            ["CombiRank"] = combiRank,
            ["CombiDuplicatePriority"] = priority,
            ["IgnoreCombi"] = ignoreCombi,
            ["ElementType1"] = element1,
            ["ElementType2"] = element2,
            ["Nocturnal"] = false,
            ["Size"] = size,
            ["GenusCategory"] = "EPalGenusCategoryType::Humanoid",
            ["FoodAmount"] = food,
            ["MaxFullStomach"] = stomach,
            ["FullStomachDecreaseRate"] = 1.0f,
            ["Rarity"] = rarity,
            ["Price"] = 1000,
            ["HP"] = 100,
            ["MeleeAttack"] = 100,
            ["ShotAttack"] = 100,
            ["Defense"] = 100,
            ["Support"] = 100,
            ["CraftSpeed"] = 100,
            ["MaleProbability"] = 50,
            ["SlowWalkSpeed"] = 50,
            ["WalkSpeed"] = 100,
            ["RunSpeed"] = 350,
            ["RideSprintSpeed"] = 500,
            ["TransportSpeed"] = 180,
            ["SwimSpeed"] = 100,
            ["SwimDashSpeed"] = 200,
            ["Stamina"] = 100,
            ["WorkSuitability_Collection"] = 0,
            ["WorkSuitability_Cool"] = 0,
            ["WorkSuitability_Deforest"] = 0,
            ["WorkSuitability_EmitFlame"] = 0,
            ["WorkSuitability_GenerateElectricity"] = 0,
            ["WorkSuitability_Handcraft"] = handcraft,
            ["WorkSuitability_Mining"] = mining,
            ["WorkSuitability_MonsterFarm"] = monsterFarm,
            ["WorkSuitability_OilExtraction"] = 0,
            ["WorkSuitability_ProductMedicine"] = 0,
            ["WorkSuitability_Seeding"] = 0,
            ["WorkSuitability_Transport"] = transport,
            ["WorkSuitability_Watering"] = 0,
        };

    private static Dictionary<string, object?> ComboRow(
        string parentTribeA,
        string parentGenderA,
        string parentTribeB,
        string parentGenderB,
        string childCharacterId) =>
        new(StringComparer.Ordinal)
        {
            ["ParentTribeA"] = parentTribeA,
            ["ParentGenderA"] = parentGenderA,
            ["ParentTribeB"] = parentTribeB,
            ["ParentGenderB"] = parentGenderB,
            ["ChildCharacterID"] = childCharacterId,
        };

    internal sealed class InMemoryArchiveReader(
        IReadOnlyList<string> mountedFiles,
        IReadOnlyDictionary<string, TableReadResult> tables,
        IReadOnlyDictionary<string, AssetExportsReadResult> assets,
        IReadOnlyDictionary<string, string>? textFiles = null,
        bool usedUsmap = false,
        string? usmapPath = null) : IAssetArchiveReader
    {
        public bool UsedUsmap => usedUsmap;
        public string? UsmapPath => usmapPath;
        public IReadOnlyCollection<string> ListMountedFiles() => mountedFiles;

        public TableReadResult ReadDataTable(string virtualPath) =>
            tables.TryGetValue(virtualPath, out var result)
                ? result
                : TableReadResult.Fail($"Not found: {virtualPath}");

        public AssetExportsReadResult ReadAssetExports(string virtualPath) =>
            assets.TryGetValue(virtualPath, out var result)
                ? result
                : AssetExportsReadResult.Fail($"Not found: {virtualPath}");

        public string? ReadTextFile(string virtualPath) =>
            textFiles is not null && textFiles.TryGetValue(virtualPath, out var text)
                ? text
                : null;

        public TextureProbeInfo InspectTexture(string virtualPath) => new(false, 0, 0, null, 0, false, "Unused");
        public LocresProbeInfo InspectLocres(string virtualPath) => new(false, 0, 0, [], "Unused");
        public void Dispose() { }
    }
}
