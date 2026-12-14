using PalworldExtractor.Cli.Extract;
using static PalworldExtractor.Tests.Extract.CoreDataExtractorTests;

namespace PalworldExtractor.Tests.Extract;

/// <summary>
/// 說明文字佔位符解析（藍圖 §4.3-4）：遊戲文字表裡的 <c>{...}</c> 依遊戲本身的代入規則換成數值。
/// 夥伴技能規則取自伺服器反組譯 0x14318D5A0（工單 03 留言）；星等 1～5 對應 0★～4★，
/// 取不到值時遊戲代入 0；數字以 FText::AsNumber 預設格式輸出（千分位、最多三位小數、保留正負號）。
/// </summary>
public sealed class DescriptionPlaceholderTests
{
    private const string FirstActivated = LocalizationTableNames.PalFirstActivatedInfo;

    [Fact]
    public void PartnerSkillDescription_IsResolvedForEachOfTheFiveRanks()
    {
        var reader = CreateFixtureReader(customize: t =>
        {
            for (var rank = 1; rank <= 5; rank++)
            {
                t.PassiveSkills[$"Fixture_Partner_{rank}"] = FixturePassiveRow(10f + rank, -5f);
            }

            t.PassiveSkills["Fixture_Reference"] = FixturePassiveRow(7.5f);
            t.PartnerSkillParams["Alpaca"] = FixtureRankedPartnerSkillParamRow(
                passivesByRank: Enumerable.Range(1, 5).Select(r => new[] { $"Fixture_Partner_{r}" }).ToArray(),
                referencePassivesByRank: Enumerable.Range(1, 5).Select(_ => new[] { "Fixture_Reference" }).ToArray(),
                mainValueByRank: [15f, 16f, 18f, 21f, 25f],
                overWriteEffectTimeByRank: [30f, 35f]);
            t.SetText(FirstActivated, "PAL_FIRST_SPAWN_DESC_Alpaca",
                "攻擊+{Passive1_EffectValue1}%、防禦{Passive1_EffectValue2}%、參照{ReferencePassive1_EffectValue1}、" +
                "威力{ActiveSkillMainValueByRank}、持續{ActiveSkillOverWriteEffectTime}秒、冷卻{ActiveSkillOverWriteCoolTime}秒" +
                "{ReferenceMsgId_DamageUp}");
            t.SetText(LocalizationTableNames.PartnerSkillAppendText, "DamageUp_Rank_1", " ");
            t.SetText(LocalizationTableNames.PartnerSkillAppendText, "DamageUp_Rank_2", "（傷害提升：<Status_Up>小</>）");
            t.SetText(LocalizationTableNames.PartnerSkillAppendText, "DamageUp_Rank_3", "（傷害提升：<Status_Up>中</>）");
            t.SetText(LocalizationTableNames.PartnerSkillAppendText, "DamageUp_Rank_4", "（傷害提升：<Status_Up>大</>）");
            t.SetText(LocalizationTableNames.PartnerSkillAppendText, "DamageUp_Rank_5", "（傷害提升：<Status_Up>特大</>）");
        });

        var alpaca = new CoreDataExtractor(reader).Extract().Localizations["zh-Hant"].PartnerSkills["Alpaca"];

        Assert.Equal(
            [
                "攻擊+11%、防禦-5%、參照7.5、威力15、持續30秒、冷卻0秒",
                "攻擊+12%、防禦-5%、參照7.5、威力16、持續35秒、冷卻0秒（傷害提升：小）",
                "攻擊+13%、防禦-5%、參照7.5、威力18、持續0秒、冷卻0秒（傷害提升：中）",
                "攻擊+14%、防禦-5%、參照7.5、威力21、持續0秒、冷卻0秒（傷害提升：大）",
                "攻擊+15%、防禦-5%、參照7.5、威力25、持續0秒、冷卻0秒（傷害提升：特大）",
            ],
            alpaca.DescriptionByRank);
        // 不分星等的 description 沿用 0★ 的內容
        Assert.Equal(alpaca.DescriptionByRank![0], alpaca.Description);
    }

    [Fact]
    public void AppendTextRowWithEmptyText_ResolvesToNothing()
    {
        // 日文原文表的 *_Rank_1 是空的 FText（CUE4Parse 輸出 CultureInvariantString: null），遊戲顯示為空字串。
        var reader = CreateFixtureReader(customize: t =>
        {
            t.SetText(FirstActivated, "PAL_FIRST_SPAWN_DESC_Alpaca", "可騎乘。{ReferenceMsgId_RideSpeedUp}");
            t.SetText(LocalizationTableNames.PartnerSkillAppendText, "RideSpeedUp_Rank_1", null!);
            t.SetText(LocalizationTableNames.PartnerSkillAppendText, "RideSpeedUp_Rank_2", "（騎乘速度提升：小）");
        });

        var alpaca = new CoreDataExtractor(reader).Extract().Localizations["ja"].PartnerSkills["Alpaca"];

        Assert.Equal("可騎乘。", alpaca.DescriptionByRank![0]);
        Assert.Equal("可騎乘。（騎乘速度提升：小）", alpaca.DescriptionByRank[1]);
    }

    [Fact]
    public void PassiveDescription_UsesTheRawEffectValueSlotsOfThePassiveItself()
    {
        var reader = CreateFixtureReader(customize: t =>
        {
            // 腦筋：EffectValue1 = 30、EffectValue2 = -50
            t.SetText(LocalizationTableNames.SkillDesc, "PASSIVE_Noukin", "攻擊+{EffectValue1}%、作業速度{EffectValue2}%");
        });

        var noukin = new CoreDataExtractor(reader).Extract().Localizations["en"].Passives["Noukin"];

        Assert.Equal("攻擊+30%、作業速度-50%", noukin.Description);
    }

    [Theory]
    [InlineData(1234.5678f, "1,234.568")]
    [InlineData(0.1f, "0.1")]
    [InlineData(-15f, "-15")]
    [InlineData(2.0005f, "2")]
    public void Numbers_AreFormattedLikeTheGamesDefaultNumberFormat(float value, string expected)
    {
        var reader = CreateFixtureReader(customize: t =>
        {
            t.PassiveSkills["Noukin"] = FixtureRollablePassiveRow(value);
            t.SetText(LocalizationTableNames.SkillDesc, "PASSIVE_Noukin", "{EffectValue1}");
        });

        var noukin = new CoreDataExtractor(reader).Extract().Localizations["ja"].Passives["Noukin"];

        Assert.Equal(expected, noukin.Description);
    }
}
