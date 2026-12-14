using System.Globalization;
using System.Text.RegularExpressions;
using static PalworldExtractor.Cli.Extract.DataTableValueHelper;

namespace PalworldExtractor.Cli.Extract;

/// <summary>
/// 夥伴技能文字代入用的參數；每個清單的第 i 個元素對應第 i+1 級（0★ 起算）。
/// 欄位對應 DT_PartnerSkillParameter 的同名欄位。
/// </summary>
internal sealed record PartnerSkillTextParameters(
    IReadOnlyList<IReadOnlyList<string>> PassivesByRank,
    IReadOnlyList<IReadOnlyList<string>> ReferencePassivesByRank,
    IReadOnlyList<double> MainValueByRank,
    IReadOnlyList<double> OverWriteCoolTimeByRank,
    IReadOnlyList<double> OverWriteEffectTimeByRank)
{
    public static PartnerSkillTextParameters Empty { get; } = new([], [], [], [], []);
}

/// <summary>
/// 說明文字佔位符代入。夥伴技能規則取自伺服器反組譯 0x14318D5A0（含 0x1431B9220、0x1431B9440）：
/// 取不到值一律代 0；數字走 FText::AsNumber 預設格式（千分位、最多三位小數、四捨六入五成雙、保留正負號）。
/// 被動技能的 <c>{EffectValueN}</c> 伺服器沒有對應程式，沿用同一格式（證據 D，見 data/palworld 說明檔）。
/// </summary>
internal static partial class DescriptionPlaceholders
{
    public const int PartnerSkillRankCount = 5;

    [GeneratedRegex(@"\{([^{}]+)\}")]
    private static partial Regex PlaceholderRegex();

    [GeneratedRegex(@"^(Reference)?Passive(\d+)_EffectValue(\d+)$")]
    private static partial Regex PassiveKeyRegex();

    [GeneratedRegex(@"^EffectValue(\d+)$")]
    private static partial Regex EffectValueKeyRegex();

    private const string ReferenceMsgIdPrefix = "ReferenceMsgId_";

    public static string FormatNumber(double value)
    {
        var rounded = Math.Round(value, 3, MidpointRounding.ToEven);
        if (rounded == 0)
        {
            rounded = 0; // 去掉 -0
        }

        return rounded.ToString("#,##0.###", CultureInfo.InvariantCulture);
    }

    public static IReadOnlyList<string> FindPlaceholders(string text) =>
        PlaceholderRegex().Matches(text).Select(m => m.Value).ToList();

    public static string ResolvePassive(string text, IReadOnlyList<double> effectValues) =>
        PlaceholderRegex().Replace(text, match =>
        {
            var key = EffectValueKeyRegex().Match(match.Groups[1].Value);
            if (!key.Success)
            {
                return match.Value;
            }

            var slot = int.Parse(key.Groups[1].Value, CultureInfo.InvariantCulture) - 1;
            return FormatNumber(ValueAt(effectValues, slot));
        });

    /// <param name="rank">1～5，對應 0★～4★。</param>
    public static string ResolvePartnerSkill(
        string text,
        int rank,
        PartnerSkillTextParameters parameters,
        IReadOnlyDictionary<string, IReadOnlyList<double>> passiveEffectValues,
        Func<string, string?> appendTextLookup) =>
        PlaceholderRegex().Replace(text, match =>
        {
            var key = match.Groups[1].Value;
            var index = rank - 1;

            var passive = PassiveKeyRegex().Match(key);
            if (passive.Success)
            {
                var byRank = passive.Groups[1].Success ? parameters.ReferencePassivesByRank : parameters.PassivesByRank;
                var passiveIndex = int.Parse(passive.Groups[2].Value, CultureInfo.InvariantCulture) - 1;
                var valueSlot = int.Parse(passive.Groups[3].Value, CultureInfo.InvariantCulture) - 1;
                var value = 0.0;
                if (index >= 0 && index < byRank.Count &&
                    passiveIndex >= 0 && passiveIndex < byRank[index].Count &&
                    passiveEffectValues.TryGetValue(byRank[index][passiveIndex], out var values))
                {
                    value = ValueAt(values, valueSlot);
                }

                return FormatNumber(value);
            }

            if (key.StartsWith(ReferenceMsgIdPrefix, StringComparison.Ordinal))
            {
                var msgId = key[ReferenceMsgIdPrefix.Length..];
                return appendTextLookup($"{msgId}_RANK_{rank}") ?? match.Value;
            }

            return key switch
            {
                "ActiveSkillMainValueByRank" => FormatNumber(ValueAt(parameters.MainValueByRank, index)),
                "ActiveSkillOverWriteCoolTime" => FormatNumber(ValueAt(parameters.OverWriteCoolTimeByRank, index)),
                "ActiveSkillOverWriteEffectTime" => FormatNumber(ValueAt(parameters.OverWriteEffectTimeByRank, index)),
                _ => match.Value,
            };
        });

    public static PartnerSkillTextParameters ReadPartnerSkillParameters(IReadOnlyDictionary<string, object?> paramRow)
    {
        var passivesByRank = ReadRankedIds(paramRow, "PassiveSkills", "SkillAndParametersArray", entry =>
            entry is IReadOnlyDictionary<string, object?> dict && dict.TryGetValue("SkillName", out var name)
                ? ExtractStructKey(name)
                : null);
        var referencesByRank = ReadRankedIds(paramRow, "TextReferencePassiveSkills", "PassiveSkillIds", ExtractStructKey);

        IReadOnlyList<double> mainValues = [];
        IReadOnlyList<double> coolTimes = [];
        IReadOnlyList<double> effectTimes = [];
        if (paramRow.TryGetValue("ActiveSkill", out var rawActive) && rawActive is IReadOnlyDictionary<string, object?> active)
        {
            mainValues = ReadDoubles(active, "ActiveSkill_MainValueByRank");
            coolTimes = ReadDoubles(active, "ActiveSkill_OverWriteCoolTimeByRank");
            effectTimes = ReadDoubles(active, "ActiveSkill_OverWriteEffectTimeByRank");
        }

        return new PartnerSkillTextParameters(passivesByRank, referencesByRank, mainValues, coolTimes, effectTimes);
    }

    /// <summary>DT_PassiveSkill_Main 每列的 EffectValue1～4 原始欄位（不是整理過的效果清單）。</summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<double>> ReadPassiveEffectValues(
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> passiveSkillRows)
    {
        var result = new Dictionary<string, IReadOnlyList<double>>(StringComparer.OrdinalIgnoreCase);
        foreach (var (id, row) in passiveSkillRows)
        {
            result[id] = Enumerable.Range(1, 4)
                .Select(slot => row.TryGetValue($"EffectValue{slot}", out var raw) && TryToDouble(raw, out var value) ? value : 0.0)
                .ToList();
        }

        return result;
    }

    private static double ValueAt(IReadOnlyList<double> values, int index) =>
        index >= 0 && index < values.Count ? values[index] : 0.0;

    private static IReadOnlyList<double> ReadDoubles(IReadOnlyDictionary<string, object?> dict, string field)
    {
        if (!dict.TryGetValue(field, out var raw) || raw is not IEnumerable<object?> list)
        {
            return [];
        }

        return list.Select(item => TryToDouble(item, out var value) ? value : 0.0).ToList();
    }

    private static IReadOnlyList<IReadOnlyList<string>> ReadRankedIds(
        IReadOnlyDictionary<string, object?> row,
        string field,
        string innerField,
        Func<object?, string?> readId)
    {
        if (!row.TryGetValue(field, out var raw) || raw is not IEnumerable<object?> ranks)
        {
            return [];
        }

        var result = new List<IReadOnlyList<string>>();
        foreach (var rank in ranks)
        {
            var ids = new List<string>();
            if (rank is IReadOnlyDictionary<string, object?> rankDict &&
                rankDict.TryGetValue(innerField, out var inner) &&
                inner is IEnumerable<object?> entries)
            {
                foreach (var entry in entries)
                {
                    // 讀不到 ID 的項目仍佔位置，避免後面的索引錯位
                    ids.Add(readId(entry) ?? string.Empty);
                }
            }

            result.Add(ids);
        }

        return result;
    }
}
