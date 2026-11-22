namespace PalworldExtractor.Cli.Extract;

public sealed record StatFormulaConstants(
    int CharacterMaxLevel,
    int CharacterMaxRank,
    double AwakeningStatusMultiply,
    double ConstPlusHp,
    double ConstPlusAttack,
    double LevelMultiplyHp,
    double LevelMultiplyAttack,
    double LevelMultiplyDefense,
    double TribeMultiplyCraftSpeed,
    double CondensationPerStarAdd);

public sealed record FriendshipAutoIncrementSettings(
    int IntervalMinutes,
    int ActiveOtomoPoints,
    int OtomoPoints,
    int WorkerPoints,
    int RequireSanity,
    int PettingPoints,
    int MinPoints,
    IReadOnlyDictionary<string, double> WorkHardRateByMode);

public sealed record PalSoulUpgradeRank(
    int Rank,
    string RequiredItemId,
    int RequiredItemNum,
    int ResetRequiredMoney);

public sealed record FriendshipRankThreshold(
    int Rank,
    int RequiredPoint);

public sealed record AwakeningItemMapping(
    string ItemId,
    string Element);

public sealed record TalentUpFruitMapping(
    string ItemId,
    string TalentType,
    int AddValue);

public sealed record PalExpCurveEntry(
    int Level,
    long PalNextExp,
    long PalTotalExp,
    long DropExp);

public sealed record LabResearchMaterial(
    string ItemId,
    int Count);

public sealed record LabResearchRecord(
    string Id,
    string TextId,
    string CategoryWorkSuitability,
    string SubType,
    int RequiredWorkAmount,
    string? RequiredResearchId,
    string EffectType,
    double EffectValue,
    string? EffectWorkSuitability,
    string? EffectItemType,
    string? EffectDescriptionTextIdOverride,
    bool IsEssential,
    IReadOnlyList<LabResearchMaterial> Materials);

public sealed record ProgressionDocument(
    StatFormulaConstants StatFormulas,
    IReadOnlyDictionary<string, IReadOnlyList<int>> WorkSuitabilityCraftSpeeds,
    IReadOnlyList<double> TransportItemAbsorbRangeByRank,
    IReadOnlyDictionary<string, int> CaptureSphereLevelMap,
    FriendshipAutoIncrementSettings FriendshipSettings,
    IReadOnlyList<PalSoulUpgradeRank> PalSoulUpgrades,
    IReadOnlyList<FriendshipRankThreshold> FriendshipRanks,
    IReadOnlyList<AwakeningItemMapping> AwakeningItems,
    IReadOnlyList<TalentUpFruitMapping> TalentUpFruits,
    IReadOnlyList<PalExpCurveEntry> ExpCurve,
    IReadOnlyList<LabResearchRecord> LabResearch);
