using PalworldMechanics.Data;
using PalworldMechanics.Randomness;

namespace PalworldMechanics.Species;

/// <summary>
/// 子代物種（一般配種，非突變）。
/// <para>證據：</para>
/// <list type="bullet">
/// <item><c>UPalCombiMonsterParameter::FindChildCharacterID</c>（0x142D1ACF0）：先比對特殊配種組合，沒有命中才走繁殖力公式。A（虛擬碼）。</item>
/// <item><c>UPalDatabaseCharacterParameter::FindNearestCombiRank</c>（0x142D1BB40）：最接近繁殖力與決勝順序。A（虛擬碼）。</item>
/// <item>候選排除：列成員 IsBoss +0xCC、IgnoreCombi +0x108（反射資料的 SetBit 函式直讀）；
/// 一般配種另排除特殊組合子代（0x142D15A30，以 <c>ContainChildCharacterID_InUniqueTable</c> 字串相鄰定位，B）。</item>
/// <item>特殊組合依親代 <c>Tribe</c>（列成員 +0x2A，取值函式 0x142E2AA10）比對，親代性別取自個體 +0x3E0（0x142E25F70）。A（虛擬碼）。</item>
/// </list>
/// <para>資料前提：<c>pals.json</c> 只有可收錄的 299 種、沒有頭目列，所以 IsBoss 已天然排除。遊戲的候選池另有
/// <c>Quest_Farmer03_SheepBall</c>、<c>Quest_Farmer03_PinkCat</c> 兩列，繁殖力與優先序都和原種相同、列序在後，
/// 決勝必敗，不影響結果（以 .cache 的 <c>DT_PalMonsterParameter</c> 核對過，工單 04 紀錄）。</para>
/// </summary>
public sealed class ChildSpeciesRule
{
    /// <summary>候選池為空時的預設子代（0x1471E36E0 的字串）。A（虛擬碼）。</summary>
    public const string FallbackChildId = "SheepBall";

    /// <summary>蛋糕 CombiRankBonus 的上限（0x142D1ACF0 讀 +0xC 後限制在 0..10）。A（虛擬碼）。</summary>
    public const int MaxCombiRankBonus = 10;

    private readonly Dictionary<string, Pal> _palsById;
    private readonly IReadOnlyList<Pal> _tableOrder;
    private readonly HashSet<string> _uniqueChildren;
    private readonly IReadOnlyList<(string TribeA, Gender GenderA, string TribeB, Gender GenderB, string Child)> _combos;

    public ChildSpeciesRule(IReadOnlyList<Pal> pals, IReadOnlyList<UniqueCombo> uniqueCombos)
    {
        _palsById = pals.ToDictionary(p => p.Id, StringComparer.OrdinalIgnoreCase);
        _tableOrder = pals.OrderBy(p => p.InternalIndex).ToList();
        _uniqueChildren = uniqueCombos.Select(c => c.Child).ToHashSet(StringComparer.OrdinalIgnoreCase);
        _combos = uniqueCombos
            .Select(c => (TribeOf(c.ParentA), c.GenderA, TribeOf(c.ParentB), c.GenderB, c.Child))
            .ToList();
    }

    public static ChildSpeciesRule From(PalworldDataset data) => new(data.Pals, data.UniqueCombos);

    /// <summary>
    /// 一般配種的目標繁殖力：<c>clamp(bonus, 0, 10) − (CVTSS2SI(−0.5 − (A+B)) &gt;&gt; 1)</c>，等同 ⌈(A+B)/2⌉ 再加蛋糕加成。
    /// 常數 −0.5 直讀自 0x1460A7950。A（虛擬碼）。
    /// </summary>
    public static int StandardTarget(int combiRankA, int combiRankB, int combiRankBonus = 0)
    {
        var bonus = Math.Clamp(combiRankBonus, 0, MaxCombiRankBonus);
        var rounded = RandomMath.Cvtss2si(-0.5f - (float)(combiRankA + combiRankB));
        return bonus - (rounded >> 1);
    }

    /// <summary>
    /// 一般配種的子代物種。親代以角色 ID 指定（可為外觀變體，例如 <c>PlantSlime_Flower</c>）；性別用於特殊組合的性別條件。
    /// </summary>
    public string FindChild(string parentA, Gender genderA, string parentB, Gender genderB, int combiRankBonus = 0)
    {
        var a = GetPal(parentA);
        var b = GetPal(parentB);
        var unique = MatchUniqueCombo(a.Tribe, genderA, b.Tribe, genderB);
        if (unique is not null)
        {
            return unique;
        }

        return Nearest(StandardTarget(a.CombiRank, b.CombiRank, combiRankBonus), excludeUniqueChildren: true);
    }

    /// <summary>
    /// 特殊配種組合比對（0x142D1ACF0 前半）：
    /// 收集親代 Tribe 對（任一方向）相符的列；逐列檢查「組合 A 側的 Tribe 等於第 1 親代就用第 1 親代的性別，否則用第 2 親代的性別」，
    /// B 側同理；兩側性別條件都是「任意」或相符就回傳該列子代。
    /// 都不符時，若有兩側皆「任意」的列就回傳最後一個這樣的列（這種列在逐列檢查時必定先命中，實際上不會走到）。
    /// 遊戲依 <c>DT_PalCombiUnique</c> 列序走訪；<c>breeding.json</c> 已排序，但目前資料沒有「相同 Tribe 對、性別條件重疊、子代不同」的列，
    /// 所以順序不影響結果（見測試 <c>UniqueCombos_HaveNoConflictingRows</c>）。
    /// </summary>
    public string? MatchUniqueCombo(string tribeA, Gender genderA, string tribeB, Gender genderB)
    {
        string? anyGenderFallback = null;
        foreach (var combo in _combos)
        {
            var forward = Same(combo.TribeA, tribeA) && Same(combo.TribeB, tribeB);
            var backward = Same(combo.TribeA, tribeB) && Same(combo.TribeB, tribeA);
            if (!forward && !backward)
            {
                continue;
            }

            if (combo.GenderA == Gender.None && combo.GenderB == Gender.None)
            {
                anyGenderFallback = combo.Child;
            }

            var sideA = SideMatches(combo.TribeA, combo.GenderA, tribeA, genderA, tribeB, genderB);
            var sideB = SideMatches(combo.TribeB, combo.GenderB, tribeA, genderA, tribeB, genderB);
            if (sideA && sideB)
            {
                return combo.Child;
            }
        }

        return anyGenderFallback;
    }

    /// <summary>
    /// 取繁殖力最接近 <paramref name="target"/> 的物種（0x142D1BB40）：
    /// 依資料表列序走訪，跳過 IgnoreCombi（以及 <paramref name="excludeUniqueChildren"/> 時的特殊組合子代）；
    /// 距離較小者取代目前候選，距離相同者一併收集；收集超過 1 個時取 CombiDuplicatePriority 最大者（相同時保留列序在前者）。
    /// 沒有任何候選時回傳 <see cref="FallbackChildId"/>。A（虛擬碼）。
    /// </summary>
    public string Nearest(int target, bool excludeUniqueChildren)
    {
        var best = int.MaxValue;
        var tied = new List<Pal>();
        foreach (var pal in _tableOrder)
        {
            if (pal.IgnoreCombi || (excludeUniqueChildren && _uniqueChildren.Contains(pal.Id)))
            {
                continue;
            }

            var distance = Math.Abs(pal.CombiRank - target);
            if (distance < best)
            {
                best = distance;
                tied.Clear();
                tied.Add(pal);
            }
            else if (distance == best)
            {
                tied.Add(pal);
            }
        }

        if (tied.Count == 0)
        {
            return FallbackChildId;
        }

        var winner = tied[0];
        if (tied.Count > 1)
        {
            var bestPriority = -999;
            foreach (var pal in tied)
            {
                if (bestPriority < pal.CombiDuplicatePriority)
                {
                    bestPriority = pal.CombiDuplicatePriority;
                    winner = pal;
                }
            }
        }

        return winner.Id;
    }

    public Pal GetPal(string id) =>
        _palsById.TryGetValue(id, out var pal) ? pal : throw new KeyNotFoundException($"找不到帕魯：{id}");

    private string TribeOf(string id) => GetPal(id).Tribe;

    private static bool SideMatches(string comboTribe, Gender required, string tribeA, Gender genderA, string tribeB, Gender genderB)
    {
        Gender actual;
        if (Same(comboTribe, tribeA))
        {
            actual = genderA;
        }
        else if (Same(comboTribe, tribeB))
        {
            actual = genderB;
        }
        else
        {
            return false;
        }

        return required == Gender.None || required == actual;
    }

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
