using PalworldExtractor.Cli.Extract;

namespace PalworldExtractor.Cli.Breeding;

public enum BreedingGender
{
    Wildcard,
    Male,
    Female,
}

public sealed record BreedingPairResult(
    string Parent1Id,
    BreedingGender Parent1Gender,
    string Parent2Id,
    BreedingGender Parent2Gender,
    string ChildId);

public sealed class BreedingSolver
{
    private readonly Dictionary<string, PalRecord> _palsById;
    private readonly List<PalRecord> _breedablePals;
    private readonly List<PalRecord> _standardPool;
    private readonly Dictionary<(string, string), List<UniqueBreedingCombo>> _uniqueCombosByPair;

    public BreedingSolver(IReadOnlyList<PalRecord> pals, IReadOnlyList<UniqueBreedingCombo> uniqueCombos)
    {
        ArgumentNullException.ThrowIfNull(pals);
        ArgumentNullException.ThrowIfNull(uniqueCombos);

        _palsById = new Dictionary<string, PalRecord>(StringComparer.OrdinalIgnoreCase);
        foreach (var pal in pals)
        {
            _palsById[pal.Id] = pal;
        }

        _breedablePals = pals
            .Where(p => p.IsBreedable)
            .OrderBy(p => p.Id, StringComparer.Ordinal)
            .ToList();

        var uniqueOnlyChildren = uniqueCombos
            .Select(c => c.Child)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        _standardPool = pals
            .Where(p => p.IsBreedable && !p.IgnoreCombi && !uniqueOnlyChildren.Contains(p.Id))
            .OrderBy(p => p.CombiRank)
            .ThenByDescending(p => p.CombiDuplicatePriority)
            .ThenBy(p => p.InternalIndex)
            .ToList();

        _uniqueCombosByPair = new Dictionary<(string, string), List<UniqueBreedingCombo>>();
        foreach (var combo in uniqueCombos)
        {
            var key = CanonicalPairKey(combo.ParentA, combo.ParentB);
            if (!_uniqueCombosByPair.TryGetValue(key, out var list))
            {
                list = [];
                _uniqueCombosByPair[key] = list;
            }

            list.Add(combo);
        }
    }

    public PalRecord CalculateOffspring(
        string parentAId,
        BreedingGender genderA,
        string parentBId,
        BreedingGender genderB,
        int combiRankBonus = 0)
    {
        if (!_palsById.TryGetValue(parentAId, out var parentA))
        {
            throw new KeyNotFoundException($"找不到親代帕魯：{parentAId}");
        }

        if (!_palsById.TryGetValue(parentBId, out var parentB))
        {
            throw new KeyNotFoundException($"找不到親代帕魯：{parentBId}");
        }

        // 1. Unique combinations take highest priority (including optional gender conditions).
        if (TryMatchUniqueCombo(parentA.Id, genderA, parentB.Id, genderB, out var uniqueChildId))
        {
            if (!_palsById.TryGetValue(uniqueChildId, out var uniqueChild))
            {
                throw new InvalidOperationException($"特殊配種組合指向不存在的子代帕魯：{uniqueChildId}");
            }

            return uniqueChild;
        }

        // 2. Same-species breeding produces the same species.
        if (string.Equals(parentA.Id, parentB.Id, StringComparison.OrdinalIgnoreCase))
        {
            return parentA;
        }

        // 3. Standard midpoint formula: floor((A + B + 1) / 2) + optional item rank bonus.
        if (_standardPool.Count == 0)
        {
            throw new InvalidOperationException("一般配種候選池為空，無法計算子代。");
        }

        var targetRank = (parentA.CombiRank + parentB.CombiRank + 1) / 2 + combiRankBonus;

        // 4. Nearest distance -> highest CombiDuplicatePriority -> lowest InternalIndex.
        PalRecord best = _standardPool[0];
        var bestDist = Math.Abs(best.CombiRank - targetRank);

        for (var i = 1; i < _standardPool.Count; i++)
        {
            var candidate = _standardPool[i];
            var dist = Math.Abs(candidate.CombiRank - targetRank);
            if (dist < bestDist)
            {
                best = candidate;
                bestDist = dist;
            }
            else if (dist == bestDist)
            {
                if (candidate.CombiDuplicatePriority > best.CombiDuplicatePriority ||
                    (candidate.CombiDuplicatePriority == best.CombiDuplicatePriority &&
                     candidate.InternalIndex < best.InternalIndex))
                {
                    best = candidate;
                }
            }
        }

        return best;
    }

    public IReadOnlyList<BreedingPairResult> GenerateAllPairs()
    {
        var results = new List<BreedingPairResult>(_breedablePals.Count * (_breedablePals.Count + 1) / 2 + 4);

        for (var i = 0; i < _breedablePals.Count; i++)
        {
            var p1 = _breedablePals[i];
            for (var j = i; j < _breedablePals.Count; j++)
            {
                var p2 = _breedablePals[j];
                if (i == j)
                {
                    var selfChild = CalculateOffspring(p1.Id, BreedingGender.Male, p2.Id, BreedingGender.Female);
                    results.Add(new BreedingPairResult(p1.Id, BreedingGender.Wildcard, p2.Id, BreedingGender.Wildcard, selfChild.Id));
                    continue;
                }

                var childMaleFemale = CalculateOffspring(p1.Id, BreedingGender.Male, p2.Id, BreedingGender.Female);
                var childFemaleMale = CalculateOffspring(p1.Id, BreedingGender.Female, p2.Id, BreedingGender.Male);

                if (string.Equals(childMaleFemale.Id, childFemaleMale.Id, StringComparison.OrdinalIgnoreCase))
                {
                    results.Add(new BreedingPairResult(p1.Id, BreedingGender.Wildcard, p2.Id, BreedingGender.Wildcard, childMaleFemale.Id));
                }
                else
                {
                    results.Add(new BreedingPairResult(p1.Id, BreedingGender.Male, p2.Id, BreedingGender.Female, childMaleFemale.Id));
                    results.Add(new BreedingPairResult(p1.Id, BreedingGender.Female, p2.Id, BreedingGender.Male, childFemaleMale.Id));
                }
            }
        }

        return results;
    }

    private bool TryMatchUniqueCombo(
        string parentAId,
        BreedingGender genderA,
        string parentBId,
        BreedingGender genderB,
        out string childId)
    {
        childId = string.Empty;
        var key = CanonicalPairKey(parentAId, parentBId);
        if (!_uniqueCombosByPair.TryGetValue(key, out var candidates))
        {
            return false;
        }

        foreach (var combo in candidates)
        {
            if (MatchesDirected(parentAId, genderA, parentBId, genderB, combo) ||
                MatchesDirected(parentBId, genderB, parentAId, genderA, combo))
            {
                childId = combo.Child;
                return true;
            }
        }

        return false;
    }

    private static bool MatchesDirected(
        string firstId,
        BreedingGender firstGender,
        string secondId,
        BreedingGender secondGender,
        UniqueBreedingCombo combo) =>
        string.Equals(firstId, combo.ParentA, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(secondId, combo.ParentB, StringComparison.OrdinalIgnoreCase) &&
        GenderMatches(firstGender, combo.ParentGenderA) &&
        GenderMatches(secondGender, combo.ParentGenderB);

    private static bool GenderMatches(BreedingGender actual, string required)
    {
        if (string.IsNullOrWhiteSpace(required) ||
            required.Equals("any", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (required.Equals("male", StringComparison.OrdinalIgnoreCase))
        {
            return actual == BreedingGender.Male;
        }

        if (required.Equals("female", StringComparison.OrdinalIgnoreCase))
        {
            return actual == BreedingGender.Female;
        }

        return false;
    }

    private static (string, string) CanonicalPairKey(string a, string b)
    {
        var ua = a.ToUpperInvariant();
        var ub = b.ToUpperInvariant();
        return string.CompareOrdinal(ua, ub) <= 0 ? (ua, ub) : (ub, ua);
    }
}
