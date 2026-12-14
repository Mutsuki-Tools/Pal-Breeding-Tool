using PalworldMechanics.Inheritance;
using PalworldMechanics.Randomness;

namespace PalworldMechanics.Tests.Inheritance;

/// <summary>
/// 隨機追加被動（Q15）。來源：虛擬碼推導，0x142FFAB10（池初始化 0x142FFD7D0），遊戲版本 1.0.5.102999。
/// 池＝AddPal 被動依 DT_PassiveSkill_Main 列序（passives.json 的 internalIndex），總權重 T＝7360。
/// 先排除既有被動（T 扣掉其權重，池與權重副本同步移除）；每次嘗試 r＝rand() % T，逐項走訪：
/// r &lt; 副本權重[j] 時選中，否則 r −＝ 原始權重[j]（索引沒隨移除位移，即 Q15 的錯位）；走完沒選中則這次嘗試落空。
/// </summary>
public class PassiveRandomAddTests
{
    private static PassiveInheritanceRule Rule() => new(RepoData.Dataset);

    [Theory]
    [InlineData(0, "CraftSpeed_up3")]   // 池首項，權重 5
    [InlineData(5, "CraftSpeed_up2")]   // 5 − 5 = 0 < 100
    [InlineData(7359, "ReloadSpeedUp_Passive")] // 池末項
    [InlineData(7360, "CraftSpeed_up3")] // rand() % 7360 = 0
    public void RandomAdd_WalksPoolInTableOrder(int rand, string expected)
    {
        var random = new ScriptedRandom(rand);
        Assert.Equal([expected], Rule().RandomAdd([], 1, random));
        Assert.Equal(1, random.Consumed);
    }

    [Fact]
    public void RandomAdd_SubtractsOriginalWeightsAfterRemoval()
    {
        // 排除池首項 CraftSpeed_up3（權重 5）後，副本權重全為 100，但走訪仍扣原始權重 5、100、100…
        // r = 197：197 ≥ 100 → 192；192 ≥ 100 → 92；92 < 100 → 第 3 項 CraftSpeed_down1
        // （正確的加權抽選會落在第 2 項 CraftSpeed_up1；PalCalc 與研究報告的機率模型都不含這個錯位）
        Assert.Equal(["CraftSpeed_down1"], Rule().RandomAdd(["CraftSpeed_up3"], 1, new ScriptedRandom(197)));
    }

    [Theory]
    [InlineData(7259, false)]
    [InlineData(7260, true)]
    [InlineData(7354, true)]
    public void RandomAdd_AttemptCanMissAfterExclusion(int rand, bool misses)
    {
        // T = 7355；走完 84 項只扣掉 7260，r ≥ 7260 時每一步都不小於副本權重，這次嘗試落空（95/7355 的 r 值）
        var random = new ScriptedRandom(rand);
        var added = Rule().RandomAdd(["CraftSpeed_up3"], 1, random);
        Assert.Equal(misses, added.Count == 0);
        Assert.Equal(1, random.Consumed);
    }

    [Fact]
    public void RandomAdd_RemovalDuringAttemptsShiftsLaterAttempts()
    {
        // 第 1 次選中首項（權重 5）後，T = 7355；第 2 次 r = 197 同樣錯位到 CraftSpeed_down1
        Assert.Equal(["CraftSpeed_up3", "CraftSpeed_down1"], Rule().RandomAdd([], 2, new ScriptedRandom(0, 197)));
        // 第 2 次落空：只追加 1 個，仍消耗 2 次 rand
        var random = new ScriptedRandom(0, 7300);
        Assert.Equal(["CraftSpeed_up3"], Rule().RandomAdd([], 2, random));
        Assert.Equal(2, random.Consumed);
    }

    [Fact]
    public void RandomAdd_NonPoolExclusionsAreIgnored()
    {
        // MutationPal_Mutant 不在 AddPal 池：T 不變，r = 0 仍選池首項
        Assert.Equal(["CraftSpeed_up3"], Rule().RandomAdd(["MutationPal_Mutant"], 1, new ScriptedRandom(0)));
    }
}

/// <summary>
/// 單次加權抽選（突變蛋的突變專屬被動與彩虹被動）。來源：虛擬碼推導，0x142FFA9B0（經 0x142FFA8E0、0x142FFA920），
/// 遊戲版本 1.0.5.102999。T＝池總權重扣掉排除項；r＝rand() % T；依列序走訪並跳過排除項，r &lt; 權重即選中。
/// 彩虹池＝AddPal 且 Rank ≥ 4（12 項，權重 5）；突變池＝AddMutationPal（5 項，權重 100）。
/// </summary>
public class PassiveSinglePickTests
{
    private static PassiveInheritanceRule Rule() => new(RepoData.Dataset);

    [Theory]
    [InlineData(0, "MutationPal_Babysitter")]
    [InlineData(100, "MutationPal_Mutant")]
    [InlineData(499, "RideJumpCount_Increase2")]
    public void PickMutation_FromMutationPool(int rand, string expected)
    {
        Assert.Equal(expected, Rule().PickMutation([], new ScriptedRandom(rand)));
    }

    [Theory]
    [InlineData(0, "CraftSpeed_up3")]
    [InlineData(59, "RideJumpCount_Increase1")]
    [InlineData(60, "CraftSpeed_up3")]
    public void PickRainbow_FromRank4AddPalPool(int rand, string expected)
    {
        Assert.Equal(expected, Rule().PickRainbow([], new ScriptedRandom(rand)));
    }

    [Fact]
    public void PickRainbow_SkipsExcludedWithoutShifting()
    {
        // 排除 CraftSpeed_up3：T = 55；r = 0 → 下一項 Deffence_up3
        Assert.Equal("Deffence_up3", Rule().PickRainbow(["CraftSpeed_up3"], new ScriptedRandom(0)));
        Assert.Equal("RideJumpCount_Increase1", Rule().PickRainbow(["CraftSpeed_up3"], new ScriptedRandom(54)));
    }

    [Fact]
    public void Pick_ReturnsNoneWithoutRandWhenAllExcluded()
    {
        string[] all = ["MutationPal_Babysitter", "MutationPal_Mutant", "MutationPal_Immortal", "MutationPal_ExplosionResist", "RideJumpCount_Increase2"];
        var random = new ScriptedRandom();
        Assert.Null(Rule().PickMutation(all, random));
        Assert.Equal(0, random.Consumed);
    }
}

/// <summary>
/// 一般蛋的被動遺傳。來源：虛擬碼推導，0x142D39FF0，遊戲版本 1.0.5.102999。
/// 無覆寫蛋糕：k＝Combi_PassiveInheritNum 權重 [4,3,2,1] 抽選 ＋ 1；雙親被動依親代 A、B 順序去重合併；
/// 每次 Index(剩餘數) 取出一個，直到取滿 k 或取完；不滿 4 個時以 Combi_PassiveRandomAddNum [4,3,2,1] 抽 a（0..3），
/// 追加 min(a, 4 − 現有數) 次（0x142FFAB10）。
/// 有覆寫蛋糕（PassiveInheritCountOverride &gt; 0）：k＝min(覆寫, 4)，不抽權重；取完仍不滿 k 時追加 k − 現有數 次。
/// </summary>
public class PassiveInheritanceTests
{
    private static PassiveInheritanceRule Rule() => new(RepoData.Dataset);

    [Fact]
    public void InheritCount4_TakesWholeUnionThenRollsRandomAddCount()
    {
        // k：r = 32767 → 組 3 → 4；聯集 [Noukin, Deffence_up1, CraftSpeed_up1]
        // Index(3) r=0 → Noukin；Index(2) r=32767 → CraftSpeed_up1；Index(1) → Deffence_up1；追加數 r=0 → 0
        var random = new ScriptedRandom(32767, 0, 32767, 0, 0);
        var result = Rule().Inherit(["Noukin", "Deffence_up1"], ["Deffence_up1", "CraftSpeed_up1"], null, random);
        Assert.Equal(["Noukin", "CraftSpeed_up1", "Deffence_up1"], result);
        Assert.Equal(5, random.Consumed);
    }

    [Theory]
    [InlineData(13106, 1)]  // 13106 × 10 / 32767 ≈ 3.9998 ≤ 4
    [InlineData(13107, 2)]
    [InlineData(22936, 2)]
    [InlineData(22937, 3)]
    [InlineData(29490, 3)]
    [InlineData(29491, 4)]
    public void InheritCount_FollowsWeights4To3To2To1(int rand, int expected)
    {
        Assert.Equal(expected, PassiveInheritanceRule.InheritCount(RepoData.Dataset.Settings, new ScriptedRandom(rand)));
    }

    [Fact]
    public void InheritCount1_ThenRandomAddFillsUpToFour()
    {
        // k = 1：Index(2) r=0 → Noukin；追加數 r=32767 → 3，min(3, 4−1) = 3 次嘗試
        // 排除 Noukin（權重 100，位於池第 11 項）：r=0 → CraftSpeed_up3；r=0 → CraftSpeed_up2；r=0 → CraftSpeed_up1
        var random = new ScriptedRandom(0, 0, 32767, 0, 0, 0);
        var result = Rule().Inherit(["Noukin"], ["Deffence_up1"], null, random);
        Assert.Equal(["Noukin", "CraftSpeed_up3", "CraftSpeed_up2", "CraftSpeed_up1"], result);
        Assert.Equal(6, random.Consumed);
    }

    [Fact]
    public void NoParentPassives_StillRollsCountThenRandomAdd()
    {
        // k 抽 1 次（聯集為空不抽 Index）；追加數 r=22937 → 22937 × 10 / 32767 ≈ 7.00003 → 組 2 → 追加 2 次（組號即次數，不加 1）
        var random = new ScriptedRandom(32767, 22937, 0, 0);
        Assert.Equal(["CraftSpeed_up3", "CraftSpeed_up2"], Rule().Inherit([], [], null, random));
        Assert.Equal(4, random.Consumed);
    }

    [Fact]
    public void NonRollablePassivesAreInheritable()
    {
        // 突變專屬被動不在 AddPal 池，但可從親代遺傳
        var random = new ScriptedRandom(32767, 0, 0);
        Assert.Equal(["MutationPal_Mutant"], Rule().Inherit(["MutationPal_Mutant"], [], null, random));
    }

    [Fact]
    public void OverrideCake_TakesUpToOverrideWithoutWeightsThenFills()
    {
        // 金色蛋糕（Cake05）覆寫 4：不抽 k；Index(1) → Noukin；直接追加 3 次
        var cake = RepoData.Dataset.Cakes["Cake05"];
        var random = new ScriptedRandom(0, 0, 0, 0);
        Assert.Equal(["Noukin", "CraftSpeed_up3", "CraftSpeed_up2", "CraftSpeed_up1"], Rule().Inherit(["Noukin"], [], cake, random));
        Assert.Equal(4, random.Consumed);
    }

    [Theory]
    [InlineData("Cake")]
    [InlineData("Cake02")]
    [InlineData("Cake03")]
    [InlineData("Cake04")]
    public void CakesWithoutOverride_UseNormalPath(string cakeId)
    {
        var random = new ScriptedRandom(32767, 0, 32767, 0, 0);
        var result = Rule().Inherit(["Noukin", "Deffence_up1"], ["CraftSpeed_up1"], RepoData.Dataset.Cakes[cakeId], random);
        Assert.Equal(["Noukin", "CraftSpeed_up1", "Deffence_up1"], result);
    }
}

/// <summary>
/// 突變蛋的被動。來源：虛擬碼推導，0x142D1D620，遊戲版本 1.0.5.102999。
/// 無覆寫蛋糕：先抽突變專屬被動、再抽彩虹被動（都不排除）→ [突變, 彩虹]；雙親聯集扣掉這兩項後取 4 − 現有數 個；
/// 仍不滿 4 個時追加 4 − 現有數 次（排除現有被動）。不抽遺傳數與追加數的權重。
/// 有覆寫蛋糕：先跑一般遺傳 L（覆寫路徑）；彩虹排除 L；突變排除 L ＋ 彩虹；結果 [突變, 彩虹, L…] 截到 4 個。
/// </summary>
public class MutationPassiveTests
{
    private static PassiveInheritanceRule Rule() => new(RepoData.Dataset);

    [Fact]
    public void WithoutOverride_MutationThenRainbowThenParentsThenFill()
    {
        // 突變 r=0 → Babysitter；彩虹 r=0 → CraftSpeed_up3；聯集 [Noukin] Index(1)；追加 1 次 r=0：
        // 排除 CraftSpeed_up3 與 Noukin 後首項為 CraftSpeed_up2
        var random = new ScriptedRandom(0, 0, 0, 0);
        var result = Rule().InheritMutation(["Noukin"], [], null, random);
        Assert.Equal(["MutationPal_Babysitter", "CraftSpeed_up3", "Noukin", "CraftSpeed_up2"], result);
        Assert.Equal(4, random.Consumed);
    }

    [Fact]
    public void WithoutOverride_ParentCopyOfPickedPassiveIsNotDuplicated()
    {
        // 親代已有 CraftSpeed_up3：從聯集移除，剩 [Noukin]
        var random = new ScriptedRandom(0, 0, 0, 0);
        var result = Rule().InheritMutation(["CraftSpeed_up3"], ["Noukin"], null, random);
        Assert.Equal(["MutationPal_Babysitter", "CraftSpeed_up3", "Noukin", "CraftSpeed_up2"], result);
    }

    [Fact]
    public void WithOverride_PrependsMutationAndRainbowThenTruncates()
    {
        // Cake05：一般覆寫路徑 Index(4..1) 全取 r=0 → [Noukin, Deffence_up1, CraftSpeed_up1, Deffence_up2]；
        // 彩虹 r=0 → CraftSpeed_up3；突變 r=100 → Mutant；[Mutant, CraftSpeed_up3, Noukin, Deffence_up1]
        var cake = RepoData.Dataset.Cakes["Cake05"];
        var random = new ScriptedRandom(0, 0, 0, 0, 0, 100);
        var result = Rule().InheritMutation(["Noukin", "Deffence_up1"], ["CraftSpeed_up1", "Deffence_up2"], cake, random);
        Assert.Equal(["MutationPal_Mutant", "CraftSpeed_up3", "Noukin", "Deffence_up1"], result);
        Assert.Equal(6, random.Consumed);
    }

    [Fact]
    public void WithOverride_RainbowExcludesInheritedRainbow()
    {
        // L 已含 CraftSpeed_up3 → 彩虹池 T = 55，r = 0 → Deffence_up3
        var cake = RepoData.Dataset.Cakes["Cake05"];
        var random = new ScriptedRandom(0, 0, 0, 0, 0, 0);
        var result = Rule().InheritMutation(["CraftSpeed_up3", "Noukin"], ["Deffence_up1", "Deffence_up2"], cake, random);
        Assert.Equal(["MutationPal_Babysitter", "Deffence_up3", "CraftSpeed_up3", "Noukin"], result);
    }
}
