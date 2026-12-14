using PalworldMechanics.Data;
using PalworldMechanics.Species;

namespace PalworldMechanics.Tests.Species;

/// <summary>
/// 子代物種：一般配種的目標繁殖力。
/// 來源：虛擬碼推導，UPalCombiMonsterParameter::FindChildCharacterID（伺服器 0x142D1ACF0），遊戲版本 1.0.5.102999。
/// 目標值＝clamp(蛋糕 CombiRankBonus, 0, 10) − (CVTSS2SI(−0.5 − (A+B)) &gt;&gt; 1)；常數 −0.5 直讀自 0x1460A7950。
/// </summary>
public class StandardTargetTests
{
    [Theory]
    [InlineData(10, 20, 0, 15)]      // 和為偶數：正好一半
    [InlineData(10, 30, 0, 20)]
    [InlineData(1500, 1510, 0, 1505)]
    [InlineData(10, 21, 0, 16)]      // 和為奇數：無條件進位
    [InlineData(2720, 3050, 0, 2885)]
    [InlineData(9999, 9999, 0, 9999)]
    [InlineData(10, 20, 3, 18)]      // 蛋糕加成在進位之後加上
    [InlineData(10, 20, 15, 25)]     // 加成上限 10
    [InlineData(10, 20, -5, 15)]     // 負值視為 0
    public void StandardTarget_IsCeilOfHalfSumPlusClampedBonus(int rankA, int rankB, int bonus, int expected)
    {
        Assert.Equal(expected, ChildSpeciesRule.StandardTarget(rankA, rankB, bonus));
    }
}

/// <summary>
/// 子代物種：最接近繁殖力與決勝順序。
/// 來源：虛擬碼推導，UPalDatabaseCharacterParameter::FindNearestCombiRank（0x142D1BB40），遊戲版本 1.0.5.102999。
/// 以合成資料驗證決勝規則本身，不依賴實際物種數值。
/// </summary>
public class NearestTests
{
    private static Pal P(string id, int index, int rank, int priority, bool ignoreCombi = false) =>
        new(id, id, index, rank, priority, ignoreCombi, 50);

    [Fact]
    public void Nearest_PicksSmallestDistance()
    {
        var rule = new ChildSpeciesRule([P("A", 0, 100, 1), P("B", 1, 200, 1), P("C", 2, 300, 1)], []);
        Assert.Equal("B", rule.Nearest(240, excludeUniqueChildren: true));
    }

    [Fact]
    public void Nearest_TieGoesToHigherDuplicatePriority_ThenEarlierRow()
    {
        // 目標 150 與 A、B 等距：優先序大者勝
        var byPriority = new ChildSpeciesRule([P("A", 0, 100, 5), P("B", 1, 200, 9)], []);
        Assert.Equal("B", byPriority.Nearest(150, true));

        // 優先序也相同：列序在前者勝（與傳入順序無關，依 InternalIndex）
        var byRow = new ChildSpeciesRule([P("Late", 7, 200, 9), P("Early", 3, 100, 9)], []);
        Assert.Equal("Early", byRow.Nearest(150, true));
    }

    [Fact]
    public void Nearest_SkipsIgnoreCombiAlways_AndUniqueChildrenOnlyWhenAsked()
    {
        var pals = new[] { P("Far", 0, 500, 1), P("Legend", 1, 100, 1, ignoreCombi: true), P("Sub", 2, 110, 1), P("X", 3, 900, 1), P("Y", 4, 900, 1) };
        var rule = new ChildSpeciesRule(pals, [new UniqueCombo("X", Gender.None, "Y", Gender.None, "Sub")]);

        Assert.Equal("Far", rule.Nearest(100, excludeUniqueChildren: true));   // 一般配種：亞種（特殊組合子代）也排除
        Assert.Equal("Sub", rule.Nearest(100, excludeUniqueChildren: false));  // 突變：保留特殊組合子代，仍排除 IgnoreCombi
    }

    [Fact]
    public void Nearest_EmptyPoolFallsBackToSheepBall()
    {
        var rule = new ChildSpeciesRule([P("Legend", 0, 100, 1, ignoreCombi: true)], []);
        Assert.Equal("SheepBall", rule.Nearest(100, true));
    }
}

/// <summary>
/// 子代物種：特殊配種組合。
/// 來源：虛擬碼推導，FindChildCharacterID（0x142D1ACF0）依親代 Tribe 與性別比對；實例取自 data/palworld（遊戲版本 1.0.5.102999）。
/// </summary>
public class UniqueComboTests
{
    private static ChildSpeciesRule Rule => ChildSpeciesRule.From(RepoData.Dataset);

    [Fact]
    public void GenderedCombo_DependsOnWhichParentIsMale()
    {
        // DT_PalCombiUnique：闇巫貓♂＋焰巫狐♀→幽巫狐；闇巫貓♀＋焰巫狐♂→熾巫貓
        Assert.Equal("FoxMage_Dark", Rule.FindChild("CatMage", Gender.Male, "FoxMage", Gender.Female));
        Assert.Equal("FoxMage_Dark", Rule.FindChild("FoxMage", Gender.Female, "CatMage", Gender.Male));
        Assert.Equal("CatMage_Fire", Rule.FindChild("CatMage", Gender.Female, "FoxMage", Gender.Male));
    }

    [Fact]
    public void Combo_MatchesByTribe_SoSkinVariantUsesBaseSpeciesRows()
    {
        // 比對用 Tribe（列成員 +0x2A）而不是角色 ID：外觀變體與原種共用 Tribe 時，原種的特殊組合對變體同樣成立。
        // 目前資料中只有花冠葉泥泥是這種變體，而葉泥泥沒有特殊組合，所以用合成資料驗證。
        Assert.Equal("PlantSlime", RepoData.Dataset.GetPal("PlantSlime_Flower").Tribe);
        var pals = new[]
        {
            new Pal("Base", "T", 0, 100, 1, false, 50),
            new Pal("Base_Skin", "T", 1, 100, 1, false, 50),
            new Pal("Other", "O", 2, 300, 1, false, 50),
            new Pal("Child", "C", 3, 900, 1, false, 50),
        };
        var rule = new ChildSpeciesRule(pals, [new UniqueCombo("Base", Gender.None, "Other", Gender.None, "Child")]);
        Assert.Equal("Child", rule.FindChild("Other", Gender.Male, "Base_Skin", Gender.Female));
    }

    [Fact]
    public void UniqueCombos_HaveNoConflictingRows()
    {
        // 遊戲依 DT_PalCombiUnique 列序取第一個符合列；breeding.json 已排序。
        // 只要沒有「同一 Tribe 對、性別條件會同時成立、子代不同」的列，列序就不影響結果。
        var data = RepoData.Dataset;
        var tribe = data.Pals.ToDictionary(p => p.Id, p => p.Tribe, StringComparer.OrdinalIgnoreCase);
        var conflicts =
            from x in data.UniqueCombos
            from y in data.UniqueCombos
            where !ReferenceEquals(x, y) && x.Child != y.Child
            let sameDir = tribe[x.ParentA] == tribe[y.ParentA] && tribe[x.ParentB] == tribe[y.ParentB]
                && Overlap(x.GenderA, y.GenderA) && Overlap(x.GenderB, y.GenderB)
            let crossDir = tribe[x.ParentA] == tribe[y.ParentB] && tribe[x.ParentB] == tribe[y.ParentA]
                && Overlap(x.GenderA, y.GenderB) && Overlap(x.GenderB, y.GenderA)
            where sameDir || crossDir
            select (x, y);
        Assert.Empty(conflicts);

        static bool Overlap(Gender a, Gender b) => a == Gender.None || b == Gender.None || a == b;
    }
}

/// <summary>
/// 子代物種：同種配種的兩個例外（研究 R3 摘要第 2 點），由虛擬碼規則自然導出。
/// 來源：虛擬碼推導（0x142D1ACF0、0x142D1BB40）＋ data/palworld 的繁殖力，遊戲版本 1.0.5.102999。
/// PalCalc 黃金基準把這兩組寫成「得到自己」，差異見工單 04 留言。
/// </summary>
public class SameSpeciesTests
{
    private static ChildSpeciesRule Rule => ChildSpeciesRule.From(RepoData.Dataset);

    [Fact]
    public void KingWhaleWithItself_GivesDomeArmorDragon()
    {
        // 奧滄鯨：IgnoreCombi、沒有同種組合，繁殖力 20 → 目標 20，最接近的合格物種是磐甲龍（30）
        Assert.Equal("DomeArmorDragon", Rule.FindChild("KingWhale", Gender.Male, "KingWhale", Gender.Female));
    }

    [Fact]
    public void FloralPlantSlimeWithItself_GivesPlainPlantSlime()
    {
        // 花冠葉泥泥與葉泥泥繁殖力、優先序相同，列序較後 → 決勝輸給原種
        Assert.Equal("PlantSlime", Rule.FindChild("PlantSlime_Flower", Gender.Male, "PlantSlime_Flower", Gender.Female));
    }

    [Fact]
    public void EveryOtherSpeciesWithItself_GivesItself()
    {
        var data = RepoData.Dataset;
        var exceptions = data.Pals
            .Where(p => Rule.FindChild(p.Id, Gender.Male, p.Id, Gender.Female) != p.Id)
            .Select(p => p.Id)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToList();
        Assert.Equal(["KingWhale", "PlantSlime_Flower"], exceptions);
    }
}
