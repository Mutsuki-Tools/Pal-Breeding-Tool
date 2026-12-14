using PalworldMechanics.Cakes;
using PalworldMechanics.Species;

namespace PalworldMechanics.Tests.Cakes;

/// <summary>
/// 蛋糕效果與產蛋數。來源：虛擬碼推導，產蛋迴圈 0x142F47940，遊戲版本 1.0.5.102999。
/// 配種進度滿後數空格 N；蛋數 B＝max(BreedCount, 1)（ItemEffectMap 查不到時 B＝1）；B &gt; N 時不產蛋（進度停在滿格等空位），
/// 否則產 B 顆，每顆各自擲突變判定並各自生成子代（0x142C94270），共用同一個蛋糕效果。
/// </summary>
public class CakeEffectTests
{
    [Theory]
    [InlineData("Cake", 0, 0)]
    [InlineData("Cake", 1, 1)]
    [InlineData("Cake", 5, 1)]
    [InlineData("Cake03", 1, 0)]  // 需要 2 個空格才會產蛋
    [InlineData("Cake03", 2, 2)]
    [InlineData("Cake03", 5, 2)]
    public void EggsLaid_NeedsBreedCountFreeSlots(string cakeId, int freeSlots, int expected)
    {
        Assert.Equal(expected, CakeRule.EggsLaid(RepoData.Dataset.Cakes[cakeId], freeSlots));
    }

    [Fact]
    public void EggsLaid_UnknownCakeEffectLaysOne()
    {
        Assert.Equal(1, CakeRule.EggsLaid(null, 3));
    }

    [Fact]
    public void FiveCakes_EffectsAsConsumedByRules()
    {
        // 各欄位由哪條規則讀取：潛力值 0x142D3B100、突變 0x142F47940、物種 0x142D1ACF0、產蛋數 0x142F47940、被動 0x142D39FF0
        var cakes = RepoData.Dataset.Cakes;
        Assert.Equal(5, cakes.Count);
        Assert.Equal(new CakeSummary(0, 0, 0f, 0, 1, 0, false), CakeRule.Summarize(cakes["Cake"]));
        Assert.Equal(new CakeSummary(1, 5, 0f, 0, 1, 0, false), CakeRule.Summarize(cakes["Cake02"]));
        Assert.Equal(new CakeSummary(0, 0, 0f, 0, 2, 0, false), CakeRule.Summarize(cakes["Cake03"]));
        Assert.Equal(new CakeSummary(1, 5, 2f, 0, 1, 0, false), CakeRule.Summarize(cakes["Cake04"]));
        Assert.Equal(new CakeSummary(0, 0, 0f, 0, 1, 4, true), CakeRule.Summarize(cakes["Cake05"]));
    }

    [Fact]
    public void CombiRankBonus_IsClampedTo0Through10()
    {
        // 0x142D1ACF0：目標＝clamp(CombiRankBonus, 0, 10) − (CVTSS2SI(−0.5 − (A+B)) >> 1)
        Assert.Equal(ChildSpeciesRule.StandardTarget(100, 200, 10), ChildSpeciesRule.StandardTarget(100, 200, 99));
        Assert.Equal(ChildSpeciesRule.StandardTarget(100, 200, 0), ChildSpeciesRule.StandardTarget(100, 200, -5));
        Assert.Equal(160, ChildSpeciesRule.StandardTarget(100, 200, 10));
    }
}
