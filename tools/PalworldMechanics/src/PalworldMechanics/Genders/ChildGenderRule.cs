using PalworldMechanics.Data;
using PalworldMechanics.Randomness;

namespace PalworldMechanics.Genders;

/// <summary>
/// 子代性別。
/// <para>證據：一般配種由 <c>0x142D1E0F0</c> 呼叫 <c>0x142D33950</c>（結果寫入子代存檔參數 +0x10）；
/// 突變在 <c>0x142D1D620</c> 尾段以同一段邏輯決定。兩處都只讀子代物種列的 MaleProbability（+0xFC，int32），
/// 與親代性別、親代物種無關。A（虛擬碼）。</para>
/// <para>突變蛋的子代列是頭目形態（<c>BOSS_*</c>）；1.0.5.102999 的頭目列與一般列 MaleProbability 全部相同，
/// 所以可直接用 <c>pals.json</c> 的值（以 .cache 核對，資料 A）。</para>
/// </summary>
public static class ChildGenderRule
{
    /// <summary>100/32767（0x1461C48A8，位元 0x3B480190）。</summary>
    public static readonly float PercentPerRand = BitConverter.Int32BitsToSingle(0x3B480190);

    public static Gender Roll(int malePercent, IGameRandom random)
    {
        if (malePercent < 0)
        {
            return Gender.None;
        }

        if (malePercent == 100)
        {
            return Gender.Male;
        }

        if (malePercent == 0)
        {
            return Gender.Female;
        }

        return (float)malePercent <= (float)random.Next() * PercentPerRand ? Gender.Female : Gender.Male;
    }

    /// <summary>32,768 個 rand 值中得到雄性的個數（機率＝個數／32768）。</summary>
    public static int MaleOutcomeCount(int malePercent) =>
        RandomMath.EnumerateSingleDraw(r => Roll(malePercent, r)).GetValueOrDefault(Gender.Male);
}
