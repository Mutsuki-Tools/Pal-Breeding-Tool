using PalworldMechanics.Data;

namespace PalworldMechanics.Cakes;

/// <summary>規則實際讀取的蛋糕效果欄位。</summary>
public sealed record CakeSummary(
    int TalentBonusMin,
    int TalentBonusMax,
    float MutationRateBonusPercent,
    int CombiRankBonus,
    int EggsPerBreeding,
    int PassiveInheritCountOverride,
    bool InheritAllActiveSkills);

/// <summary>
/// 蛋糕效果。效果表是 <c>DA_BreedingItemEffectData.ItemEffectMap</c>（結構 <c>FPalBreedingItemEffect</c>），
/// 一般蛋糕（<c>Cake</c>）不在表中，遊戲傳入空效果；data/palworld/ 以全 0 列表示，兩者在各規則的結果相同：
/// 潛力值加成要求效果非空且 max ≥ 1（0x142D3B100）、被動覆寫要求 &gt; 0（0x142D39FF0）、突變加成與物種加成為 0、蛋數為 1。
/// <para>各欄位的讀取點：TalentBonus → 0x142D3B100；MutationRateBonusPercent × 0.01 → 0x142F47940 → 0x142CA77A0；
/// CombiRankBonus（夾在 0..10）→ 0x142D1ACF0；BreedCount → 0x142F47940；PassiveInheritCountOverride → 0x142D39FF0、0x142D1D620；
/// InheritAllActiveSkills 屬主動技能（0x142D3B950，D12 範圍外，不實作）。A（虛擬碼）。</para>
/// </summary>
public static class CakeRule
{
    /// <summary>
    /// 一次配種產下的蛋數（0x142F47940）：B＝max(BreedCount, 1)，效果為空時 B＝1；空格數小於 B 時回傳 0（進度停在滿格，等空位）。
    /// </summary>
    public static int EggsLaid(CakeEffect? cake, int freeSlots)
    {
        var breedCount = Math.Max(cake?.BreedCount ?? 1, 1);
        return freeSlots > 0 && breedCount <= freeSlots ? breedCount : 0;
    }

    public static CakeSummary Summarize(CakeEffect? cake) => new(
        TalentBonusMin: cake is { TalentBonusMax: >= 1 } ? cake.TalentBonusMin : 0,
        TalentBonusMax: cake is { TalentBonusMax: >= 1 } ? cake.TalentBonusMax : 0,
        MutationRateBonusPercent: cake?.MutationRateBonusPercent ?? 0f,
        CombiRankBonus: Math.Clamp(cake?.CombiRankBonus ?? 0, 0, Species.ChildSpeciesRule.MaxCombiRankBonus),
        EggsPerBreeding: Math.Max(cake?.BreedCount ?? 1, 1),
        PassiveInheritCountOverride: cake is { PassiveInheritCountOverride: > 0 } ? Math.Min(cake.PassiveInheritCountOverride, 4) : 0,
        InheritAllActiveSkills: cake?.InheritAllActiveSkills ?? false);
}
