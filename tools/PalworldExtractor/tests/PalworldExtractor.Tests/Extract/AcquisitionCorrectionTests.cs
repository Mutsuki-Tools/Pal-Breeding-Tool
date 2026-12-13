using PalworldExtractor.Cli.Extract;
using static PalworldExtractor.Tests.Extract.CoreDataExtractorTests;

namespace PalworldExtractor.Tests.Extract;

/// <summary>
/// 取得管道修正（藍圖 §4.3-2）：配種相關的取得管道只標在遊戲實際配得出來的物種上。
/// 預期值依研究 R3（palworld-mech-species-mutation.md §3.1–§3.3）的程序手算。
/// </summary>
public sealed class AcquisitionCorrectionTests
{
    [Fact]
    public void UniqueComboWhoseParentIsTheChild_DoesNotCountAsBreedingUnique()
    {
        // 貝菈諾娃：貝菈諾娃 × 貝菈露潔 → 貝菈諾娃。子代本來就是親代之一，不是「可由配種取得」。
        var reader = CreateFixtureReader(customize: t =>
        {
            t.Monsters["NightLady"] = FixtureMonsterRow("NightLady", combiRank: 620, priority: 62000);
            t.Monsters["NightLady_Dark"] = FixtureMonsterRow("NightLady_Dark", combiRank: 130, priority: 13000);
            t.BpClasses["NightLady"] = FixtureBpClassRow("NightLady");
            t.BpClasses["NightLady_Dark"] = FixtureBpClassRow("NightLady_Dark");
            t.CombiUnique["90"] = FixtureComboRow("NightLady", "NightLady_Dark", "NightLady");
            t.CombiUnique["91"] = FixtureComboRow("NightLady", "NightLady", "NightLady");
            t.CombiUnique["92"] = FixtureComboRow("NightLady_Dark", "NightLady_Dark", "NightLady_Dark");
        });

        var pals = new CoreDataExtractor(reader).Extract().Pals.ToDictionary(p => p.Id);

        Assert.DoesNotContain("breeding_unique", pals["NightLady"].Acquisition.Sources);
        Assert.DoesNotContain("breeding_unique", pals["NightLady_Dark"].Acquisition.Sources);
        // 異種親代的特殊組合照舊標記
        Assert.Contains("breeding_unique", pals["CatMage_Fire"].Acquisition.Sources);
    }

    [Fact]
    public void SpeciesShadowedByAnEarlierRowWithSameRankAndPriority_IsNotBreedable()
    {
        // 花冠葉泥泥與葉泥泥繁殖力、優先序都相同，列序在後，一般配種與突變都永遠選到葉泥泥。
        var reader = CreateFixtureReader(customize: t =>
        {
            t.Monsters["PlantSlime"] = FixtureMonsterRow("PlantSlime", combiRank: 1000, priority: 100000);
            t.Monsters["PlantSlime_Flower"] = FixtureMonsterRow("PlantSlime_Flower", combiRank: 1000, priority: 100000);
            t.BpClasses["PlantSlime"] = FixtureBpClassRow("PlantSlime");
            t.BpClasses["PlantSlime_Flower"] = FixtureBpClassRow("PlantSlime_Flower");
        });

        var pals = new CoreDataExtractor(reader).Extract().Pals.ToDictionary(p => p.Id);

        Assert.Contains("breeding_standard", pals["PlantSlime"].Acquisition.Sources);
        Assert.Contains("breeding_mutation", pals["PlantSlime"].Acquisition.Sources);
        Assert.DoesNotContain("breeding_standard", pals["PlantSlime_Flower"].Acquisition.Sources);
        Assert.DoesNotContain("breeding_mutation", pals["PlantSlime_Flower"].Acquisition.Sources);
        // 仍在遊戲的一般候選池內（欄位語意不變），只是永遠不會勝出
        Assert.True(pals["PlantSlime_Flower"].IsStandardBreedable);
    }

    [Fact]
    public void MutationSource_OnlyOnSpeciesThatSomeMutationTargetSelects()
    {
        // 夾具中繁殖力最高的親代是 YakushimaMonster001（3100）。突變目標上限：
        // R(0.5×3100)=1550、R(0.4×0)=0、+1、隨機 0..R(0.1×3100)−1=309 → 1860。
        // 棉悠悠（3050）比所有可能目標都遠，永遠選不到；美露帕（1780）是 1860 最近的候選。
        var pals = new CoreDataExtractor(CreateFixtureReader()).Extract().Pals.ToDictionary(p => p.Id);

        Assert.DoesNotContain("breeding_mutation", pals["SheepBall"].Acquisition.Sources);
        Assert.Contains("breeding_mutation", pals["Alpaca"].Acquisition.Sources);
        // 特殊組合子代也在突變候選池內
        Assert.Contains("breeding_mutation", pals["CatMage_Fire"].Acquisition.Sources);
        // IgnoreCombi 不會是突變結果
        Assert.DoesNotContain("breeding_mutation", pals["YakushimaMonster001"].Acquisition.Sources);
    }
}
