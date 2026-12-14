using System.Security.Cryptography;
using System.Text;
using PalworldExtractor.Cli.Breeding;
using PalworldMechanics.Data;

namespace PalworldExtractor.Tests.Breeding;

/// <summary>
/// verify-breeding 以工單 04 的子代物種規則（PalworldMechanics.Species.ChildSpeciesRule，0x142D1ACF0）求全配對，
/// 再與 PalCalc 黃金基準比對。預期值依虛擬碼推導的規則手算：目標＝ceil((A+B)/2)，最近者勝、同距取優先度大者、再取列序在前者。
/// </summary>
public sealed class GoldenBreedingVerifierTests
{
    // Gamma 是 Alpha♂ × Beta♀ 的特殊組合子代，不進一般公式的候選
    private static PalworldDataset Dataset() => new()
    {
        Pals =
        [
            new Pal("Alpha", "Alpha", 0, 100, 0, false, 50),
            new Pal("Beta", "Beta", 1, 200, 0, false, 50),
            new Pal("Gamma", "Gamma", 2, 150, 0, false, 50),
        ],
        UniqueCombos = [new UniqueCombo("Alpha", Gender.Male, "Beta", Gender.Female, "Gamma")],
        Cakes = new Dictionary<string, CakeEffect>(),
        Passives = [],
        Settings = new BreedingSettings([3, 2, 1], [4, 3, 2, 1], [4, 3, 2, 1], 0.05f, 0.01f, 0.5f, 0.4f, 0.1f, 90, 3),
    };

    private static readonly string[] ExpectedEntries =
    [
        Entry("Alpha", "WILDCARD", "Alpha", "WILDCARD", "Alpha"),  // 目標 100
        Entry("Alpha", "MALE", "Beta", "FEMALE", "Gamma"),         // 特殊組合
        Entry("Beta", "MALE", "Alpha", "FEMALE", "Alpha"),         // 性別不符 → 目標 150，Alpha 與 Beta 同距，列序在前者勝
        Entry("Gamma", "WILDCARD", "Alpha", "WILDCARD", "Alpha"),  // 目標 125
        Entry("Beta", "WILDCARD", "Beta", "WILDCARD", "Beta"),     // 目標 200
        Entry("Beta", "WILDCARD", "Gamma", "WILDCARD", "Beta"),    // 目標 175
        Entry("Gamma", "WILDCARD", "Gamma", "WILDCARD", "Alpha"),  // 目標 150，同距取列序在前
    ];

    [Fact]
    public void Verify_ExactMatch_SplitsGenderDependentPairsAndIgnoresParentOrder()
    {
        var report = GoldenBreedingVerifier.Verify(Dataset(), Golden(ExpectedEntries));

        Assert.True(report.IsExactMatch, GoldenBreedingVerifier.FormatTextSummary(report));
        Assert.Equal(7, report.GoldenPairCount);
        Assert.Equal(7, report.CalculatedPairCount);
        Assert.Equal(7, report.MatchedPairCount);
    }

    [Fact]
    public void Verify_WhenGoldenDiffers_ReportsMismatchedChildMissingAndExtraPairs()
    {
        var entries = ExpectedEntries.ToList();
        entries[0] = Entry("Alpha", "WILDCARD", "Alpha", "WILDCARD", "Beta");
        entries.RemoveAt(4);
        entries.Add(Entry("PhantomA", "WILDCARD", "PhantomB", "WILDCARD", "PhantomChild"));

        var report = GoldenBreedingVerifier.Verify(Dataset(), Golden(entries));

        Assert.False(report.IsExactMatch);
        var mismatch = Assert.Single(report.Mismatches);
        Assert.Equal(("Beta", "Alpha"), (mismatch.GoldenChildId, mismatch.CalculatedChildId));
        Assert.Equal("PhantomA", Assert.Single(report.MissingInCalculated).Parent1Id);
        Assert.Equal(("Beta", "Beta"), (Assert.Single(report.ExtraInCalculated).Parent1Id, report.ExtraInCalculated[0].Parent2Id));
    }

    [Fact]
    public void PinnedGolden_AcceptsOnlyThePinnedSha256()
    {
        var bytes = Encoding.UTF8.GetBytes("""{"Breeding":[]}""");
        var ex = Assert.Throws<InvalidDataException>(() => GoldenBreedingVerifier.EnsurePinnedGolden(bytes, "test"));
        Assert.Contains(GoldenBreedingVerifier.PinnedPalCalcSha256, ex.Message);
        Assert.Contains(Convert.ToHexStringLower(SHA256.HashData(bytes)), ex.Message);
    }

    [Fact]
    public void PinnedGolden_UrlNamesTheCommitNotABranch()
    {
        Assert.Contains(GoldenBreedingVerifier.PinnedPalCalcCommit, GoldenBreedingVerifier.PinnedPalCalcBreedingUrl);
        Assert.DoesNotContain("/main/", GoldenBreedingVerifier.PinnedPalCalcBreedingUrl);
    }

    private static string Entry(string p1, string g1, string p2, string g2, string child) =>
        $$"""{"Parent1InternalName":"{{p1}}","Parent1Gender":"{{g1}}","Parent2InternalName":"{{p2}}","Parent2Gender":"{{g2}}","ChildInternalName":"{{child}}"}""";

    private static string Golden(IEnumerable<string> entries) => $$"""{"Breeding":[{{string.Join(",", entries)}}]}""";
}
