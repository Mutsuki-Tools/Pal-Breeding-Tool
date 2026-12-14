using PalworldMechanics.Mutation;
using PalworldMechanics.Randomness;
using PalworldMechanics.Species;

namespace PalworldMechanics.Tests.Mutation;

/// <summary>
/// 突變判定。來源：虛擬碼推導，0x142CA77A0（判定）與產蛋迴圈 0x142F47940（每顆蛋各擲一次，蛋糕加成＝MutationRateBonusPercent × 0.01），
/// 遊戲版本 1.0.5.102999。機率＝clamp(0.01 + 加成, 0, 1)，(float)r / 32767 &lt; 機率時突變。
/// </summary>
public class MutationChanceTests
{
    [Theory]
    [InlineData(0f, 327, true)]
    [InlineData(0f, 328, false)]     // 1% → 0..327 共 328 個 rand 值
    [InlineData(2f, 983, true)]      // 豪華蔬菜蛋糕 +2%
    [InlineData(2f, 984, false)]
    [InlineData(500f, 32767, false)] // 上限 1.0：r = 32767 時 r/32767 = 1.0，不小於 1.0
    public void IsMutation_ComparesScaledRandWithClampedChance(float bonusPercent, int rand, bool expected)
    {
        var rule = new MutationRule(RepoData.Dataset);
        Assert.Equal(expected, rule.IsMutation(bonusPercent, new ScriptedRandom(rand)));
    }

    [Theory]
    [InlineData(0f, 328)]   // 328/32768 ≈ 1.001%
    [InlineData(2f, 984)]   // 984/32768 ≈ 3.003%
    public void MutationOutcomeCount_OverAll32768RandValues(float bonusPercent, int expected)
    {
        var rule = new MutationRule(RepoData.Dataset);
        Assert.Equal(expected, rule.MutationOutcomeCount(bonusPercent));
    }
}

/// <summary>
/// 突變的子代物種。來源：虛擬碼推導，0x142D1D620，遊戲版本 1.0.5.102999。
/// m＝較低親代繁殖力、d＝雙親差；n＝max(R(m×0.1), 1)；目標＝Index(n) ＋ R(m×0.5) ＋ R(d×0.4) ＋ 1（下限 1），
/// R(x)＝CVTSS2SI(2x＋0.5) &gt;&gt; 1；接著 Nearest（保留特殊組合子代），再換成頭目形態。
/// 範圍實例與研究 R3 §3.3.2 的表一致（研究取自 PalCalc 反組譯，這裡由本機虛擬碼重新推導）。
/// </summary>
public class MutationTargetTests
{
    [Theory]
    [InlineData(480, 480, 0, 241)]       // 阿努比斯同種：241..288
    [InlineData(480, 480, 32767, 288)]
    [InlineData(3050, 3050, 0, 1526)]    // 棉悠悠同種：1526..1830
    [InlineData(3050, 3050, 32767, 1830)]
    [InlineData(3050, 70, 0, 1228)]      // 棉悠悠 × 空渦龍：1228..1234
    [InlineData(70, 3050, 32767, 1234)]
    [InlineData(20, 20, 0, 11)]          // 奧滄鯨同種：11..12
    [InlineData(20, 20, 32767, 12)]
    public void Target_FromRanksAndOneRand(int rankA, int rankB, int rand, int expected)
    {
        var rule = new MutationRule(RepoData.Dataset);
        var random = new ScriptedRandom(rand);
        Assert.Equal(expected, rule.Target(rankA, rankB, random));
        Assert.Equal(1, random.Consumed);
    }

    [Fact]
    public void Target_RoundsHalvesToEvenAfterDoubling()
    {
        // m = 25：R(12.5) = CVTSS2SI(25.5) >> 1 = 26 >> 1 = 13；n = R(2.5) = CVTSS2SI(5.5) >> 1 = 6 >> 1 = 3
        // d = 0；r = 0 → Index = 0 → 目標 = 0 + 13 + 0 + 1 = 14
        var rule = new MutationRule(RepoData.Dataset);
        Assert.Equal(14, rule.Target(25, 25, new ScriptedRandom(0)));
        Assert.Equal(16, rule.Target(25, 25, new ScriptedRandom(32767))); // Index(3) 最大為 2
    }

    [Fact]
    public void Species_KeepsUniqueChildrenButNeverIgnoreCombi()
    {
        var rule = new MutationRule(RepoData.Dataset);
        // 奧滄鯨同種（目標 11..12）：最接近的合格物種是磐甲龍
        Assert.Equal("DomeArmorDragon", rule.SpeciesForTarget(11));
        Assert.Equal("DomeArmorDragon", rule.SpeciesForTarget(12));
        // 亞種冰帝龍（1220，特殊組合子代）可由突變取得，一般配種不行
        var species = ChildSpeciesRule.From(RepoData.Dataset);
        Assert.Equal("BlueDragon_Ice", rule.SpeciesForTarget(1220));
        Assert.NotEqual("BlueDragon_Ice", species.Nearest(1220, excludeUniqueChildren: true));
    }

    [Fact]
    public void ReachableSpecies_Are143()
    {
        // 枚舉 299×299 親代與全部 rand 分支；與工單 03 的取得管道（breeding_mutation 143 種）一致
        var rule = new MutationRule(RepoData.Dataset);
        Assert.Equal(143, rule.ReachableSpecies().Count);
    }
}

/// <summary>
/// 突變子代的潛力值與階級。來源：虛擬碼推導，0x142D1D620，遊戲版本 1.0.5.102999。
/// 三次 rand，各為 90 ＋ min((int)(r × 11 / 32767), 10)；第 1 次寫入攻擊（近戰與射擊兩欄，+0x81、+0x82），
/// 第 2 次寫入 HP（+0x80），第 3 次寫入防禦（+0x83）。不讀親代、不加蛋糕。階級＝Combi_MutationInitialRank＝3。
/// </summary>
public class MutationTalentTests
{
    [Fact]
    public void Talents_ThreeIndependentRollsFrom90To100()
    {
        var rule = new MutationRule(RepoData.Dataset);
        var talents = rule.RollTalents(new ScriptedRandom(32767, 0, 16384));
        Assert.Equal(100, talents.Attack);  // 第 1 次
        Assert.Equal(90, talents.Hp);       // 第 2 次
        Assert.Equal(95, talents.Defense);  // 16384 × 11 / 32767 ≈ 5.5 → 5
        Assert.Equal(3, rule.InitialRank);
    }
}
