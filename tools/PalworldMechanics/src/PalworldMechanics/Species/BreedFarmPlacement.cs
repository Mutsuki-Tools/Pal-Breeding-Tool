namespace PalworldMechanics.Species;

/// <summary>
/// 配種牧場能否放入某帕魯。
/// <para>未證實：原生函式 IsAssignableFixedOnly（<c>0x142A57590</c>）只轉呼叫虛擬函式表 +0x378；
/// 追查 UPalMapObjectBreedFarmModel 相關原生函式（CalcBreedBuffRate <c>0x14272EF00</c>、CanProceedBreeding <c>0x14272EFD0</c>、
/// FindConsumableBreedItem <c>0x14272F2A0</c>）與 DT_PalMonsterParameter 欄位，都找不到能區分奧滄鯨的條件。
/// 依分流定案保留專案維護的排除清單（D19）。</para>
/// </summary>
public static class BreedFarmPlacement
{
    public const EvidenceLevel Evidence = EvidenceLevel.Unconfirmed;

    /// <summary>專案維護的排除清單（D19），不是遊戲資料。</summary>
    public static readonly IReadOnlySet<string> ProjectExcludedPals =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "KingWhale" };

    public static bool CanPlace(string palId) => !ProjectExcludedPals.Contains(palId);
}
