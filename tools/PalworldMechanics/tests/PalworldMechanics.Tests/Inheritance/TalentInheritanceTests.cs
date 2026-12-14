using PalworldMechanics.Data;
using PalworldMechanics.Inheritance;
using PalworldMechanics.Randomness;

namespace PalworldMechanics.Tests.Inheritance;

/// <summary>
/// 潛力值遺傳。來源：虛擬碼推導並以反組譯核對，0x142D3B100（權重抽選 0x142B3E540），遊戲版本 1.0.5.102999。
/// rand 順序：隨機值 HP、射擊、防禦（各 min((int)(r × 101 / 32767), 100)）→ 各項選親代 HP、射擊、防禦
/// （(int)(r × 2 / 32767) ≥ 1 選親代 B）→ Combi_TalentInheritNum 權重 [3,2,1] 抽組別 → 組別 0、1 再抽一次三選一
/// （min((int)(r × 3 / 32767), 2)）→ 有蛋糕潛力加成時三次加成（HP、射擊、防禦）。
/// 組別 2：三項都遺傳。組別 1：HP 遺傳；三選一 0＝全遺傳、1＝射擊改隨機、2＝防禦改隨機。
/// 組別 0：三選一 0＝只 HP 遺傳、1＝只射擊遺傳、2＝只防禦遺傳。
/// 攻擊（近戰、射擊兩欄）讀親代的射擊欄（+0x452）。
/// </summary>
public class TalentInheritanceTests
{
    private static readonly Talents ParentA = new(Hp: 10, Attack: 20, Defense: 30);
    private static readonly Talents ParentB = new(Hp: 70, Attack: 80, Defense: 90);

    private static TalentInheritanceRule Rule() => new(RepoData.Dataset.Settings);

    [Fact]
    public void Group2_InheritsAllThreeFromPerStatParents()
    {
        // 隨機值 100,0,50；親代 HP←A、射擊←B、防禦←B；組別 r=32767 → 2
        var random = new ScriptedRandom(32767, 0, 16384, 0, 32767, 16384, 32767);
        Assert.Equal(new Talents(Hp: 10, Attack: 80, Defense: 90), Rule().Inherit(ParentA, ParentB, null, random));
        Assert.Equal(7, random.Consumed);
    }

    [Theory]
    [InlineData(0, 10, 0, 50)]       // 三選一 0：只 HP 遺傳
    [InlineData(16384, 100, 20, 50)] // 三選一 1：只射擊遺傳
    [InlineData(32767, 100, 0, 30)]  // 三選一 2：只防禦遺傳（3 → 夾到 2）
    public void Group0_InheritsExactlyOne(int pickRand, int hp, int attack, int defense)
    {
        // 隨機值 100,0,50；親代全選 A；組別 r=0 → 0
        var random = new ScriptedRandom(32767, 0, 16384, 0, 0, 0, 0, pickRand);
        Assert.Equal(new Talents(hp, attack, defense), Rule().Inherit(ParentA, ParentB, null, random));
        Assert.Equal(8, random.Consumed);
    }

    [Theory]
    [InlineData(0, 10, 20, 30)]      // 三選一 0：全遺傳
    [InlineData(16384, 10, 0, 30)]   // 三選一 1：射擊改隨機
    [InlineData(32767, 10, 20, 50)]  // 三選一 2：防禦改隨機
    public void Group1_AlwaysInheritsHp(int pickRand, int hp, int attack, int defense)
    {
        // 組別 r=20000：20000 × 6 / 32767 ≈ 3.66，落在 (3, 5] → 組別 1
        var random = new ScriptedRandom(32767, 0, 16384, 0, 0, 0, 20000, pickRand);
        Assert.Equal(new Talents(hp, attack, defense), Rule().Inherit(ParentA, ParentB, null, random));
    }

    [Fact]
    public void GroupBoundaries_FollowWeights3To2To1()
    {
        // 權重抽選：t ＝ (float)r / 32767 × 6；t ≤ 3 → 0，t ≤ 5 → 1，其餘 → 2
        Assert.Equal(0, TalentInheritanceRule.Group(RepoData.Dataset.Settings, new ScriptedRandom(16383)));
        Assert.Equal(1, TalentInheritanceRule.Group(RepoData.Dataset.Settings, new ScriptedRandom(16384)));
        Assert.Equal(1, TalentInheritanceRule.Group(RepoData.Dataset.Settings, new ScriptedRandom(27305)));
        Assert.Equal(2, TalentInheritanceRule.Group(RepoData.Dataset.Settings, new ScriptedRandom(27307)));
    }

    [Fact]
    public void CakeBonus_AddsMinPlusRollPerStatAndClampsTo100()
    {
        // 豪華蛋糕（Cake02）：+1..+5。組別 2 全遺傳 (10,80,90)；加成 r=32767 → +5、r=0 → +1、r=32767 → +5
        var cake = RepoData.Dataset.Cakes["Cake02"];
        var random = new ScriptedRandom(0, 0, 0, 0, 32767, 32767, 32767, 32767, 0, 32767);
        Assert.Equal(new Talents(Hp: 15, Attack: 81, Defense: 95), Rule().Inherit(ParentA, ParentB, cake, random));
        Assert.Equal(10, random.Consumed);

        var high = new Talents(Hp: 99, Attack: 100, Defense: 98);
        var clamped = Rule().Inherit(high, high, cake, new ScriptedRandom(0, 0, 0, 0, 0, 0, 32767, 32767, 32767, 32767));
        Assert.Equal(new Talents(100, 100, 100), clamped);
    }

    [Theory]
    [InlineData("Cake")]
    [InlineData("Cake03")]
    [InlineData("Cake05")]
    public void CakesWithoutTalentBonus_ConsumeNoExtraRand(string cakeId)
    {
        var random = new ScriptedRandom(32767, 0, 16384, 0, 32767, 16384, 32767);
        Rule().Inherit(ParentA, ParentB, RepoData.Dataset.Cakes[cakeId], random);
        Assert.Equal(7, random.Consumed);
    }
}
