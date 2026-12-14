using PalworldMechanics.Data;
using PalworldMechanics.Randomness;

namespace PalworldMechanics.Inheritance;

/// <summary>
/// 被動技能遺傳（一般蛋與突變蛋）與隨機追加。
/// <para>證據（A，虛擬碼）：</para>
/// <list type="bullet">
/// <item>一般蛋 <c>0x142D39FF0</c>：遺傳數權重 Combi_PassiveInheritNum（+0x1D48）、追加數權重 Combi_PassiveRandomAddNum（+0x1D58）；
/// 蛋糕 PassiveInheritCountOverride（+0x18）&gt; 0 時改走覆寫路徑。</item>
/// <item>突變蛋 <c>0x142D1D620</c>：突變專屬被動 <c>0x142FFA8E0</c>、彩虹被動 <c>0x142FFA920</c>、追加 <c>0x142FFAB10</c>。</item>
/// <item>隨機追加 <c>0x142FFAB10</c>：r＝rand() % T；走訪時未選中扣的是原始權重陣列的同索引值，
/// 移除項目後索引錯位（Q15）；走完沒選中則該次嘗試落空。</item>
/// <item>單次抽選 <c>0x142FFA9B0</c>：T＝總權重扣排除項，r＝rand() % T，依列序跳過排除項走訪（無錯位）。</item>
/// <item>池 <c>0x142FFD7D0</c>：依 DT_PassiveSkill_Main 列序建立；一般池＝AddPal（+0x400 權重、+0x3F8 總和），
/// 彩虹池＝AddPal 且 Rank ≥ 4（+0x430、+0x428），突變池＝AddMutationPal（+0x460、+0x458）。</item>
/// </list>
/// <para>突變蛋在抽被動前還呼叫了主動技能 <c>0x142D3B950</c> 與 <c>0x142D11260</c>，兩者是否消耗 rand 未解讀（D12 範圍外）。</para>
/// </summary>
public sealed class PassiveInheritanceRule
{
    public const int MaxPassives = 4;

    private readonly BreedingSettings _settings;
    private readonly IReadOnlyList<(string Id, int Weight)> _addPool;
    private readonly IReadOnlyList<(string Id, int Weight)> _rainbowPool;
    private readonly IReadOnlyList<(string Id, int Weight)> _mutationPool;

    public PassiveInheritanceRule(PalworldDataset data)
    {
        _settings = data.Settings;
        var ordered = data.Passives.OrderBy(p => p.InternalIndex).ToList();
        _addPool = ordered.Where(p => p.AddPal).Select(p => (p.Id, p.LotteryWeight)).ToList();
        _rainbowPool = ordered.Where(p => p.AddPal && p.Rank >= 4).Select(p => (p.Id, p.LotteryWeight)).ToList();
        _mutationPool = ordered.Where(p => p.AddMutationPal).Select(p => (p.Id, p.LotteryWeight)).ToList();
    }

    /// <summary>無覆寫蛋糕時的遺傳數 k（1..4）。</summary>
    public static int InheritCount(BreedingSettings settings, IGameRandom random) =>
        RandomMath.WeightedIndex(random, settings.PassiveInheritWeights) + 1;

    /// <summary>一般蛋（0x142D39FF0）。</summary>
    public IReadOnlyList<string> Inherit(IReadOnlyList<string> parentA, IReadOnlyList<string> parentB, CakeEffect? cake, IGameRandom random)
    {
        var union = Union(parentA, parentB);
        var result = new List<string>();

        if (cake is not null && cake.PassiveInheritCountOverride > 0)
        {
            var target = Math.Min(cake.PassiveInheritCountOverride, MaxPassives);
            TakeFrom(union, target, result, random);
            if (result.Count < target)
            {
                result.AddRange(RandomAdd(result, target - result.Count, random));
            }

            return result;
        }

        var count = InheritCount(_settings, random);
        if (count >= 1)
        {
            TakeFrom(union, count, result, random);
            if (result.Count >= MaxPassives)
            {
                return result;
            }
        }

        var addGroup = RandomMath.WeightedIndex(random, _settings.PassiveRandomAddWeights);
        if (addGroup >= 0)
        {
            var attempts = Math.Min(addGroup, MaxPassives - result.Count);
            if (attempts > 0)
            {
                result.AddRange(RandomAdd(result, attempts, random));
            }
        }

        return result;
    }

    /// <summary>突變蛋（0x142D1D620 的被動段）。</summary>
    public IReadOnlyList<string> InheritMutation(IReadOnlyList<string> parentA, IReadOnlyList<string> parentB, CakeEffect? cake, IGameRandom random)
    {
        if (cake is not null && cake.PassiveInheritCountOverride > 0)
        {
            var inherited = Inherit(parentA, parentB, cake, random).ToList();
            var rainbow = PickRainbow(inherited, random);
            var excluded = new List<string>(inherited);
            if (rainbow is not null && !excluded.Contains(rainbow, StringComparer.Ordinal))
            {
                excluded.Add(rainbow);
            }

            var mutation = PickMutation(excluded, random);
            if (rainbow is not null)
            {
                inherited.Insert(0, rainbow);
            }

            if (mutation is not null)
            {
                inherited.Insert(0, mutation);
            }

            return inherited.Take(MaxPassives).ToList();
        }

        var result = new List<string>();
        var picked = PickMutation([], random);
        var rainbowPick = PickRainbow([], random);
        if (picked is not null)
        {
            result.Add(picked);
        }

        if (rainbowPick is not null && !result.Contains(rainbowPick, StringComparer.Ordinal))
        {
            result.Add(rainbowPick);
        }

        var room = MaxPassives - result.Count;
        if (room > 0)
        {
            var union = Union(parentA, parentB);
            union.RemoveAll(id => result.Contains(id, StringComparer.Ordinal));
            TakeFrom(union, room, result, random);
        }

        if (MaxPassives - result.Count >= 1)
        {
            result.AddRange(RandomAdd(result, MaxPassives - result.Count, random));
        }

        return result;
    }

    /// <summary>隨機追加 <paramref name="attempts"/> 次（0x142FFAB10），含 Q15 的索引錯位與落空。</summary>
    public IReadOnlyList<string> RandomAdd(IReadOnlyList<string> existing, int attempts, IGameRandom random)
    {
        var ids = _addPool.Select(p => p.Id).ToList();
        var originalWeights = _addPool.Select(p => p.Weight).ToArray();
        var weights = originalWeights.ToList();
        var total = originalWeights.Sum();

        foreach (var id in existing)
        {
            var index = ids.IndexOf(id);
            if (index >= 0)
            {
                total -= weights[index];
                ids.RemoveAt(index);
                weights.RemoveAt(index);
            }
        }

        var added = new List<string>();
        for (var attempt = 0; attempt < attempts; attempt++)
        {
            if (ids.Count <= 0)
            {
                break;
            }

            var r = random.Next() % total;
            for (var j = 0; j < weights.Count; j++)
            {
                if (r < weights[j])
                {
                    if (!added.Contains(ids[j], StringComparer.Ordinal))
                    {
                        added.Add(ids[j]);
                    }

                    total -= weights[j];
                    ids.RemoveAt(j);
                    weights.RemoveAt(j);
                    break;
                }

                r -= originalWeights[j];
            }
        }

        return added;
    }

    public string? PickRainbow(IReadOnlyList<string> excluded, IGameRandom random) => PickOne(_rainbowPool, excluded, random);

    public string? PickMutation(IReadOnlyList<string> excluded, IGameRandom random) => PickOne(_mutationPool, excluded, random);

    private static string? PickOne(IReadOnlyList<(string Id, int Weight)> pool, IReadOnlyList<string> excluded, IGameRandom random)
    {
        if (pool.Count == 0)
        {
            return null;
        }

        bool IsExcluded(string id) => excluded.Contains(id, StringComparer.Ordinal);
        var total = pool.Sum(p => p.Weight) - pool.Where(p => IsExcluded(p.Id)).Sum(p => p.Weight);
        if (total < 1)
        {
            return null;
        }

        var r = random.Next() % total;
        foreach (var (id, weight) in pool)
        {
            if (IsExcluded(id))
            {
                continue;
            }

            if (r < weight)
            {
                return id;
            }

            r -= weight;
        }

        return null;
    }

    private static List<string> Union(IReadOnlyList<string> parentA, IReadOnlyList<string> parentB)
    {
        var union = new List<string>();
        foreach (var id in parentA.Concat(parentB))
        {
            if (!union.Contains(id, StringComparer.Ordinal))
            {
                union.Add(id);
            }
        }

        return union;
    }

    /// <summary>每次 Index(剩餘數) 取出一項，直到取滿 <paramref name="count"/> 項或取完。</summary>
    private static void TakeFrom(List<string> remaining, int count, List<string> result, IGameRandom random)
    {
        for (var taken = 0; taken < count && remaining.Count > 0; taken++)
        {
            var index = RandomMath.Index(random, remaining.Count);
            if (!result.Contains(remaining[index], StringComparer.Ordinal))
            {
                result.Add(remaining[index]);
            }

            remaining.RemoveAt(index);
        }
    }
}
