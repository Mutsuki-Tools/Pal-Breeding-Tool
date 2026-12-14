using PalworldMechanics.Randomness;

namespace PalworldMechanics.Species;

/// <summary>DT_PalMonsterParameter 的一列中，換頭目形態用到的欄位（Tribe +0x2A、IsBoss +0xCC、IsTowerBoss +0xCD、IsRaidBoss +0xCE、BattleBGM +0xD0）。</summary>
public sealed record MonsterRow(string Id, string Tribe, bool IsBoss, bool IsTowerBoss, bool IsRaidBoss, string BattleBgm);

/// <summary>
/// 頭目形態（子代以頭目列出生）。
/// <para>證據：一般蛋 <c>0x142D1E0F0</c> 在 FindChildCharacterID 之後擲 1 次 rand，(float)r × (1/32767) &lt; BossPalRate（+0x1D68）時換形態；
/// 突變蛋 <c>0x142D1D620</c> 一律換形態，不擲 rand。換形態 <c>0x142D1C6A0</c>：依列序找第一個 Tribe 相同、IsBoss、
/// 非 IsTowerBoss、非 IsRaidBoss、BattleBGM ≠ Predator（列舉值 11）的列；找不到時保留原列。A（虛擬碼）。</para>
/// <para>data/palworld/ 沒有頭目列，這個規則需要呼叫端提供完整列表（工單 05 決定是否匯出）。
/// 實機資料（1.0.5.102999）的結果：KingWhale → BOSS_KingWhale_otomo；PlantSlime_Flower → BOSS_PlantSlime（換成另一個物種）；
/// 10 種 Yakushima 帕魯沒有合格頭目列，保留一般形態。</para>
/// </summary>
public sealed class BossFormRule(IReadOnlyList<MonsterRow> rowsInTableOrder)
{
    public const string PredatorBgm = "Predator";

    public string BossFormOf(string id)
    {
        var row = rowsInTableOrder.FirstOrDefault(r => string.Equals(r.Id, id, StringComparison.OrdinalIgnoreCase))
            ?? throw new KeyNotFoundException($"找不到列：{id}");
        var boss = rowsInTableOrder.FirstOrDefault(r =>
            !r.IsTowerBoss && !r.IsRaidBoss && r.BattleBgm != PredatorBgm
            && string.Equals(r.Tribe, row.Tribe, StringComparison.Ordinal) && r.IsBoss);
        return boss?.Id ?? row.Id;
    }

    public static bool RollsBoss(float bossPalRate, IGameRandom random) => RandomMath.Below(random, bossPalRate);

    public static int BossOutcomeCount(float bossPalRate) =>
        RandomMath.EnumerateSingleDraw(r => RollsBoss(bossPalRate, r)).GetValueOrDefault(true);
}
