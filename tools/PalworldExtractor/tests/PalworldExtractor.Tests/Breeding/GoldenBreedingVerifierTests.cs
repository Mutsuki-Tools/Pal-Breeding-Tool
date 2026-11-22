using PalworldExtractor.Cli.Breeding;
using PalworldExtractor.Cli.Extract;
using PalworldExtractor.Tests.Extract;

namespace PalworldExtractor.Tests.Breeding;

public sealed class GoldenBreedingVerifierTests
{
    [Fact]
    public void Verify_ExactMatchWithPalCalcGoldenJson_Returns100PercentMatch()
    {
        var dataset = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract("25247047");
        var solver = new BreedingSolver(dataset.Pals, dataset.Breeding.UniqueCombos);
        var pairs = solver.GenerateAllPairs();

        // Serialize in PalCalc's breeding.json format (intentionally flipping Parent1/Parent2 on odd entries to verify order-independence)
        var goldenEntries = pairs.Select((p, idx) =>
        {
            var flip = idx % 2 == 1;
            var p1 = flip ? p.Parent2Id : p.Parent1Id;
            var g1 = ToPalCalcGender(flip ? p.Parent2Gender : p.Parent1Gender);
            var p2 = flip ? p.Parent1Id : p.Parent2Id;
            var g2 = ToPalCalcGender(flip ? p.Parent1Gender : p.Parent2Gender);
            return $$"""{"Parent1InternalName":"{{p1}}","Parent1Gender":"{{g1}}","Parent2InternalName":"{{p2}}","Parent2Gender":"{{g2}}","ChildInternalName":"{{p.ChildId}}"}""";
        });
        var goldenJson = $$"""{"Breeding":[{{string.Join(",", goldenEntries)}}]}""";

        var report = GoldenBreedingVerifier.Verify(dataset.Pals, dataset.Breeding, goldenJson);

        Assert.True(report.IsExactMatch);
        Assert.Equal(pairs.Count, report.GoldenPairCount);
        Assert.Equal(pairs.Count, report.CalculatedPairCount);
        Assert.Equal(pairs.Count, report.MatchedPairCount);
        Assert.Equal(100.0, report.MatchPercentage, precision: 4);
        Assert.Empty(report.Mismatches);
        Assert.Empty(report.MissingInCalculated);
        Assert.Empty(report.ExtraInCalculated);
    }

    [Fact]
    public void Verify_WhenGoldenDiffers_ReportsMismatchedChildMissingAndExtraPairs()
    {
        var dataset = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract("25247047");
        var solver = new BreedingSolver(dataset.Pals, dataset.Breeding.UniqueCombos);
        var pairs = solver.GenerateAllPairs().ToList();

        // Mutate first entry's child, drop second entry, add a phantom entry
        var entries = new List<string>
        {
            $$"""{"Parent1InternalName":"{{pairs[0].Parent1Id}}","Parent1Gender":"{{ToPalCalcGender(pairs[0].Parent1Gender)}}","Parent2InternalName":"{{pairs[0].Parent2Id}}","Parent2Gender":"{{ToPalCalcGender(pairs[0].Parent2Gender)}}","ChildInternalName":"WrongChild"}""",
            """{"Parent1InternalName":"PhantomA","Parent1Gender":"WILDCARD","Parent2InternalName":"PhantomB","Parent2Gender":"WILDCARD","ChildInternalName":"PhantomChild"}""",
        };
        foreach (var p in pairs.Skip(2))
        {
            entries.Add($$"""{"Parent1InternalName":"{{p.Parent1Id}}","Parent1Gender":"{{ToPalCalcGender(p.Parent1Gender)}}","Parent2InternalName":"{{p.Parent2Id}}","Parent2Gender":"{{ToPalCalcGender(p.Parent2Gender)}}","ChildInternalName":"{{p.ChildId}}"}""");
        }

        var goldenJson = $$"""{"Breeding":[{{string.Join(",", entries)}}]}""";

        var report = GoldenBreedingVerifier.Verify(dataset.Pals, dataset.Breeding, goldenJson);

        Assert.False(report.IsExactMatch);
        Assert.Single(report.Mismatches);
        Assert.Equal("WrongChild", report.Mismatches[0].GoldenChildId);
        Assert.Equal(pairs[0].ChildId, report.Mismatches[0].CalculatedChildId);
        Assert.Single(report.MissingInCalculated);
        Assert.Equal("PhantomA", report.MissingInCalculated[0].Parent1Id);
        Assert.Single(report.ExtraInCalculated);
    }

    private static string ToPalCalcGender(BreedingGender gender) => gender switch
    {
        BreedingGender.Male => "MALE",
        BreedingGender.Female => "FEMALE",
        _ => "WILDCARD",
    };
}
