using PalworldMechanics.Randomness;
using PalworldMechanics.Species;

namespace PalworldMechanics.Tests.Species;

/// <summary>
/// 頭目形態。來源：虛擬碼推導，遊戲版本 1.0.5.102999。
/// 一般蛋 0x142D1E0F0：FindChildCharacterID 之後擲 1 次 rand，(float)r / 32767 &lt; BossPalRate（+0x1D68，0.05）時換成頭目形態；
/// 突變蛋 0x142D1D620：不擲 rand，一律換成頭目形態。
/// 換形態 0x142D1C6A0：依 DT_PalMonsterParameter 列序找第一個 Tribe 相同、IsBoss、非 IsTowerBoss、非 IsRaidBoss、
/// BattleBGM ≠ Predator 的列；找不到時保留一般形態。
/// data/palworld/ 不收頭目列，所以這裡用合成列驗證規則本身。
/// </summary>
public class BossFormTests
{
    private static MonsterRow Row(string id, string tribe, bool boss = false, bool tower = false, bool raid = false, string bgm = "Cool") =>
        new(id, tribe, boss, tower, raid, bgm);

    [Fact]
    public void BossForm_IsFirstQualifyingRowOfSameTribeInTableOrder()
    {
        var rule = new BossFormRule([
            Row("Whale", "Whale"),
            Row("RAID_Whale", "Whale", boss: true, raid: true),
            Row("TOWER_Whale", "Whale", boss: true, tower: true),
            Row("PREDATOR_Whale", "Whale", boss: true, bgm: BossFormRule.PredatorBgm),
            Row("BOSS_Whale_otomo", "Whale", boss: true),
            Row("BOSS_Whale", "Whale", boss: true),
        ]);
        Assert.Equal("BOSS_Whale_otomo", rule.BossFormOf("Whale"));
    }

    [Fact]
    public void BossForm_MatchesByTribeNotById()
    {
        // 實機資料：PlantSlime_Flower 與 PlantSlime 同部族，頭目形態都是 BOSS_PlantSlime
        var rule = new BossFormRule([
            Row("PlantSlime", "PlantSlime"),
            Row("PlantSlime_Flower", "PlantSlime"),
            Row("BOSS_PlantSlime", "PlantSlime", boss: true),
        ]);
        Assert.Equal("BOSS_PlantSlime", rule.BossFormOf("PlantSlime_Flower"));
    }

    [Fact]
    public void BossForm_KeepsNormalFormWhenNoQualifyingRow()
    {
        var rule = new BossFormRule([
            Row("Islander", "Islander"),
            Row("RAID_Islander", "Islander", boss: true, raid: true),
        ]);
        Assert.Equal("Islander", rule.BossFormOf("Islander"));
    }

    [Theory]
    [InlineData(1638, true)]   // 1638 / 32767 ≈ 0.04999 < 0.05
    [InlineData(1639, false)]  // 1639 / 32767 ≈ 0.05002
    public void RollsBoss_ComparesScaledRandWithBossPalRate(int rand, bool expected)
    {
        Assert.Equal(expected, BossFormRule.RollsBoss(RepoData.Dataset.Settings.BossPalRate, new ScriptedRandom(rand)));
    }

    [Fact]
    public void BossOutcomeCount_Is1639Of32768()
    {
        Assert.Equal(1639, BossFormRule.BossOutcomeCount(RepoData.Dataset.Settings.BossPalRate));
    }
}
