using PalworldMechanics.Species;

namespace PalworldMechanics.Tests.Species;

/// <summary>
/// 配種牧場能否放入。來源：虛擬碼追查，遊戲版本 1.0.5.102999。
/// 原生函式 IsAssignableFixedOnly（0x142A57590）只轉呼叫虛擬函式表 +0x378，DT_PalMonsterParameter 與藍圖都找不到能區分奧滄鯨的旗標，
/// 規則本身「未證實」；依分流定案保留專案維護的排除清單（設計決策 D19）。
/// </summary>
public class BreedFarmPlacementTests
{
    [Fact]
    public void PlacementRule_IsMarkedUnconfirmed()
    {
        Assert.Equal(EvidenceLevel.Unconfirmed, BreedFarmPlacement.Evidence);
    }

    [Fact]
    public void ProjectExclusionList_ContainsOnlyKingWhale()
    {
        Assert.Equal(["KingWhale"], BreedFarmPlacement.ProjectExcludedPals.Order());
        Assert.False(BreedFarmPlacement.CanPlace("KingWhale"));
        Assert.False(BreedFarmPlacement.CanPlace("kingwhale"));
        Assert.True(BreedFarmPlacement.CanPlace("SheepBall"));
    }
}
