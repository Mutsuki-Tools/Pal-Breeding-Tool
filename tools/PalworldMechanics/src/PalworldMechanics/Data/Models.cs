namespace PalworldMechanics.Data;

/// <summary>
/// 性別。數值與遊戲的 <c>EPalGenderType</c> 相同：子代性別函式 0x142D33950 回傳 0／1／2，
/// 雄性機率為 100 時回傳 1、為 0 時回傳 2（A（虛擬碼））。特殊配種組合的「任意」也是 <see cref="None"/>。
/// </summary>
public enum Gender
{
    None = 0,
    Male = 1,
    Female = 2,
}

/// <summary>
/// 原型用到的帕魯欄位（取自 <c>data/palworld/pals.json</c>）。
/// <see cref="InternalIndex"/> 保留 <c>DT_PalMonsterParameter</c> 的列序，決勝時「資料表順序在前者勝」靠它。
/// </summary>
public sealed record Pal(
    string Id,
    string Tribe,
    int InternalIndex,
    int CombiRank,
    int CombiDuplicatePriority,
    bool IgnoreCombi,
    int MaleProbabilityPercent);

/// <summary>特殊配種組合（<c>breeding.json</c> 的 <c>uniqueCombos</c>）。性別條件 <see cref="Gender.None"/> 表示任意。</summary>
public sealed record UniqueCombo(string ParentA, Gender GenderA, string ParentB, Gender GenderB, string Child);

/// <summary>
/// 蛋糕效果（<c>DA_BreedingItemEffectData</c> 的 <c>ItemEffectMap</c> 值，結構 <c>FPalBreedingItemEffect</c>）。
/// 成員偏移直讀自反射資料：TalentBonus +0x0（Min、Max）、MutationRateBonusPercent +0x8、CombiRankBonus +0xC、
/// BreedCount +0x10、PassiveInheritCountOverride +0x18（A）。
/// </summary>
public sealed record CakeEffect(
    string Id,
    int TalentBonusMin,
    int TalentBonusMax,
    float MutationRateBonusPercent,
    int CombiRankBonus,
    int BreedCount,
    bool InheritAllActiveSkills,
    int PassiveInheritCountOverride);

/// <summary>
/// 被動技能（<c>passives.json</c>）。<see cref="AddPal"/> 對應 <c>canRandomRoll</c>（列成員 +0x42），
/// <see cref="AddMutationPal"/> 對應 <c>isMutationExclusive</c>（+0x45）；Rank +0x8、LotteryWeight +0xC（A，反射資料）。
/// </summary>
public sealed record Passive(string Id, int InternalIndex, int Rank, int LotteryWeight, bool AddPal, bool AddMutationPal);

/// <summary><c>UPalGameSetting</c> 的配種常數（<c>breeding.json</c> 的 <c>rules</c> 與 <c>mutation</c>）。</summary>
public sealed record BreedingSettings(
    IReadOnlyList<float> TalentInheritWeights,
    IReadOnlyList<float> PassiveInheritWeights,
    IReadOnlyList<float> PassiveRandomAddWeights,
    float BossPalRate,
    float MutationRate,
    float MutationRankCoefficient,
    float MutationRankDiffPenalty,
    float MutationRandomCoefficient,
    int MutationMinTalent,
    int MutationInitialRank);

/// <summary>
/// 子代的三項潛力值。遊戲存檔有四欄：HP +0x80、近戰 +0x81、射擊 +0x82、防禦 +0x83；
/// 配種只抽三個值，近戰與射擊永遠寫入同一個值（0x142D3B100、0x142D1D620），這裡合為 <see cref="Attack"/>。
/// </summary>
public sealed record Talents(int Hp, int Attack, int Defense);
