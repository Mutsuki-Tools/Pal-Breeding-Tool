namespace PalworldExtractor.Cli.Extract;

public sealed record PassiveSkillEffect(
    string EffectType,
    double Value,
    string TargetType);

public sealed record PassiveSurgeryInfo(
    bool Supported,
    string Tier,
    int Cost,
    string? RequiredItemId);

public sealed record PassiveSkillRecord(
    string Id,
    // DT_PassiveSkill_Main 的列序（0 起算，含未輸出的列）。隨機新增被動的抽選池依此順序建立（工單 04，藍圖 Q15）。
    int InternalIndex,
    int Rank,
    int LotteryWeight,
    string? OverrideNameTextId,
    string? OverrideDescMsgId,
    string? OverrideSummaryTextId,
    IReadOnlyList<PassiveSkillEffect> Effects,
    IReadOnlyList<string> InvokeConditions,
    bool CanRandomRoll,
    bool IsRareExclusive,
    bool IsMutationExclusive,
    bool IsWorldTreeExclusive,
    bool IsLegendOrRaidExclusive,
    string SourceCategory,
    IReadOnlyList<string> InnatePalIds,
    PassiveSurgeryInfo Surgery);

public sealed record ActiveSkillEffect(
    string EffectType,
    int Value,
    int ValueEx);

public sealed record ActiveSkillRecord(
    string Id,
    string Element,
    string Category,
    int Power,
    int DisplayPower,
    double CoolTime,
    int MinRange,
    int MaxRange,
    bool CanInherit,
    bool IsExclusive,
    bool HasSkillFruit,
    string? SkillFruitItemId,
    bool IsEggOnlyMove,
    string Classification,
    IReadOnlyList<ActiveSkillEffect> Effects,
    IReadOnlyList<string> LearnedByPalIds);

public sealed record PalActiveSkillLearnEntry(
    string SkillId,
    int Level);

public sealed record ActiveSkillsDocument(
    IReadOnlyList<ActiveSkillRecord> Skills,
    IReadOnlyDictionary<string, IReadOnlyList<PalActiveSkillLearnEntry>> PalLearnsets);

public sealed record TechUnlockInfo(
    int Level,
    int Cost,
    bool IsAncientTech,
    string? RequireTowerBoss,
    string? RequireResearchId);

public sealed record PartnerSkillRecord(
    string Id,
    string PalId,
    string NameTextId,
    string DescTextId,
    string MountType,
    bool CanRide,
    bool IsGlider,
    string MovementType,
    bool IsHoverWater,
    bool RequiresSaddle,
    int? SaddleUnlockLevel,
    IReadOnlyList<string> RestrictionItemIds,
    string? ActiveSkillName,
    string? ActiveSkillWazaId,
    string? TriggerType,
    double? CoolDownTime,
    double? EffectTime,
    IReadOnlyList<double> MainValuesByRank,
    IReadOnlyList<string> EffectTypes,
    IReadOnlyList<string> Tags);

public sealed record ItemRecord(
    string Id,
    string TypeA,
    string TypeB,
    IReadOnlyList<string> Categories,
    int Rarity,
    int Rank,
    int Price,
    double Weight,
    int MaxStackCount,
    string? IconName,
    string? OverrideNameTextId,
    string? OverrideDescriptionTextId,
    string? WazaId,
    string? PassiveSkillId,
    string? WorkSuitability,
    bool IsConsumable,
    TechUnlockInfo? TechUnlock);
