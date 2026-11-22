using PalworldExtractor.Cli.Breeding;
using PalworldExtractor.Cli.Extract;

namespace PalworldExtractor.Tests.Breeding;

public sealed class BreedingSolverTests
{
    [Fact]
    public void CalculateOffspring_StandardFormula_UsesRoundedUpMidpointAndNearestCandidate()
    {
        var pals = new[]
        {
            MakePal("Alpha", combiRank: 100, priority: 1000, internalIndex: 0),
            MakePal("Mid", combiRank: 151, priority: 1000, internalIndex: 1),
            MakePal("Other", combiRank: 149, priority: 1000, internalIndex: 2),
            MakePal("Beta", combiRank: 201, priority: 1000, internalIndex: 3),
        };
        var solver = new BreedingSolver(pals, []);

        // floor((100 + 201 + 1) / 2) = 151 -> exact match with Mid (151), not Other (149)
        var child = solver.CalculateOffspring("Alpha", BreedingGender.Wildcard, "Beta", BreedingGender.Wildcard);

        Assert.Equal("Mid", child.Id);
    }

    [Fact]
    public void CalculateOffspring_SameSpecies_ReturnsSelfEvenWhenIgnoreCombiOrUniqueOnly()
    {
        var pals = new[]
        {
            MakePal("JetDragon", combiRank: 70, priority: 7000, internalIndex: 0, ignoreCombi: true, isStandardBreedable: false),
            MakePal("SheepBall", combiRank: 3050, priority: 305000, internalIndex: 1),
        };
        var solver = new BreedingSolver(pals, []);

        var child = solver.CalculateOffspring("JetDragon", BreedingGender.Male, "JetDragon", BreedingGender.Female);

        Assert.Equal("JetDragon", child.Id);
    }

    [Fact]
    public void CalculateOffspring_UniqueComboOverridesStandardFormula_AndExcludesUniqueChildFromStandardPool()
    {
        var pals = new[]
        {
            MakePal("ParentA", combiRank: 100, priority: 1000, internalIndex: 0),
            MakePal("ParentB", combiRank: 200, priority: 1000, internalIndex: 1),
            MakePal("ParentC", combiRank: 120, priority: 1000, internalIndex: 2),
            MakePal("ParentD", combiRank: 180, priority: 1000, internalIndex: 3),
            // Exact midpoint 150, but marked unique-only (also appears as unique combo child)
            MakePal("UniqueChild", combiRank: 150, priority: 999999, internalIndex: 4, isStandardBreedable: false),
            MakePal("RegularChild", combiRank: 160, priority: 1000, internalIndex: 5),
        };
        var combos = new[]
        {
            new UniqueBreedingCombo("ParentA", "ParentB", "any", "any", "UniqueChild"),
        };
        var solver = new BreedingSolver(pals, combos);

        // Unique combo matches regardless of argument order
        Assert.Equal("UniqueChild", solver.CalculateOffspring("ParentA", BreedingGender.Wildcard, "ParentB", BreedingGender.Wildcard).Id);
        Assert.Equal("UniqueChild", solver.CalculateOffspring("ParentB", BreedingGender.Wildcard, "ParentA", BreedingGender.Wildcard).Id);

        // ParentC (120) + ParentD (180) -> target 150, must skip UniqueChild (150) and pick RegularChild (160)
        Assert.Equal("RegularChild", solver.CalculateOffspring("ParentC", BreedingGender.Wildcard, "ParentD", BreedingGender.Wildcard).Id);
    }

    [Fact]
    public void CalculateOffspring_GenderedUniqueCombos_SelectChildByParentGendersAndGenerateGenderedPairs()
    {
        var pals = new[]
        {
            MakePal("CatMage", combiRank: 700, priority: 70000, internalIndex: 0),
            MakePal("FoxMage", combiRank: 1160, priority: 116000, internalIndex: 1),
            MakePal("CatMage_Fire", combiRank: 680, priority: 68000, internalIndex: 2, isStandardBreedable: false),
            MakePal("FoxMage_Dark", combiRank: 1100, priority: 110000, internalIndex: 3, isStandardBreedable: false),
            MakePal("FallbackPal", combiRank: 930, priority: 93000, internalIndex: 4),
        };
        var combos = new[]
        {
            new UniqueBreedingCombo("CatMage", "FoxMage", "male", "female", "FoxMage_Dark"),
            new UniqueBreedingCombo("CatMage", "FoxMage", "female", "male", "CatMage_Fire"),
        };
        var solver = new BreedingSolver(pals, combos);

        Assert.Equal("FoxMage_Dark", solver.CalculateOffspring("CatMage", BreedingGender.Male, "FoxMage", BreedingGender.Female).Id);
        Assert.Equal("FoxMage_Dark", solver.CalculateOffspring("FoxMage", BreedingGender.Female, "CatMage", BreedingGender.Male).Id);
        Assert.Equal("CatMage_Fire", solver.CalculateOffspring("CatMage", BreedingGender.Female, "FoxMage", BreedingGender.Male).Id);
        Assert.Equal("CatMage_Fire", solver.CalculateOffspring("FoxMage", BreedingGender.Male, "CatMage", BreedingGender.Female).Id);

        var allPairs = solver.GenerateAllPairs();
        // 5 pals => 5*6/2 = 15 unordered pairs, +1 because CatMage+FoxMage splits into 2 gendered pairs = 16
        Assert.Equal(16, allPairs.Count);

        var catFoxPairs = allPairs
            .Where(p =>
                (p.Parent1Id == "CatMage" && p.Parent2Id == "FoxMage") ||
                (p.Parent1Id == "FoxMage" && p.Parent2Id == "CatMage"))
            .ToList();
        Assert.Equal(2, catFoxPairs.Count);
        Assert.Contains(catFoxPairs, p => p.Parent1Id == "CatMage" && p.Parent1Gender == BreedingGender.Male && p.Parent2Id == "FoxMage" && p.Parent2Gender == BreedingGender.Female && p.ChildId == "FoxMage_Dark");
        Assert.Contains(catFoxPairs, p => p.Parent1Id == "CatMage" && p.Parent1Gender == BreedingGender.Female && p.Parent2Id == "FoxMage" && p.Parent2Gender == BreedingGender.Male && p.ChildId == "CatMage_Fire");
    }

    [Fact]
    public void CalculateOffspring_TieBreaking_PrefersHigherPriorityThenLowerInternalIndex()
    {
        var pals = new[]
        {
            MakePal("ParentLow", combiRank: 100, priority: 1000, internalIndex: 0),
            MakePal("ParentHigh", combiRank: 300, priority: 1000, internalIndex: 1),
            // Target = 200. Both Distance10A (190) and Distance10B (210) are distance 10.
            // Distance10B has higher priority -> wins!
            MakePal("Distance10A", combiRank: 190, priority: 500, internalIndex: 2),
            MakePal("Distance10B", combiRank: 210, priority: 900, internalIndex: 3),
            // Equal distance AND equal priority -> lower InternalIndex wins!
            MakePal("SamePriLater", combiRank: 190, priority: 900, internalIndex: 10),
        };
        var solver = new BreedingSolver(pals, []);

        var child = solver.CalculateOffspring("ParentLow", BreedingGender.Wildcard, "ParentHigh", BreedingGender.Wildcard);
        Assert.Equal("Distance10B", child.Id);

        // Now give SamePriEarlier a lower InternalIndex than Distance10B with identical distance & priority
        var palsWithIndexTie = new[]
        {
            MakePal("ParentLow", combiRank: 100, priority: 1000, internalIndex: 0),
            MakePal("ParentHigh", combiRank: 300, priority: 1000, internalIndex: 1),
            MakePal("SamePriEarlier", combiRank: 190, priority: 900, internalIndex: 2),
            MakePal("SamePriLater", combiRank: 210, priority: 900, internalIndex: 5),
        };
        var solver2 = new BreedingSolver(palsWithIndexTie, []);
        Assert.Equal("SamePriEarlier", solver2.CalculateOffspring("ParentLow", BreedingGender.Wildcard, "ParentHigh", BreedingGender.Wildcard).Id);
    }

    private static PalRecord MakePal(
        string id,
        int combiRank,
        int priority,
        int internalIndex,
        bool ignoreCombi = false,
        bool isStandardBreedable = true) =>
        new(
            Id: id,
            Tribe: id,
            InternalIndex: internalIndex,
            PaldexNumber: internalIndex + 1,
            PaldexSuffix: "",
            OverrideNameTextId: null,
            IsInPaldeck: true,
            IsBreedable: true,
            IsStandardBreedable: isStandardBreedable,
            IgnoreCombi: ignoreCombi,
            Elements: ["Normal"],
            IsNocturnal: false,
            Size: "M",
            GenusCategory: "Humanoid",
            FoodAmount: 3,
            MaxFullStomach: 200,
            FullStomachDecreaseRate: 1.0,
            Rarity: 3,
            Price: 1000,
            Stats: new PalStats(100, 100, 100, 100, 100, 100),
            MaleProbability: 0.5,
            CombiRank: combiRank,
            CombiDuplicatePriority: priority,
            Egg: new PalEggInfo("PalEgg_Normal", "PalEgg_Normal_02", 2, "normal", 0.9, 12.0),
            WorkSuitability: CoreSchemaConstants.ImplementedWorkSuitabilities.ToDictionary(k => k, _ => 0),
            Movement: new PalMovement(50, 100, 300, 400, 150, 100, 200, 100),
            DefeatDrops: [],
            RanchDrops: [],
            PartnerSkillId: id,
            FriendshipGrowth: new PalFriendshipGrowth(1.0, 1.0, 1.0, 0.0),
            CaptureRateCorrect: 1.0,
            ExpRatio: 1.0,
            FirstDefeatRewardItemId: null,
            Acquisition: new PalAcquisition(["wild_day", "wild_night", "breeding_standard"], 1, 10));
}
