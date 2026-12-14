using System.Text.Json;

namespace PalworldMechanics.Data;

/// <summary>原型只讀 <c>data/palworld/</c> 的解讀後資料，不解析遊戲檔案。</summary>
public sealed class PalworldDataset
{
    public required IReadOnlyList<Pal> Pals { get; init; }

    public required IReadOnlyList<UniqueCombo> UniqueCombos { get; init; }

    /// <summary>依蛋糕道具 ID 索引；<c>Cake</c>（一般蛋糕）不在遊戲的 ItemEffectMap 中，見 <see cref="Cakes.CakeEffects"/>。</summary>
    public required IReadOnlyDictionary<string, CakeEffect> Cakes { get; init; }

    public required IReadOnlyList<Passive> Passives { get; init; }

    public required BreedingSettings Settings { get; init; }

    public Pal GetPal(string id) =>
        Pals.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase))
        ?? throw new KeyNotFoundException($"找不到帕魯：{id}");

    public static PalworldDataset Load(string dataDirectory)
    {
        using var pals = Open(dataDirectory, "pals.json");
        using var breeding = Open(dataDirectory, "breeding.json");
        using var passives = Open(dataDirectory, "passives.json");

        var palList = pals.RootElement.EnumerateArray()
            .Select(p => new Pal(
                Id: p.GetProperty("id").GetString()!,
                Tribe: p.GetProperty("tribe").GetString()!,
                InternalIndex: p.GetProperty("internalIndex").GetInt32(),
                CombiRank: p.GetProperty("combiRank").GetInt32(),
                CombiDuplicatePriority: p.GetProperty("combiDuplicatePriority").GetInt32(),
                IgnoreCombi: p.GetProperty("ignoreCombi").GetBoolean(),
                // 遊戲欄位 MaleProbability 是整數百分比（+0xFC，int32）；pals.json 存成 0..1 的小數
                MaleProbabilityPercent: (int)Math.Round(p.GetProperty("maleProbability").GetDouble() * 100, MidpointRounding.AwayFromZero)))
            .ToList();

        var root = breeding.RootElement;
        var combos = root.GetProperty("uniqueCombos").EnumerateArray()
            .Select(c => new UniqueCombo(
                ParentA: c.GetProperty("parentA").GetString()!,
                GenderA: ParseGender(c.GetProperty("parentGenderA").GetString()),
                ParentB: c.GetProperty("parentB").GetString()!,
                GenderB: ParseGender(c.GetProperty("parentGenderB").GetString()),
                Child: c.GetProperty("child").GetString()!))
            .ToList();

        var cakes = root.GetProperty("cakes").EnumerateArray()
            .Select(c => new CakeEffect(
                Id: c.GetProperty("id").GetString()!,
                TalentBonusMin: c.GetProperty("talentBonusMin").GetInt32(),
                TalentBonusMax: c.GetProperty("talentBonusMax").GetInt32(),
                MutationRateBonusPercent: c.GetProperty("mutationRateBonusPercent").GetSingle(),
                CombiRankBonus: c.GetProperty("combiRankBonus").GetInt32(),
                BreedCount: c.GetProperty("breedCount").GetInt32(),
                InheritAllActiveSkills: c.GetProperty("inheritAllActiveSkills").GetBoolean(),
                PassiveInheritCountOverride: c.GetProperty("passiveInheritCountOverride").GetInt32()))
            .ToDictionary(c => c.Id, StringComparer.OrdinalIgnoreCase);

        var rules = root.GetProperty("rules");
        var mutation = root.GetProperty("mutation");
        var settings = new BreedingSettings(
            TalentInheritWeights: Floats(rules.GetProperty("talentInheritWeights")),
            PassiveInheritWeights: Floats(rules.GetProperty("passiveInheritWeights")),
            PassiveRandomAddWeights: Floats(rules.GetProperty("passiveRandomAddWeights")),
            BossPalRate: rules.GetProperty("bossPalRate").GetSingle(),
            MutationRate: mutation.GetProperty("baseRate").GetSingle(),
            MutationRankCoefficient: mutation.GetProperty("rankCoefficient").GetSingle(),
            MutationRankDiffPenalty: mutation.GetProperty("rankDiffPenalty").GetSingle(),
            MutationRandomCoefficient: mutation.GetProperty("randomCoefficient").GetSingle(),
            MutationMinTalent: mutation.GetProperty("minTalent").GetInt32(),
            MutationInitialRank: mutation.GetProperty("initialRank").GetInt32());

        var passiveList = passives.RootElement.EnumerateArray()
            .Select(p => new Passive(
                Id: p.GetProperty("id").GetString()!,
                InternalIndex: p.GetProperty("internalIndex").GetInt32(),
                Rank: p.GetProperty("rank").GetInt32(),
                LotteryWeight: p.GetProperty("lotteryWeight").GetInt32(),
                AddPal: p.GetProperty("canRandomRoll").GetBoolean(),
                AddMutationPal: p.GetProperty("isMutationExclusive").GetBoolean()))
            .ToList();

        return new PalworldDataset
        {
            Pals = palList,
            UniqueCombos = combos,
            Cakes = cakes,
            Passives = passiveList,
            Settings = settings,
        };
    }

    private static JsonDocument Open(string dataDirectory, string fileName)
    {
        var path = Path.Combine(dataDirectory, fileName);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"找不到資料檔：{path}", path);
        }

        return JsonDocument.Parse(File.ReadAllBytes(path));
    }

    private static Gender ParseGender(string? raw) => raw?.ToLowerInvariant() switch
    {
        "male" => Gender.Male,
        "female" => Gender.Female,
        null or "" or "any" or "none" => Gender.None,
        _ => throw new InvalidDataException($"無法辨識的性別條件：{raw}"),
    };

    private static IReadOnlyList<float> Floats(JsonElement array) =>
        array.EnumerateArray().Select(e => e.GetSingle()).ToList();
}
