using PalworldMechanics.Data;
using PalworldMechanics.Genders;
using PalworldMechanics.Randomness;

namespace PalworldMechanics.Tests.Genders;

/// <summary>
/// 子代性別。來源：虛擬碼推導，一般配種 0x142D33950、突變 0x142D1D620 尾段（同一段邏輯），遊戲版本 1.0.5.102999。
/// p＝子代物種的 MaleProbability（整數百分比）；p＜0→None、p＝100→♂、p＝0→♀（皆不抽亂數）；
/// 否則 (float)p ≤ (float)r × 0.0030518509（＝100/32767，0x1461C48A8）時為♀，反之為♂。
/// </summary>
public class ChildGenderTests
{
    [Theory]
    [InlineData(50, 16383, Data.Gender.Male)]    // 16383 × 100/32767 ≈ 49.998 < 50
    [InlineData(50, 16384, Data.Gender.Female)]  // ≈ 50.0015 ≥ 50
    [InlineData(10, 3276, Data.Gender.Male)]
    [InlineData(10, 3277, Data.Gender.Female)]
    [InlineData(99, 32767, Data.Gender.Female)]
    [InlineData(1, 0, Data.Gender.Male)]
    public void Roll_ComparesPercentWithScaledRand(int malePercent, int rand, Data.Gender expected)
    {
        var random = new ScriptedRandom(rand);
        Assert.Equal(expected, ChildGenderRule.Roll(malePercent, random));
        Assert.Equal(1, random.Consumed);
    }

    [Theory]
    [InlineData(100, Data.Gender.Male)]
    [InlineData(0, Data.Gender.Female)]
    [InlineData(-1, Data.Gender.None)]
    public void Roll_FixedPercentagesDoNotDrawRand(int malePercent, Data.Gender expected)
    {
        var random = new ScriptedRandom();
        Assert.Equal(expected, ChildGenderRule.Roll(malePercent, random));
        Assert.Equal(0, random.Consumed);
    }

    [Theory]
    [InlineData(50, 16384)]  // 正好 1/2
    [InlineData(10, 3277)]   // 略高於 10%（3277/32768 ≈ 10.0006%）
    [InlineData(70, 22937)]
    public void MaleOutcomes_CountOverAll32768RandValues(int malePercent, int expectedMaleCount)
    {
        Assert.Equal(expectedMaleCount, ChildGenderRule.MaleOutcomeCount(malePercent));
    }

    [Fact]
    public void MutatedEggGender_UsesChildSpeciesMaleProbability()
    {
        // 突變蛋與一般蛋同一套規則，依子代（頭目形態列）的 MaleProbability；
        // 頭目列與一般列的 MaleProbability 在 1.0.5.102999 全部相同（.cache 的 DT_PalMonsterParameter 核對），所以可用一般列。
        var queenBee = RepoData.Dataset.GetPal("QueenBee");
        Assert.Equal(10, queenBee.MaleProbabilityPercent);
        Assert.Equal(Data.Gender.Female, ChildGenderRule.Roll(queenBee.MaleProbabilityPercent, new ScriptedRandom(3277)));
    }
}
