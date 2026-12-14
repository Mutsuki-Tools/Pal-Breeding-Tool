using PalworldMechanics.Data;
using PalworldMechanics.Randomness;
using PalworldMechanics.Species;

namespace PalworldMechanics.Mutation;

/// <summary>
/// 突然變異（判定、子代物種、潛力值、階級）。被動見 <see cref="Inheritance.PassiveInheritanceRule.InheritMutation"/>，
/// 性別見 <see cref="Genders.ChildGenderRule"/>（突變蛋與一般蛋同一套規則）。
/// <para>證據：</para>
/// <list type="bullet">
/// <item>判定 <c>0x142CA77A0</c>：機率＝clamp(加成＋Combi_MutationRate(+0x1DD8), 0, 1.0)，(float)r × (1/32767) &lt; 機率。A（虛擬碼）。</item>
/// <item>產蛋迴圈 <c>0x142F47940</c>：迴圈內每顆蛋各呼叫一次判定，加成＝MutationRateBonusPercent × 0.01（0x146088794）。A（虛擬碼）。</item>
/// <item>子代 <c>0x142D1D620</c>：目標繁殖力、FindNearestCombiRank(排除特殊組合子代＝false)、頭目形態、潛力值、階級（+0x21 ← Combi_MutationInitialRank +0x1DF1）。A（虛擬碼）。</item>
/// </list>
/// <para>整顆突變蛋的亂數順序是：目標的索引 1 次 → 潛力值 3 次 → 主動技能（0x142D3B950，D12 不解讀）→ 被動 → 性別。
/// 主動技能抽的次數未解讀，所以原型不重現整顆蛋的亂數序列，各子規則各自注入亂數。</para>
/// </summary>
public sealed class MutationRule
{
    /// <summary>MutationRateBonusPercent 換成機率的係數（0x146088794，float 0.01）。</summary>
    public const float BonusPercentScale = 0.01f;

    private readonly BreedingSettings _settings;
    private readonly ChildSpeciesRule _species;
    private readonly IReadOnlyList<Pal> _pals;

    public MutationRule(PalworldDataset data)
    {
        _settings = data.Settings;
        _species = ChildSpeciesRule.From(data);
        _pals = data.Pals;
    }

    public int InitialRank => _settings.MutationInitialRank;

    public float Chance(float mutationRateBonusPercent)
    {
        var chance = mutationRateBonusPercent * BonusPercentScale + _settings.MutationRate;
        return chance < 0f ? 0f : Math.Min(chance, 1.0f);
    }

    public bool IsMutation(float mutationRateBonusPercent, IGameRandom random) =>
        RandomMath.Below(random, Chance(mutationRateBonusPercent));

    public int MutationOutcomeCount(float mutationRateBonusPercent) =>
        RandomMath.EnumerateSingleDraw(r => IsMutation(mutationRateBonusPercent, r)).GetValueOrDefault(true);

    /// <summary>突變的目標繁殖力（抽 1 次 rand）。</summary>
    public int Target(int combiRankA, int combiRankB, IGameRandom random)
    {
        var (baseTarget, spread) = TargetRange(combiRankA, combiRankB);
        var offset = RandomMath.Index(random, spread);
        return Math.Max(baseTarget + offset, 1);
    }

    /// <summary>目標值為 baseTarget ＋ 0..spread−1。</summary>
    public (int BaseTarget, int Spread) TargetRange(int combiRankA, int combiRankB)
    {
        var low = Math.Min(combiRankA, combiRankB);
        var diff = Math.Abs(combiRankA - combiRankB);
        var lowDoubled = (float)low + (float)low;
        var diffDoubled = (float)diff + (float)diff;
        var spread = Math.Max(RandomMath.RoundHalfShift(lowDoubled * _settings.MutationRandomCoefficient + 0.5f), 1);
        var rankPart = RandomMath.RoundHalfShift(lowDoubled * _settings.MutationRankCoefficient + 0.5f);
        var diffPart = RandomMath.RoundHalfShift(diffDoubled * _settings.MutationRankDiffPenalty + 0.5f);
        return (rankPart + diffPart + 1, spread);
    }

    /// <summary>目標值對應的物種（一般形態；遊戲接著換成頭目形態，見 <see cref="BossFormRule"/>）。</summary>
    public string SpeciesForTarget(int target) => _species.Nearest(target, excludeUniqueChildren: false);

    public string Species(string parentA, string parentB, IGameRandom random) =>
        SpeciesForTarget(Target(_species.GetPal(parentA).CombiRank, _species.GetPal(parentB).CombiRank, random));

    /// <summary>突變子代的潛力值：三次 rand，依序寫入攻擊、HP、防禦。</summary>
    public Talents RollTalents(IGameRandom random)
    {
        var min = _settings.MutationMinTalent;
        var width = 101 - min;
        var max = 100 - min;
        if (width < 1)
        {
            return new Talents(min, min, min);
        }

        int Roll()
        {
            var value = (int)((float)random.Next() * (float)width * RandomMath.InvRandMax);
            return min + Math.Min(value, max);
        }

        var attack = Roll();
        var hp = Roll();
        var defense = Roll();
        return new Talents(hp, attack, defense);
    }

    /// <summary>枚舉全部親代對與全部 rand 分支，能由突變得到的物種（一般形態 ID）。</summary>
    public IReadOnlySet<string> ReachableSpecies()
    {
        var targets = new HashSet<int>();
        for (var i = 0; i < _pals.Count; i++)
        {
            for (var j = i; j < _pals.Count; j++)
            {
                var (baseTarget, spread) = TargetRange(_pals[i].CombiRank, _pals[j].CombiRank);
                for (var k = 0; k < spread; k++)
                {
                    targets.Add(Math.Max(baseTarget + k, 1));
                }
            }
        }

        return targets.Select(SpeciesForTarget).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}
