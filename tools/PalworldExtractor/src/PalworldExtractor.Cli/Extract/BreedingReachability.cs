namespace PalworldExtractor.Cli.Extract;

/// <summary>
/// 哪些物種實際配得出來（藍圖 §4.3-2 的取得管道修正）。
/// 程序依研究 R3（palworld-mech-species-mutation.md §3.1.1、§3.3.2，PalCalc 對 1.0.5.102999 Windows 執行檔的反組譯，
/// 證據 A/D）：枚舉全部可收錄物種的無序親代對，算出所有可能的目標繁殖力，再取各目標的最近物種。
/// 這裡只用來標記取得管道；虛擬碼版的子代物種與突變規則在 <c>tools/PalworldMechanics</c>（工單 04）；本檔是否改用該規則留給工單 05。
/// </summary>
internal static class BreedingReachability
{
    public sealed record Result(IReadOnlySet<string> Standard, IReadOnlySet<string> Mutation);

    public static Result Compute(
        IReadOnlyList<PalBreedingCapability> pals,
        IReadOnlyList<UniqueBreedingCombo> uniqueCombos,
        MutationRules mutation)
    {
        // 依 DT_PalMonsterParameter 序列化順序走訪（InternalIndex 保留相對順序）
        var ordered = pals.OrderBy(p => p.InternalIndex).ToList();
        var standardPool = ordered.Where(p => p.IsStandardBreedable).ToList();
        var mutationPool = ordered.Where(p => p.IsBreedable && !p.IgnoreCombi).ToList();

        // 兩側性別條件都是「任意」的特殊組合，該親代對永遠不走繁殖力公式。
        var alwaysUniquePairs = uniqueCombos
            .Where(c => IsAnyGender(c.ParentGenderA) && IsAnyGender(c.ParentGenderB))
            .Select(c => PairKey(c.ParentA, c.ParentB))
            .ToHashSet();

        var standardTargets = new HashSet<int>();
        var mutationTargets = new HashSet<int>();
        var rankCoefficient = (float)mutation.RankCoefficient;
        var rankDiffPenalty = (float)mutation.RankDiffPenalty;
        var randomCoefficient = (float)mutation.RandomCoefficient;

        for (var i = 0; i < ordered.Count; i++)
        {
            for (var j = i; j < ordered.Count; j++)
            {
                var a = ordered[i];
                var b = ordered[j];

                if (!alwaysUniquePairs.Contains(PairKey(a.Id, b.Id)))
                {
                    // 一般配種：繁殖力平均無條件進位（蛋糕的 CombiRankBonus 目前全為 0）
                    standardTargets.Add((a.CombiRank + b.CombiRank + 1) / 2);
                }

                // 突然變異：會跳過特殊組合，所有親代對都適用
                var low = Math.Min(a.CombiRank, b.CombiRank);
                var diff = Math.Abs(a.CombiRank - b.CombiRank);
                var spread = Math.Max(RoundToInt(low * randomCoefficient), 1);
                var baseTarget = RoundToInt(low * rankCoefficient) + RoundToInt(diff * rankDiffPenalty) + 1;
                for (var offset = 0; offset < spread; offset++)
                {
                    mutationTargets.Add(Math.Max(baseTarget + offset, 1));
                }
            }
        }

        return new Result(
            Standard: Winners(standardTargets, standardPool),
            Mutation: Winners(mutationTargets, mutationPool));
    }

    /// <summary>UE 的 FMath::RoundToInt（float）：CVTSS2SI(x + x + 0.5) &gt;&gt; 1，CVTSS2SI 採銀行家捨入。</summary>
    internal static int RoundToInt(float value)
    {
        var doubled = value + value + 0.5f;
        return (int)MathF.Round(doubled, MidpointRounding.ToEven) >> 1;
    }

    private static HashSet<string> Winners(IEnumerable<int> targets, IReadOnlyList<PalBreedingCapability> pool)
    {
        var winners = new HashSet<string>(StringComparer.Ordinal);
        if (pool.Count == 0)
        {
            return winners;
        }

        foreach (var target in targets)
        {
            winners.Add(Nearest(target, pool).Id);
        }

        return winners;
    }

    /// <summary>距離最小；同距離取 CombiDuplicatePriority 大者；再相同時保留先出現者。</summary>
    private static PalBreedingCapability Nearest(int target, IReadOnlyList<PalBreedingCapability> pool)
    {
        var best = pool[0];
        var bestDistance = Math.Abs(best.CombiRank - target);
        for (var i = 1; i < pool.Count; i++)
        {
            var candidate = pool[i];
            var distance = Math.Abs(candidate.CombiRank - target);
            if (distance < bestDistance ||
                (distance == bestDistance && candidate.CombiDuplicatePriority > best.CombiDuplicatePriority))
            {
                best = candidate;
                bestDistance = distance;
            }
        }

        return best;
    }

    private static bool IsAnyGender(string gender) =>
        string.IsNullOrWhiteSpace(gender) || gender.Equals("any", StringComparison.OrdinalIgnoreCase);

    private static (string, string) PairKey(string a, string b) =>
        string.CompareOrdinal(a, b) <= 0 ? (a, b) : (b, a);
}
