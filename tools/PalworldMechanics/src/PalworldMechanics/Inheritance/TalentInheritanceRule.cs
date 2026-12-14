using PalworldMechanics.Data;
using PalworldMechanics.Randomness;

namespace PalworldMechanics.Inheritance;

/// <summary>
/// 一般蛋的潛力值遺傳（突變蛋另見 <see cref="Mutation.MutationRule.RollTalents"/>）。
/// <para>證據：<c>0x142D3B100</c>，以反組譯核對分支；權重抽選 <c>0x142B3E540</c>。A（虛擬碼）。</para>
/// <list type="number">
/// <item>三個隨機值 HP、射擊、防禦：min((int)((float)r × (101/32767)), 100)（常數 0x1471E43C4）。</item>
/// <item>三項各自選親代 HP（+0x450）、射擊（+0x452）、防禦（+0x453）：(int)((float)r × (2/32767)) ≥ 1 選親代 B（常數 0x146951C80）。</item>
/// <item>以 Combi_TalentInheritNum（+0x1D38，[3,2,1]）權重抽組別；組別 0、1 再抽三選一 min((int)((float)r × (3/32767)), 2)（常數 0x1471E43C0）。</item>
/// <item>組別 2：全遺傳。組別 1：HP 遺傳；三選一 0＝全遺傳、1＝射擊隨機、2＝防禦隨機。組別 0（含抽不到的 −1）：三選一決定唯一遺傳的那項。</item>
/// <item>蛋糕效果非空且 TalentBonus.max ≥ 1 時：HP、射擊、防禦各加 min ＋ min((int)((float)r × (max−min+1) × (1/32767)), max−min)，結果夾在 0..100。</item>
/// <item>射擊值同時寫入近戰（+0x81）與射擊（+0x82）。</item>
/// </list>
/// </summary>
public sealed class TalentInheritanceRule(BreedingSettings settings)
{
    public const int MaxTalent = 100;

    private static readonly float Inv101 = BitConverter.Int32BitsToSingle(0x3B4A0194);
    private static readonly float Inv2 = BitConverter.Int32BitsToSingle(0x38800100);
    private static readonly float Inv3 = BitConverter.Int32BitsToSingle(0x38C00180);

    public Talents Inherit(Talents parentA, Talents parentB, CakeEffect? cake, IGameRandom random)
    {
        var randomHp = RollTalent(random);
        var randomAttack = RollTalent(random);
        var randomDefense = RollTalent(random);

        var inheritedHp = PicksParentB(random) ? parentB.Hp : parentA.Hp;
        var inheritedAttack = PicksParentB(random) ? parentB.Attack : parentA.Attack;
        var inheritedDefense = PicksParentB(random) ? parentB.Defense : parentA.Defense;

        int hp, attack, defense;
        var group = Group(settings, random);
        if (group == 2)
        {
            (hp, attack, defense) = (inheritedHp, inheritedAttack, inheritedDefense);
        }
        else
        {
            var pick = Math.Min((int)((float)random.Next() * Inv3), 2);
            if (group == 1)
            {
                (hp, attack, defense) = pick switch
                {
                    0 => (inheritedHp, inheritedAttack, inheritedDefense),
                    1 => (inheritedHp, randomAttack, inheritedDefense),
                    _ => (inheritedHp, inheritedAttack, randomDefense),
                };
            }
            else
            {
                (hp, attack, defense) = pick switch
                {
                    0 => (inheritedHp, randomAttack, randomDefense),
                    1 => (randomHp, inheritedAttack, randomDefense),
                    _ => (randomHp, randomAttack, inheritedDefense),
                };
            }
        }

        if (cake is not null && cake.TalentBonusMax >= 1)
        {
            hp = Clamp(hp + RollBonus(cake, random));
            attack = Clamp(attack + RollBonus(cake, random));
            defense = Clamp(defense + RollBonus(cake, random));
        }

        return new Talents(hp, attack, defense);
    }

    /// <summary>遺傳組別（0、1、2；權重全為 0 時 −1，視同組別 0）。</summary>
    public static int Group(BreedingSettings settings, IGameRandom random) =>
        RandomMath.WeightedIndex(random, settings.TalentInheritWeights);

    private static int RollTalent(IGameRandom random) => Math.Min((int)((float)random.Next() * Inv101), MaxTalent);

    private static bool PicksParentB(IGameRandom random) => (int)((float)random.Next() * Inv2) >= 1;

    private static int RollBonus(CakeEffect cake, IGameRandom random)
    {
        var span = cake.TalentBonusMax - cake.TalentBonusMin;
        if (span + 1 < 1)
        {
            return cake.TalentBonusMin;
        }

        var roll = (int)((float)random.Next() * (float)(span + 1) * RandomMath.InvRandMax);
        return cake.TalentBonusMin + Math.Min(roll, span);
    }

    private static int Clamp(int value) => value < 0 ? 0 : Math.Min(value, MaxTalent);
}
