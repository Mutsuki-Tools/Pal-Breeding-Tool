namespace PalworldMechanics;

/// <summary>
/// 規則原型的共同前提。
/// <list type="bullet">
/// <item>遊戲版本：<see cref="GameVersion"/>；函式位址屬於 Windows 版專用伺服器 <c>PalServer-Win64-Shipping.exe</c>
/// （映像基底 0x140000000，SHA-256 見 <see cref="ServerExecutableSha256"/>）。</item>
/// <item>證據等級沿用可行性報告 §8.4：「A（虛擬碼）」＝常數與無歧義的分支；「B（虛擬碼）」＝需推斷呼叫關係或資料結構。</item>
/// <item>著作權：只引用函式位址、成員偏移與常數，邏輯以文字重述，不收錄虛擬碼（D21）。</item>
/// </list>
/// </summary>
public static class Evidence
{
    public const string GameVersion = "1.0.5.102999";

    public const string ServerExecutableSha256 = "21a98a4c2cad9453bcc19abb167d55ddb09e36d207bee59623ac2c144394e284";
}

/// <summary>規則的證據等級（可行性報告 §8.4）。</summary>
public enum EvidenceLevel
{
    /// <summary>A（虛擬碼）：常數與無歧義的分支。</summary>
    DecompiledA,

    /// <summary>B（虛擬碼）：需推斷呼叫關係或資料結構。</summary>
    DecompiledB,

    /// <summary>未證實：虛擬碼無法確定，不以猜測補上。</summary>
    Unconfirmed,
}
