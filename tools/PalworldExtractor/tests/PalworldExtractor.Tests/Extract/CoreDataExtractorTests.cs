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

    [Fact]
    public void Extract_ExtractsPassiveSkillsWithSurgeryTiersAndLegendRaidExclusionFlags()
    {
        var reader = CreateFixtureReader();

        var dataset = new CoreDataExtractor(reader).Extract(buildId: "25247047");

        // Only Category == SortDisplayable standard passives are included (non-pal / SortNotDisplayable excluded)
        Assert.DoesNotContain(dataset.Passives, p => p.Id == "HP_ACC_up1");
        Assert.DoesNotContain(dataset.Passives, p => p.Id == "AttackUp_PartnerSkill_1");
        Assert.Equal(9, dataset.Passives.Count);

        // 1. Base surgery (no chip required)
        var brave = dataset.Passives.Single(p => p.Id == "PAL_ALLAttack_up1");
        Assert.Equal(1, brave.Rank);
        Assert.True(brave.CanRandomRoll);
        Assert.Equal("standard", brave.SourceCategory);
        Assert.False(brave.IsLegendOrRaidExclusive);
        Assert.True(brave.Surgery.Supported);
        Assert.Equal("base", brave.Surgery.Tier);
        Assert.Equal(10000, brave.Surgery.Cost);
        Assert.Null(brave.Surgery.RequiredItemId);
        Assert.Single(brave.Effects, e => e.EffectType == "ShotAttack" && e.Value == 10 && e.TargetType == "ToSelf");
        Assert.Contains("always", brave.InvokeConditions);

        // 2. Reusable chip surgery (Essential_PassiveSkillChange)
        var musclehead = dataset.Passives.Single(p => p.Id == "Noukin");
        Assert.Equal(2, musclehead.Rank);
        Assert.True(musclehead.Surgery.Supported);
        Assert.Equal("reusable_chip", musclehead.Surgery.Tier);
        Assert.Equal(50000, musclehead.Surgery.Cost);
        Assert.Equal("PalPassiveSkillChange_Noukin", musclehead.Surgery.RequiredItemId);

        // 3. Consumable chip surgery (ConsumePassiveSkillChange, cost 0)
        var demonGod = dataset.Passives.Single(p => p.Id == "PAL_ALLAttack_up3");
        Assert.Equal(4, demonGod.Rank);
        Assert.True(demonGod.Surgery.Supported);
        Assert.Equal("consumable_chip", demonGod.Surgery.Tier);
        Assert.Equal(0, demonGod.Surgery.Cost);
        Assert.Equal("PalPassiveSkillChange_Consumable_PAL_ALLAttack_up3", demonGod.Surgery.RequiredItemId);

        // 4. World-tree & Mutation passives (consumable chip)
        var wtPassive = dataset.Passives.Single(p => p.Id == "WorldTree_Attack");
        Assert.Equal(5, wtPassive.Rank);
        Assert.True(wtPassive.IsWorldTreeExclusive);
        Assert.Equal("world_tree", wtPassive.SourceCategory);
        Assert.Equal("consumable_chip", wtPassive.Surgery.Tier);

        var mutPassive = dataset.Passives.Single(p => p.Id == "Mutation_Defense");
        Assert.Equal(4, mutPassive.Rank);
        Assert.True(mutPassive.IsMutationExclusive);
        Assert.Equal("mutation", mutPassive.SourceCategory);
        Assert.Equal("consumable_chip", mutPassive.Surgery.Tier);

        // 5. Non-surgery Legend & Raid & Rare & Emperor passives
        var legend = dataset.Passives.Single(p => p.Id == "Legend");
        Assert.Equal(4, legend.Rank);
        Assert.False(legend.Surgery.Supported);
        Assert.Equal("none", legend.Surgery.Tier);
        Assert.True(legend.IsLegendOrRaidExclusive);
        Assert.Equal("legend", legend.SourceCategory);

        var witch = dataset.Passives.Single(p => p.Id == "Witch");
        Assert.False(witch.Surgery.Supported);
        Assert.True(witch.IsLegendOrRaidExclusive);
        Assert.Equal("raid", witch.SourceCategory);

        var rare = dataset.Passives.Single(p => p.Id == "Rare");
        Assert.False(rare.Surgery.Supported);
        Assert.True(rare.IsRareExclusive);
        Assert.Equal("rare", rare.SourceCategory);
        Assert.False(rare.IsLegendOrRaidExclusive);

        var earthEmp = dataset.Passives.Single(p => p.Id == "ElementBoost_Earth_2_PAL");
        Assert.False(earthEmp.Surgery.Supported);
        Assert.Equal("emperor", earthEmp.SourceCategory);
        Assert.Contains("Anubis", earthEmp.InnatePalIds);
    }

    [Fact]
    public void Extract_ExtractsActiveSkillsEggOnlyMovesAndNormalizedPalLearnsets()
    {
        var reader = CreateFixtureReader();

        var dataset = new CoreDataExtractor(reader).Extract(buildId: "25247047");
        var active = dataset.ActiveSkills;

        // Disabled and non-playable/non-inheritable skills excluded
        Assert.DoesNotContain(active.Skills, s => s.Id == "TidalWave");
        Assert.DoesNotContain(active.Skills, s => s.Id == "Human_Punch");
        Assert.Equal(["DarkBall", "PowerShot", "Psychokinesis", "Unique_Anubis_Tackle"], active.Skills.Select(s => s.Id).ToList());

        // 1. Inheritable with skill fruit
        var powerShot = active.Skills.Single(s => s.Id == "PowerShot");
        Assert.Equal("Normal", powerShot.Element);
        Assert.Equal(35, powerShot.Power);
        Assert.Equal(4.0, powerShot.CoolTime, precision: 2);
        Assert.True(powerShot.CanInherit);
        Assert.False(powerShot.IsExclusive);
        Assert.True(powerShot.HasSkillFruit);
        Assert.Equal("SkillCard_PowerShot", powerShot.SkillFruitItemId);
        Assert.False(powerShot.IsEggOnlyMove);
        Assert.Equal("inheritable_with_fruit", powerShot.Classification);
        Assert.Contains("SheepBall", powerShot.LearnedByPalIds);

        // 2. Egg-only move (inheritable, no skill fruit)
        var darkBall = active.Skills.Single(s => s.Id == "DarkBall");
        Assert.True(darkBall.CanInherit);
        Assert.False(darkBall.HasSkillFruit);
        Assert.Null(darkBall.SkillFruitItemId);
        Assert.True(darkBall.IsEggOnlyMove);
        Assert.Equal("egg_only", darkBall.Classification);

        // 3. Signature exclusive move
        var tackle = active.Skills.Single(s => s.Id == "Unique_Anubis_Tackle");
        Assert.False(tackle.CanInherit);
        Assert.True(tackle.IsExclusive);
        Assert.False(tackle.HasSkillFruit);
        Assert.Equal("exclusive", tackle.Classification);
        Assert.Equal(["Anubis"], tackle.LearnedByPalIds);

        // 4. Fruit-only non-inheritable move
        var psycho = active.Skills.Single(s => s.Id == "Psychokinesis");
        Assert.False(psycho.CanInherit);
        Assert.False(psycho.IsExclusive);
        Assert.True(psycho.HasSkillFruit);
        Assert.Equal("SkillCard_Psychokinesis", psycho.SkillFruitItemId);
        Assert.Equal("fruit_only", psycho.Classification);

        // Learnsets: normalized SheepBall casing, excludes BOSS_Anubis, sorted by level
        Assert.Equal(8, active.PalLearnsets.Count);
        Assert.False(active.PalLearnsets.ContainsKey("BOSS_Anubis"));
        Assert.Single(active.PalLearnsets["SheepBall"], e => e.SkillId == "PowerShot" && e.Level == 1);
        Assert.Equal([1, 30], active.PalLearnsets["Anubis"].Select(e => e.Level).ToList());
    }

    [Fact]
    public void Extract_ExtractsPartnerSkillsMountTypesGlidersSaddlesAndUtilityTags()
    {
        var reader = CreateFixtureReader();

        var dataset = new CoreDataExtractor(reader).Extract(buildId: "25247047");

        Assert.Equal(8, dataset.PartnerSkills.Count);

        // Non-mount with active shield skill & ranch producer
        var sheep = dataset.PartnerSkills.Single(p => p.Id == "SheepBall");
        Assert.Equal("SheepBall", sheep.PalId);
        Assert.Equal("PARTNERSKILL_SheepBall", sheep.NameTextId);
        Assert.Equal("PARTNERSKILL_SheepBall_DESC", sheep.DescTextId);
        Assert.Equal("none", sheep.MountType);
        Assert.False(sheep.CanRide);
        Assert.False(sheep.IsGlider);
        // Non-mount Pal Gear is preserved in RestrictionItemIds, while RequiresSaddle remains false
        Assert.False(sheep.RequiresSaddle);
        Assert.Equal(["SkillUnlock_SheepBall"], sheep.RestrictionItemIds);
        Assert.Equal("Shiled", sheep.ActiveSkillName);
        Assert.Equal("PlayerTrigger", sheep.TriggerType);
        Assert.Equal(10.0, sheep.CoolDownTime);
        Assert.Contains("shield_defense", sheep.Tags);
        Assert.Contains("ranch_producer", sheep.Tags);

        // Ground mount resolved via Blueprint inheritance chain (BP_Alpaca_Normal -> BP_Alpaca)
        var alpaca = dataset.PartnerSkills.Single(p => p.Id == "Alpaca");
        Assert.Equal("ground", alpaca.MountType);
        Assert.True(alpaca.CanRide);
        Assert.True(alpaca.RequiresSaddle);
        Assert.Equal(["SkillUnlock_Alpaca"], alpaca.RestrictionItemIds);
        Assert.Contains("MoveSpeed", alpaca.EffectTypes);
        Assert.Contains("mount_ground", alpaca.Tags);
        Assert.Contains("ride_speed_boost", alpaca.Tags);

        // Flying mount
        var catMage = dataset.PartnerSkills.Single(p => p.Id == "CatMage");
        Assert.Equal("flying", catMage.MountType);
        Assert.True(catMage.CanRide);
        Assert.Equal("Fly", catMage.MovementType);
        Assert.True(catMage.RequiresSaddle);
        Assert.Contains("mount_flying", catMage.Tags);
        Assert.Contains("drop_boost", catMage.Tags);

        // Water mount
        var foxMage = dataset.PartnerSkills.Single(p => p.Id == "FoxMage");
        Assert.Equal("water", foxMage.MountType);
        Assert.True(foxMage.CanRide);
        Assert.Equal("Swim", foxMage.MovementType);
        Assert.Contains("mount_water", foxMage.Tags);

        // Glider pal from BP_GliderComponent
        var foxDark = dataset.PartnerSkills.Single(p => p.Id == "FoxMage_Dark");
        Assert.Equal("glider", foxDark.MountType);
        Assert.True(foxDark.IsGlider);
        Assert.False(foxDark.CanRide);
        Assert.Contains("glider", foxDark.Tags);

        // Element convert + party attack boost via ActiveSkill + TextReferencePassiveSkills
        var anubis = dataset.PartnerSkills.Single(p => p.Id == "Anubis");
        Assert.Equal("StatusUp_GiveElement", anubis.ActiveSkillName);
        Assert.Contains("element_convert", anubis.Tags);
        Assert.Contains("party_attack_boost", anubis.Tags);
    }

    [Fact]
    public void Extract_ExtractsPalRelatedItemsSubsetAndExcludesUnrelatedGearOrMaterials()
    {
        var reader = CreateFixtureReader();

        var dataset = new CoreDataExtractor(reader).Extract(buildId: "25247047");
        var byId = dataset.Items.ToDictionary(i => i.Id, StringComparer.Ordinal);

        // Unrelated weapons/building materials and dummy unimplemented books must be excluded
        Assert.False(byId.ContainsKey("AssaultRifle_Default1"));
        Assert.False(byId.ContainsKey("Wood"));
        Assert.False(byId.ContainsKey("Dummy_WorkSuitability_AddTicket_OilExtraction"));

        // Defeat drops (canonicalized from lowercase "bone" -> "Bone")
        Assert.Contains("defeat_drop", byId["Bone"].Categories);
        Assert.Contains("defeat_drop", byId["PalAwakening_Material_Ground"].Categories);

        // Ranch drops
        Assert.Contains("ranch_drop", byId["Wool"].Categories);

        // All 5 functional cakes
        foreach (var cakeId in CoreSchemaConstants.ExpectedCakeIds)
        {
            Assert.Contains("breeding_cake", byId[cakeId].Categories);
        }

        // Applied technique books
        var handcraftBook = byId["WorkSuitability_AddTicket_Handcraft"];
        Assert.Contains("work_book", handcraftBook.Categories);
        Assert.Equal("Handcraft", handcraftBook.WorkSuitability);
        Assert.True(handcraftBook.IsConsumable);

        // Surgery implants (reusable vs consumable) & gender reversal
        var noukinChip = byId["PalPassiveSkillChange_Noukin"];
        Assert.Contains("surgery_implant", noukinChip.Categories);
        Assert.Equal("Noukin", noukinChip.PassiveSkillId);
        Assert.False(noukinChip.IsConsumable);

        var demonChip = byId["PalPassiveSkillChange_Consumable_PAL_ALLAttack_up3"];
        Assert.Contains("surgery_implant", demonChip.Categories);
        Assert.Equal("PAL_ALLAttack_up3", demonChip.PassiveSkillId);
        Assert.True(demonChip.IsConsumable);

        Assert.Contains("surgery_utility", byId["PalGenderReverse"].Categories);

        // Skill fruits
        var powerFruit = byId["SkillCard_PowerShot"];
        Assert.Contains("skill_fruit", powerFruit.Categories);
        Assert.Equal("PowerShot", powerFruit.WazaId);
        Assert.True(powerFruit.IsConsumable);

        // Eggs & saddles/pal gear
        Assert.Contains("pal_egg", byId["PalEgg_Earth_05"].Categories);
        Assert.Contains("pal_egg", byId["PalEgg_MutationPal_01"].Categories);
        Assert.Contains("pal_gear", byId["SkillUnlock_Alpaca"].Categories);
        Assert.False(byId["SkillUnlock_Alpaca"].IsConsumable);
    }

    internal static InMemoryArchiveReader CreateFixtureReader(
        string? omitMonsterColumn = null,
        string? omitGameSettingProperty = null)
    {
        var monsters = new Dictionary<string, IReadOnlyDictionary<string, object?>>(StringComparer.Ordinal)
        {
            ["BOSS_SheepBall"] = MonsterRow("SheepBall", isPal: true, isBoss: true, zukan: 1, combiRank: 3050),
            ["GYM_ElecPanda"] = MonsterRow("ElecPanda", isPal: true, isTowerBoss: true, zukan: 185, combiRank: 1020),
            ["RAID_NightLady"] = MonsterRow("NightLady", isPal: true, isRaidBoss: true, zukan: 195, combiRank: 620, passive1: "Witch"),
            ["WorldTreeDragon"] = MonsterRow("WorldTreeDragon", isPal: true, isUncapturable: true, zukan: 204, combiRank: 10, ignoreCombi: true),
            ["ElecLion"] = MonsterRow("ElecLion", isPal: true, zukan: -1, combiRank: 9999, ignoreCombi: true),
            ["LizardMan_Oilrig"] = MonsterRow("LizardMan", isPal: true, zukan: 73, combiRank: 9999, ignoreCombi: true),
            ["Quest_Farmer03_SheepBall"] = MonsterRow("SheepBall", isPal: true, zukan: 1, combiRank: 3050),
            ["SheepBall"] = MonsterRow("SheepBall", isPal: true, zukan: 1, combiRank: 3050, priority: 305000, rarity: 1, food: 1, stomach: 100, monsterFarm: 1, element1: "EPalElementType::Normal"),
            ["Alpaca"] = MonsterRow("Alpaca", isPal: true, zukan: 36, combiRank: 1780, priority: 178000, rarity: 2, food: 3, stomach: 220, monsterFarm: 1, element1: "EPalElementType::Normal"),
            ["Anubis"] = MonsterRow("Anubis", isPal: true, zukan: 100, combiRank: 1140, priority: 114000, rarity: 10, food: 8, stomach: 540, handcraft: 8, mining: 6, transport: 2, element1: "EPalElementType::Earth", size: "EPalSizeType::M", passive1: "ElementBoost_Earth_2_PAL"),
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
                // Intentional lowercase "bone" to verify canonical DT_ItemDataTable key normalization (mirrors official "poppy" -> "Poppy")
                ["ItemId1"] = "bone",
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
            // Functional cakes
            ["Cake"] = ItemRow("EPalItemTypeA::Food", "EPalItemTypeB::FoodDish", rarity: 2, price: 2000),
            ["Cake02"] = ItemRow("EPalItemTypeA::Food", "EPalItemTypeB::FoodDish", rarity: 3, price: 3000),
            ["Cake03"] = ItemRow("EPalItemTypeA::Food", "EPalItemTypeB::FoodDish", rarity: 3, price: 3000),
            ["Cake04"] = ItemRow("EPalItemTypeA::Food", "EPalItemTypeB::FoodDish", rarity: 4, price: 5000),
            ["Cake05"] = ItemRow("EPalItemTypeA::Food", "EPalItemTypeB::FoodDish", rarity: 4, price: 8000),
            // Defeat drops & ranch drops
            ["Bone"] = ItemRow("EPalItemTypeA::Material", "EPalItemTypeB::MaterialMonster", rarity: 1, price: 100),
            ["PalAwakening_Material_Ground"] = ItemRow("EPalItemTypeA::Material", "EPalItemTypeB::MaterialMonster", rarity: 4, price: 1000),
            ["Wool"] = ItemRow("EPalItemTypeA::Material", "EPalItemTypeB::MaterialMonster", rarity: 1, price: 100),
            // Pal eggs
            ["PalEgg_Normal_01"] = ItemRow("EPalItemTypeA::Material", "EPalItemTypeB::MaterialPalEgg", rarity: 1, price: 100),
            ["PalEgg_Leaf_01"] = ItemRow("EPalItemTypeA::Material", "EPalItemTypeB::MaterialPalEgg", rarity: 1, price: 100),
            ["PalEgg_Dark_03"] = ItemRow("EPalItemTypeA::Material", "EPalItemTypeB::MaterialPalEgg", rarity: 3, price: 300),
            ["PalEgg_Fire_03"] = ItemRow("EPalItemTypeA::Material", "EPalItemTypeB::MaterialPalEgg", rarity: 3, price: 300),
            ["PalEgg_Earth_05"] = ItemRow("EPalItemTypeA::Material", "EPalItemTypeB::MaterialPalEgg", rarity: 4, price: 500),
            ["PalEgg_MutationPal_01"] = ItemRow("EPalItemTypeA::Material", "EPalItemTypeB::MaterialPalEgg", rarity: 4, price: 500),
            // Applied technique books
            ["WorkSuitability_AddTicket_Handcraft"] = ItemRow("EPalItemTypeA::Consume", "EPalItemTypeB::ConsumeOther", rarity: 4, price: 10000),
            ["WorkSuitability_AddTicket_Mining"] = ItemRow("EPalItemTypeA::Consume", "EPalItemTypeB::ConsumeOther", rarity: 4, price: 10000),
            // Surgery implants & gender reversal
            ["PalPassiveSkillChange_Noukin"] = ItemRow("EPalItemTypeA::Essential", "EPalItemTypeB::Essential_PassiveSkillChange", rarity: 3, price: 50000),
            ["PalPassiveSkillChange_Consumable_PAL_ALLAttack_up3"] = ItemRow("EPalItemTypeA::Consume", "EPalItemTypeB::ConsumePassiveSkillChange", rarity: 4, price: 0),
            ["PalPassiveSkillChange_Consumable_WorldTree_Attack"] = ItemRow("EPalItemTypeA::Consume", "EPalItemTypeB::ConsumePassiveSkillChange", rarity: 4, price: 0),
            ["PalPassiveSkillChange_Consumable_Mutation_Defense"] = ItemRow("EPalItemTypeA::Consume", "EPalItemTypeB::ConsumePassiveSkillChange", rarity: 4, price: 0),
            ["PalGenderReverse"] = ItemRow("EPalItemTypeA::Consume", "EPalItemTypeB::ConsumeOther", rarity: 3, price: 5000),
            // Skill fruits
            ["SkillCard_PowerShot"] = ItemRow("EPalItemTypeA::Consume", "EPalItemTypeB::ConsumeWazaMachine", rarity: 1, price: 1000, wazaId: "EPalWazaID::PowerShot"),
            ["SkillCard_Psychokinesis"] = ItemRow("EPalItemTypeA::Consume", "EPalItemTypeB::ConsumeWazaMachine", rarity: 3, price: 5000, wazaId: "EPalWazaID::Psychokinesis"),
            // Pal gear / saddles
            ["SkillUnlock_Alpaca"] = ItemRow("EPalItemTypeA::Essential", "EPalItemTypeB::Essential_PalGear", rarity: 2, price: 500),
            ["SkillUnlock_CatMage"] = ItemRow("EPalItemTypeA::Essential", "EPalItemTypeB::Essential_PalGear", rarity: 3, price: 800),
            ["SkillUnlock_FoxMage"] = ItemRow("EPalItemTypeA::Essential", "EPalItemTypeB::Essential_PalGear", rarity: 3, price: 800),
            ["SkillUnlock_SheepBall"] = ItemRow("EPalItemTypeA::Essential", "EPalItemTypeB::Essential_PalGear", rarity: 1, price: 200),
            // Unrelated gear/weapons/building items that MUST NOT leak into items.json
            ["AssaultRifle_Default1"] = ItemRow("EPalItemTypeA::Weapon", "EPalItemTypeB::WeaponAssaultRifle", rarity: 3, price: 5000),
            ["Wood"] = ItemRow("EPalItemTypeA::Material", "EPalItemTypeB::MaterialProccessing", rarity: 0, price: 10),
        };

        var passiveSkills = new Dictionary<string, IReadOnlyDictionary<string, object?>>(StringComparer.Ordinal)
        {
            ["HP_ACC_up1"] = PassiveRow(rank: 1, category: "EPalPassiveCategory::SortNotDisplayable", effectType1: "EPalPassiveSkillEffectType::MaxHP", effectValue1: 5),
            ["AttackUp_PartnerSkill_1"] = PassiveRow(rank: 1, category: "EPalPassiveCategory::SortNotDisplayable", effectType1: "EPalPassiveSkillEffectType::ShotAttack", effectValue1: 10),
            ["MoveSpeed_up_PartnerSkill_Ride_1"] = PassiveRow(rank: 1, category: "EPalPassiveCategory::SortNotDisplayable", effectType1: "EPalPassiveSkillEffectType::MoveSpeed", effectValue1: 10),
            ["ElementAddDrop_Normal_1_PAL"] = PassiveRow(rank: 1, category: "EPalPassiveCategory::SortNotDisplayable", effectType1: "EPalPassiveSkillEffectType::ElementAddItemDrop_Normal", effectValue1: 40),
            ["PAL_ALLAttack_up1"] = PassiveRow(rank: 1, addPal: true, effectType1: "EPalPassiveSkillEffectType::ShotAttack", effectValue1: 10),
            ["Noukin"] = PassiveRow(rank: 2, addPal: true, effectType1: "EPalPassiveSkillEffectType::ShotAttack", effectValue1: 30, effectType2: "EPalPassiveSkillEffectType::CraftSpeed", effectValue2: -50),
            ["PAL_ALLAttack_up3"] = PassiveRow(rank: 4, addPal: true, effectType1: "EPalPassiveSkillEffectType::ShotAttack", effectValue1: 30, effectType2: "EPalPassiveSkillEffectType::Defense", effectValue2: 5),
            ["WorldTree_Attack"] = PassiveRow(rank: 5, addWorldTreePal: true, effectType1: "EPalPassiveSkillEffectType::ShotAttack", effectValue1: 50, effectType2: "EPalPassiveSkillEffectType::Defense", effectValue2: -30),
            ["Mutation_Defense"] = PassiveRow(rank: 4, addMutationPal: true, effectType1: "EPalPassiveSkillEffectType::Defense", effectValue1: 30),
            ["Legend"] = PassiveRow(rank: 4, effectType1: "EPalPassiveSkillEffectType::ShotAttack", effectValue1: 20, effectType2: "EPalPassiveSkillEffectType::Defense", effectValue2: 20, effectType3: "EPalPassiveSkillEffectType::MoveSpeed", effectValue3: 20, overrideDesc: "PASSIVE_Legend_DESC"),
            ["Witch"] = PassiveRow(rank: 4, effectType1: "EPalPassiveSkillEffectType::ElementBoost_Dark", effectValue1: 30, effectType2: "EPalPassiveSkillEffectType::ElementBoost_Ice", effectValue2: 30),
            ["Rare"] = PassiveRow(rank: 4, addRarePal: true, effectType1: "EPalPassiveSkillEffectType::ShotAttack", effectValue1: 15, effectType2: "EPalPassiveSkillEffectType::CraftSpeed", effectValue2: 15),
            ["ElementBoost_Earth_2_PAL"] = PassiveRow(rank: 3, effectType1: "EPalPassiveSkillEffectType::ElementBoost_Earth", effectValue1: 30),
        };

        var operatingTable = new Dictionary<string, IReadOnlyDictionary<string, object?>>(StringComparer.Ordinal)
        {
            ["PAL_ALLAttack_up1"] = new Dictionary<string, object?> { ["PassiveSkill"] = "PAL_ALLAttack_up1", ["Price"] = 10000, ["RequireItemId"] = "None" },
            ["Noukin"] = new Dictionary<string, object?> { ["PassiveSkill"] = "Noukin", ["Price"] = 50000, ["RequireItemId"] = "PalPassiveSkillChange_Noukin" },
            ["PAL_ALLAttack_up3"] = new Dictionary<string, object?> { ["PassiveSkill"] = "PAL_ALLAttack_up3", ["Price"] = 0, ["RequireItemId"] = "PalPassiveSkillChange_Consumable_PAL_ALLAttack_up3" },
            ["WorldTree_Attack"] = new Dictionary<string, object?> { ["PassiveSkill"] = "WorldTree_Attack", ["Price"] = 0, ["RequireItemId"] = "PalPassiveSkillChange_Consumable_WorldTree_Attack" },
            ["Mutation_Defense"] = new Dictionary<string, object?> { ["PassiveSkill"] = "Mutation_Defense", ["Price"] = 0, ["RequireItemId"] = "PalPassiveSkillChange_Consumable_Mutation_Defense" },
        };

        var wazaTable = new Dictionary<string, IReadOnlyDictionary<string, object?>>(StringComparer.Ordinal)
        {
            ["Row_PowerShot"] = WazaRow("EPalWazaID::PowerShot", "EPalElementType::Normal", power: 35, coolTime: 4.0f, ignoreRandomInherit: false),
            ["Row_DarkBall"] = WazaRow("EPalWazaID::DarkBall", "EPalElementType::Dark", power: 40, coolTime: 4.0f, ignoreRandomInherit: false),
            ["Row_AnubisExclusive"] = WazaRow("EPalWazaID::Unique_Anubis_Tackle", "EPalElementType::Earth", power: 120, coolTime: 18.0f, ignoreRandomInherit: true),
            ["Row_Psychokinesis"] = WazaRow("EPalWazaID::Psychokinesis", "EPalElementType::Dark", power: 70, coolTime: 16.0f, ignoreRandomInherit: true),
            ["Row_Disabled"] = WazaRow("EPalWazaID::TidalWave", "EPalElementType::Water", power: 1, coolTime: 15.0f, ignoreRandomInherit: true, disabled: true),
            ["Row_HumanPunch"] = WazaRow("EPalWazaID::Human_Punch", "EPalElementType::Normal", power: 10, coolTime: 1.0f, ignoreRandomInherit: true),
        };

        var wazaMasterLevel = new Dictionary<string, IReadOnlyDictionary<string, object?>>(StringComparer.Ordinal)
        {
            // Intentional case difference on SheepBall -> sheepBall to verify case-insensitive PalID normalization
            ["SheepBall001"] = new Dictionary<string, object?> { ["PalID"] = "sheepBall", ["WazaID"] = "EPalWazaID::PowerShot", ["Level"] = 1 },
            ["Alpaca001"] = new Dictionary<string, object?> { ["PalID"] = "Alpaca", ["WazaID"] = "EPalWazaID::PowerShot", ["Level"] = 1 },
            ["Anubis001"] = new Dictionary<string, object?> { ["PalID"] = "Anubis", ["WazaID"] = "EPalWazaID::PowerShot", ["Level"] = 1 },
            ["Anubis030"] = new Dictionary<string, object?> { ["PalID"] = "Anubis", ["WazaID"] = "EPalWazaID::Unique_Anubis_Tackle", ["Level"] = 30 },
            ["CatMage001"] = new Dictionary<string, object?> { ["PalID"] = "CatMage", ["WazaID"] = "EPalWazaID::DarkBall", ["Level"] = 1 },
            ["CatMage_Fire001"] = new Dictionary<string, object?> { ["PalID"] = "CatMage_Fire", ["WazaID"] = "EPalWazaID::DarkBall", ["Level"] = 1 },
            ["FoxMage001"] = new Dictionary<string, object?> { ["PalID"] = "FoxMage", ["WazaID"] = "EPalWazaID::PowerShot", ["Level"] = 1 },
            ["FoxMage_Dark001"] = new Dictionary<string, object?> { ["PalID"] = "FoxMage_Dark", ["WazaID"] = "EPalWazaID::DarkBall", ["Level"] = 1 },
            ["Yakushima001"] = new Dictionary<string, object?> { ["PalID"] = "YakushimaMonster001", ["WazaID"] = "EPalWazaID::PowerShot", ["Level"] = 1 },
            ["Boss_Anubis001"] = new Dictionary<string, object?> { ["PalID"] = "BOSS_Anubis", ["WazaID"] = "EPalWazaID::PowerShot", ["Level"] = 1 },
        };

        var partnerSkillTable = new Dictionary<string, IReadOnlyDictionary<string, object?>>(StringComparer.Ordinal)
        {
            ["Unknown"] = new Dictionary<string, object?> { ["TriggerType"] = "EPalPartnerSkillTriggerType::PlayerTrigger", ["CoolDownTime"] = 0.0f, ["EffectTime"] = 0.0f, ["ExecCost"] = 0.0f, ["IdleCost"] = 0.0f },
            ["Shiled"] = new Dictionary<string, object?> { ["TriggerType"] = "EPalPartnerSkillTriggerType::PlayerTrigger", ["CoolDownTime"] = 10.0f, ["EffectTime"] = 30.0f, ["ExecCost"] = 1.0f, ["IdleCost"] = 1.0f },
            ["StatusUp_GiveElement"] = new Dictionary<string, object?> { ["TriggerType"] = "EPalPartnerSkillTriggerType::PlayerTrigger", ["CoolDownTime"] = 50.0f, ["EffectTime"] = 30.0f, ["ExecCost"] = 0.0f, ["IdleCost"] = 1.0f },
        };

        var partnerSkillParam = new Dictionary<string, IReadOnlyDictionary<string, object?>>(StringComparer.Ordinal)
        {
            // Non-mount with Pal Gear restriction item (shield/weapon harness, NOT a mount saddle)
            ["SheepBall"] = PartnerSkillParamRow(activeSkillName: "Shiled", restrictionItems: ["SkillUnlock_SheepBall"]),
            ["Alpaca"] = PartnerSkillParamRow(restrictionItems: ["SkillUnlock_Alpaca"], passiveSkillIds: ["MoveSpeed_up_PartnerSkill_Ride_1"]),
            ["Anubis"] = PartnerSkillParamRow(activeSkillName: "StatusUp_GiveElement", textRefPassiveIds: ["AttackUp_PartnerSkill_1"]),
            ["CatMage"] = PartnerSkillParamRow(restrictionItems: ["SkillUnlock_CatMage"], passiveSkillIds: ["ElementAddDrop_Normal_1_PAL"]),
            ["CatMage_Fire"] = PartnerSkillParamRow(),
            ["FoxMage"] = PartnerSkillParamRow(restrictionItems: ["SkillUnlock_FoxMage"]),
            ["FoxMage_Dark"] = PartnerSkillParamRow(),
            ["YakushimaMonster001"] = PartnerSkillParamRow(),
        };

        var gainWorkRankItems = new Dictionary<string, IReadOnlyDictionary<string, object?>>(StringComparer.Ordinal)
        {
            ["WorkSuitability_AddTicket_Handcraft"] = new Dictionary<string, object?> { ["WorkSuitability"] = "EPalWorkSuitability::Handcraft" },
            ["WorkSuitability_AddTicket_Mining"] = new Dictionary<string, object?> { ["WorkSuitability"] = "EPalWorkSuitability::Mining" },
            ["Dummy_WorkSuitability_AddTicket_OilExtraction"] = new Dictionary<string, object?> { ["WorkSuitability"] = "EPalWorkSuitability::OilExtraction" },
        };

        var tables = new Dictionary<string, TableReadResult>(StringComparer.OrdinalIgnoreCase)
        {
            ["Pal/Content/Pal/DataTable/Character/DT_PalMonsterParameter.uasset"] = TableReadResult.Ok(monsters),
            ["Pal/Content/Pal/DataTable/Character/DT_PalCombiUnique.uasset"] = TableReadResult.Ok(combiUnique),
            ["Pal/Content/Pal/DataTable/Character/DT_PalBPClass.uasset"] = TableReadResult.Ok(bpClasses),
            ["Pal/Content/Pal/DataTable/Character/DT_PalDropItem.uasset"] = TableReadResult.Ok(dropItems),
            ["Pal/Content/Pal/DataTable/Item/DT_ItemLotteryDataTable.uasset"] = TableReadResult.Ok(itemLottery),
            ["Pal/Content/Pal/DataTable/Item/DT_ItemDataTable.uasset"] = TableReadResult.Ok(items),
            ["Pal/Content/Pal/DataTable/Item/DT_GainWorkSuitabilityRankItem.uasset"] = TableReadResult.Ok(gainWorkRankItems),
            ["Pal/Content/Pal/DataTable/PassiveSkill/DT_PassiveSkill_Main.uasset"] = TableReadResult.Ok(passiveSkills),
            ["Pal/Content/Pal/DataTable/MapObject/DT_OperatingTablePassiveSkillDataTable.uasset"] = TableReadResult.Ok(operatingTable),
            ["Pal/Content/Pal/DataTable/Waza/DT_WazaDataTable.uasset"] = TableReadResult.Ok(wazaTable),
            ["Pal/Content/Pal/DataTable/Waza/DT_WazaMasterLevel.uasset"] = TableReadResult.Ok(wazaMasterLevel),
            ["Pal/Content/Pal/DataTable/PartnerSkill/DT_PartnerSkill.uasset"] = TableReadResult.Ok(partnerSkillTable),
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
                new AssetExportData("BP_PalRideMarkerSaddle_GEN_VARIABLE", "BP_PalRideMarkerSaddle_C", null, new Dictionary<string, object?>()),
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
            ["Pal/Content/Pal/Blueprint/Character/Monster/PalActorBP/CatMage/BP_CatMage.uasset"] = AssetExportsReadResult.Ok(
            [
                new AssetExportData("BP_PalRideMarkerSaddle_GEN_VARIABLE", "BP_PalRideMarkerSaddle_C", null, new Dictionary<string, object?>()),
                new AssetExportData("StaticCharacterParameterComponent", "PalStaticCharacterParameterComponent", null, new Dictionary<string, object?>
                {
                    ["MovementType"] = "EPalMonsterMovementType::Fly",
                }),
            ]),
            ["Pal/Content/Pal/Blueprint/Character/Monster/PalActorBP/FoxMage/BP_FoxMage.uasset"] = AssetExportsReadResult.Ok(
            [
                new AssetExportData("BP_PalRideMarkerBiggerHorse_GEN_VARIABLE", "BP_PalRideMarkerBiggerHorse_C", null, new Dictionary<string, object?>()),
                new AssetExportData("StaticCharacterParameterComponent", "PalStaticCharacterParameterComponent", null, new Dictionary<string, object?>
                {
                    ["MovementType"] = "EPalMonsterMovementType::Swim",
                }),
            ]),
            ["Pal/Content/Pal/Blueprint/Component/Glider/BP_GliderComponent.uasset"] = AssetExportsReadResult.Ok(
            [
                new AssetExportData("Default__BP_GliderComponent_C", "BP_GliderComponent_C", null, new Dictionary<string, object?>
                {
                    ["GliderPalInfos"] = new List<object?>
                    {
                        new Dictionary<string, object?>
                        {
                            ["PalName"] = new Dictionary<string, object?> { ["Key"] = "FoxMage_Dark" },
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
        string size = "EPalSizeType::XS",
        string passive1 = "None") =>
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
            ["OverridePartnerSkillNameTextID"] = "None",
            ["OverridePartnerSkillDescTextID"] = "None",
            ["PassiveSkill1"] = passive1,
            ["PassiveSkill2"] = "None",
            ["PassiveSkill3"] = "None",
            ["PassiveSkill4"] = "None",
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

    private static Dictionary<string, object?> ItemRow(
        string typeA,
        string typeB,
        int rarity = 1,
        int rank = 1,
        int price = 100,
        float weight = 1.0f,
        int maxStack = 9999,
        string wazaId = "EPalWazaID::None",
        string passiveSkillName = "None") =>
        new(StringComparer.Ordinal)
        {
            ["TypeA"] = typeA,
            ["TypeB"] = typeB,
            ["Rarity"] = rarity,
            ["Rank"] = rank,
            ["Price"] = price,
            ["Weight"] = weight,
            ["MaxStackCount"] = maxStack,
            ["IconName"] = "None",
            ["OverrideName"] = "None",
            ["OverrideDescription"] = "None",
            ["WazaID"] = wazaId,
            ["PassiveSkillName"] = passiveSkillName,
            ["bNotConsumed"] = false,
        };

    private static Dictionary<string, object?> PassiveRow(
        int rank = 1,
        string category = "EPalPassiveCategory::SortDisplayable",
        bool addPal = false,
        bool addRarePal = false,
        bool addMutationPal = false,
        bool addWorldTreePal = false,
        string effectType1 = "EPalPassiveSkillEffectType::no",
        float effectValue1 = 0,
        string effectType2 = "EPalPassiveSkillEffectType::no",
        float effectValue2 = 0,
        string effectType3 = "EPalPassiveSkillEffectType::no",
        float effectValue3 = 0,
        string overrideName = "None",
        string overrideDesc = "None") =>
        new(StringComparer.Ordinal)
        {
            ["Rank"] = rank,
            ["LotteryWeight"] = 100,
            ["Category"] = category,
            ["AddPal"] = addPal,
            ["AddRarePal"] = addRarePal,
            ["AddMutationPal"] = addMutationPal,
            ["AddWorldTreePal"] = addWorldTreePal,
            ["InvokeAlways"] = true,
            ["InvokeInOtomo"] = false,
            ["InvokeActiveOtomo"] = false,
            ["InvokeRiding"] = false,
            ["InvokeReserve"] = false,
            ["InvokeInBaseCamp"] = false,
            ["InvokeWorker"] = false,
            ["EffectType1"] = effectType1,
            ["EffectValue1"] = effectValue1,
            ["TargetType1"] = "EPalPassiveSkillEffectTargetType::ToSelf",
            ["EffectType2"] = effectType2,
            ["EffectValue2"] = effectValue2,
            ["TargetType2"] = "EPalPassiveSkillEffectTargetType::ToSelf",
            ["EffectType3"] = effectType3,
            ["EffectValue3"] = effectValue3,
            ["TargetType3"] = "EPalPassiveSkillEffectTargetType::ToSelf",
            ["EffectType4"] = "EPalPassiveSkillEffectType::no",
            ["EffectValue4"] = 0.0f,
            ["TargetType4"] = "EPalPassiveSkillEffectTargetType::None",
            ["OverrideNameTextId"] = overrideName,
            ["OverrideDescMsgID"] = overrideDesc,
            ["OverrideSummaryTextId"] = "None",
        };

    private static Dictionary<string, object?> WazaRow(
        string wazaType,
        string element,
        int power,
        float coolTime,
        bool ignoreRandomInherit,
        bool disabled = false) =>
        new(StringComparer.Ordinal)
        {
            ["WazaType"] = wazaType,
            ["Element"] = element,
            ["Category"] = "EPalWazaCategory::Shot",
            ["Power"] = power,
            ["DisplayPower"] = power,
            ["CoolTime"] = coolTime,
            ["MinRange"] = 500,
            ["MaxRange"] = 3000,
            ["IgnoreRandomInherit"] = ignoreRandomInherit,
            ["DisabledData"] = disabled,
            ["EffectType1"] = "EPalAdditionalEffectType::None",
            ["EffectValue1"] = 0,
            ["EffectValueEx1"] = 0,
            ["EffectType2"] = "EPalAdditionalEffectType::None",
            ["EffectValue2"] = 0,
            ["EffectValueEx2"] = 0,
        };

    private static Dictionary<string, object?> PartnerSkillParamRow(
        string activeSkillName = "Unknown",
        string activeSkillWazaId = "EPalWazaID::None",
        string[]? restrictionItems = null,
        string[]? passiveSkillIds = null,
        string[]? textRefPassiveIds = null,
        float[]? mainValuesByRank = null) =>
        new(StringComparer.Ordinal)
        {
            ["RestrictionItems"] = (restrictionItems ?? [])
                .Select(id => (object?)new Dictionary<string, object?> { ["Key"] = id })
                .ToList(),
            ["ActiveSkill"] = new Dictionary<string, object?>
            {
                ["SkillName"] = activeSkillName,
                ["WazaID"] = activeSkillWazaId,
                ["ActiveSkill_MainValueByRank"] = (mainValuesByRank ?? []).Select(v => (object?)v).ToList(),
            },
            ["PassiveSkills"] = passiveSkillIds is { Length: > 0 }
                ? new List<object?>
                {
                    new Dictionary<string, object?>
                    {
                        ["SkillAndParametersArray"] = passiveSkillIds.Select(pid => (object?)new Dictionary<string, object?>
                        {
                            ["SkillName"] = new Dictionary<string, object?> { ["Key"] = pid },
                        }).ToList(),
                    },
                }
                : new List<object?>(),
            ["TextReferencePassiveSkills"] = textRefPassiveIds is { Length: > 0 }
                ? new List<object?>
                {
                    new Dictionary<string, object?>
                    {
                        ["PassiveSkillIds"] = textRefPassiveIds.Select(pid => (object?)new Dictionary<string, object?> { ["Key"] = pid }).ToList(),
                    },
                }
                : new List<object?>(),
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
