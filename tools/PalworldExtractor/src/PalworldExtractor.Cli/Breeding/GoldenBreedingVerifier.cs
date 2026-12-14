using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PalworldExtractor.Cli.Common;
using PalworldMechanics.Data;
using PalworldMechanics.Species;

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

public sealed record BreedingMismatch(
    string Parent1Id,
    BreedingGender Parent1Gender,
    string Parent2Id,
    BreedingGender Parent2Gender,
    string GoldenChildId,
    string CalculatedChildId);

public sealed record GoldenVerificationReport(
    int GoldenPairCount,
    int CalculatedPairCount,
    int MatchedPairCount,
    double MatchPercentage,
    bool IsExactMatch,
    IReadOnlyList<BreedingMismatch> Mismatches,
    IReadOnlyList<BreedingPairResult> MissingInCalculated,
    IReadOnlyList<BreedingPairResult> ExtraInCalculated);

/// <summary>
/// 以工單 04 的子代物種規則（<see cref="ChildSpeciesRule"/>，虛擬碼 0x142D1ACF0）求全部親代對，再與 PalCalc 黃金基準比對。
/// 黃金基準釘在 PalCalc 的固定 commit 與 SHA-256（工單 04 分流定案）；下載或快取的檔案不符就拒用。
/// </summary>
public static class GoldenBreedingVerifier
{
    /// <summary>tylercamp/palcalc 2026-11-22「Tweak child-pal calc to better match Palworld behavior」。</summary>
    public const string PinnedPalCalcCommit = "4cfaac212b26aad5941423be6eee8050b79a9fa3";

    public const string PinnedPalCalcBreedingUrl =
        "https://raw.githubusercontent.com/tylercamp/palcalc/" + PinnedPalCalcCommit + "/PalCalc.Model/breeding.json";

    public const string PinnedPalCalcSha256 = "2d2fb8cbf6cca14b456689ccbbf9f5a8104e94ba11adcd1c39fbf880d79c0548";

    /// <summary>內容的 SHA-256 不等於釘選值時拋出 <see cref="InvalidDataException"/>。</summary>
    public static void EnsurePinnedGolden(byte[] content, string source)
    {
        var actual = Convert.ToHexStringLower(SHA256.HashData(content));
        if (!string.Equals(actual, PinnedPalCalcSha256, StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                $"PalCalc 黃金基準的 SHA-256 不符，拒絕使用：{source}（預期 {PinnedPalCalcSha256}，實際 {actual}；釘選 commit {PinnedPalCalcCommit}）");
        }
    }

    /// <summary>
    /// 全部無序親代對（含同種）。兩種性別配置（A♂×B♀、A♀×B♂）子代相同時記為不分性別一筆，不同時拆成兩筆。
    /// </summary>
    public static IReadOnlyList<BreedingPairResult> CalculateAllPairs(PalworldDataset dataset)
    {
        ArgumentNullException.ThrowIfNull(dataset);
        var rule = ChildSpeciesRule.From(dataset);
        var pals = dataset.Pals.OrderBy(p => p.InternalIndex).ToList();
        var pairs = new List<BreedingPairResult>(pals.Count * (pals.Count + 1) / 2);
        for (var i = 0; i < pals.Count; i++)
        {
            for (var j = i; j < pals.Count; j++)
            {
                var a = pals[i].Id;
                var b = pals[j].Id;
                var maleFirst = rule.FindChild(a, Gender.Male, b, Gender.Female);
                var femaleFirst = rule.FindChild(a, Gender.Female, b, Gender.Male);
                if (string.Equals(maleFirst, femaleFirst, StringComparison.OrdinalIgnoreCase))
                {
                    pairs.Add(new BreedingPairResult(a, BreedingGender.Wildcard, b, BreedingGender.Wildcard, maleFirst));
                }
                else
                {
                    pairs.Add(new BreedingPairResult(a, BreedingGender.Male, b, BreedingGender.Female, maleFirst));
                    pairs.Add(new BreedingPairResult(a, BreedingGender.Female, b, BreedingGender.Male, femaleFirst));
                }
            }
        }

        return pairs;
    }

    public static GoldenVerificationReport Verify(PalworldDataset dataset, string palCalcBreedingJson)
    {
        ArgumentNullException.ThrowIfNull(dataset);

        var goldenPairs = ParsePalCalcBreedingJson(palCalcBreedingJson);
        var calculatedPairs = CalculateAllPairs(dataset);

        var goldenMap = new Dictionary<CanonicalPairKey, BreedingPairResult>(goldenPairs.Count);
        foreach (var pair in goldenPairs)
        {
            goldenMap[Canonicalize(pair)] = pair;
        }

        var calculatedMap = new Dictionary<CanonicalPairKey, BreedingPairResult>(calculatedPairs.Count);
        foreach (var pair in calculatedPairs)
        {
            calculatedMap[Canonicalize(pair)] = pair;
        }

        var matched = 0;
        var mismatches = new List<BreedingMismatch>();
        var missingInCalculated = new List<BreedingPairResult>();
        var extraInCalculated = new List<BreedingPairResult>();

        foreach (var (key, golden) in goldenMap)
        {
            if (!calculatedMap.TryGetValue(key, out var calculated))
            {
                missingInCalculated.Add(golden);
                continue;
            }

            if (string.Equals(golden.ChildId, calculated.ChildId, StringComparison.OrdinalIgnoreCase))
            {
                matched++;
            }
            else
            {
                mismatches.Add(new BreedingMismatch(
                    Parent1Id: key.Parent1Id,
                    Parent1Gender: key.Parent1Gender,
                    Parent2Id: key.Parent2Id,
                    Parent2Gender: key.Parent2Gender,
                    GoldenChildId: golden.ChildId,
                    CalculatedChildId: calculated.ChildId));
            }
        }

        foreach (var (key, calculated) in calculatedMap)
        {
            if (!goldenMap.ContainsKey(key))
            {
                extraInCalculated.Add(calculated);
            }
        }

        var denominator = Math.Max(goldenMap.Count, calculatedMap.Count);
        var matchPct = denominator == 0 ? 100.0 : Math.Round(matched * 100.0 / denominator, 4);
        var isExact = mismatches.Count == 0 && missingInCalculated.Count == 0 && extraInCalculated.Count == 0;

        return new GoldenVerificationReport(
            GoldenPairCount: goldenMap.Count,
            CalculatedPairCount: calculatedMap.Count,
            MatchedPairCount: matched,
            MatchPercentage: matchPct,
            IsExactMatch: isExact,
            Mismatches: mismatches,
            MissingInCalculated: missingInCalculated,
            ExtraInCalculated: extraInCalculated);
    }

    public static string FormatTextSummary(GoldenVerificationReport report)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"=== 子代物種規則黃金交叉驗證報告 (vs tylercamp/palcalc@{PinnedPalCalcCommit[..12]}) ===");
        sb.AppendLine($"基準配對總數 (PalCalc): {report.GoldenPairCount:N0}");
        sb.AppendLine($"實測求解總數 (本管線):  {report.CalculatedPairCount:N0}");
        sb.AppendLine($"完全吻合筆數:           {report.MatchedPairCount:N0} ({report.MatchPercentage:F4}%)");
        sb.AppendLine($"子代不一致筆數:         {report.Mismatches.Count:N0}");
        sb.AppendLine($"本管線缺少配對:         {report.MissingInCalculated.Count:N0}");
        sb.AppendLine($"本管線多出配對:         {report.ExtraInCalculated.Count:N0}");
        sb.AppendLine($"驗證結論:               {(report.IsExactMatch ? "PASS (100% 吻合)" : "FAIL (存在差異)")}");

        if (report.Mismatches.Count > 0)
        {
            sb.AppendLine("\n前 20 筆子代不一致樣本：");
            foreach (var m in report.Mismatches.Take(20))
            {
                sb.AppendLine($"  - {m.Parent1Id}({m.Parent1Gender}) + {m.Parent2Id}({m.Parent2Gender}): PalCalc={m.GoldenChildId}, Calculated={m.CalculatedChildId}");
            }
        }

        if (report.MissingInCalculated.Count > 0)
        {
            sb.AppendLine("\n前 10 筆本管線缺少配對樣本：");
            foreach (var p in report.MissingInCalculated.Take(10))
            {
                sb.AppendLine($"  - {p.Parent1Id}({p.Parent1Gender}) + {p.Parent2Id}({p.Parent2Gender}) -> {p.ChildId}");
            }
        }

        if (report.ExtraInCalculated.Count > 0)
        {
            sb.AppendLine("\n前 10 筆本管線多出配對樣本：");
            foreach (var p in report.ExtraInCalculated.Take(10))
            {
                sb.AppendLine($"  - {p.Parent1Id}({p.Parent1Gender}) + {p.Parent2Id}({p.Parent2Gender}) -> {p.ChildId}");
            }
        }

        return sb.ToString();
    }

    public static string FormatJson(GoldenVerificationReport report) =>
        JsonSerializer.Serialize(report, JsonDefaults.PrettyUtf8);

    private static IReadOnlyList<BreedingPairResult> ParsePalCalcBreedingJson(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("Breeding", out var breedingArray) ||
            breedingArray.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException("黃金基準 JSON 缺少 Breeding 陣列。");
        }

        var pairs = new List<BreedingPairResult>(breedingArray.GetArrayLength());
        foreach (var element in breedingArray.EnumerateArray())
        {
            var p1 = element.GetProperty("Parent1InternalName").GetString()
                ?? throw new InvalidDataException("黃金基準條目缺少 Parent1InternalName。");
            var g1 = ParsePalCalcGender(element.GetProperty("Parent1Gender").GetString());
            var p2 = element.GetProperty("Parent2InternalName").GetString()
                ?? throw new InvalidDataException("黃金基準條目缺少 Parent2InternalName。");
            var g2 = ParsePalCalcGender(element.GetProperty("Parent2Gender").GetString());
            var child = element.GetProperty("ChildInternalName").GetString()
                ?? throw new InvalidDataException("黃金基準條目缺少 ChildInternalName。");

            pairs.Add(new BreedingPairResult(p1, g1, p2, g2, child));
        }

        return pairs;
    }

    private static BreedingGender ParsePalCalcGender(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || raw.Equals("WILDCARD", StringComparison.OrdinalIgnoreCase))
        {
            return BreedingGender.Wildcard;
        }

        if (raw.Equals("MALE", StringComparison.OrdinalIgnoreCase))
        {
            return BreedingGender.Male;
        }

        if (raw.Equals("FEMALE", StringComparison.OrdinalIgnoreCase))
        {
            return BreedingGender.Female;
        }

        return BreedingGender.Wildcard;
    }

    private static CanonicalPairKey Canonicalize(BreedingPairResult pair)
    {
        var cmp = StringComparer.OrdinalIgnoreCase.Compare(pair.Parent1Id, pair.Parent2Id);
        if (cmp < 0 || (cmp == 0 && pair.Parent1Gender <= pair.Parent2Gender))
        {
            return new CanonicalPairKey(pair.Parent1Id, pair.Parent1Gender, pair.Parent2Id, pair.Parent2Gender);
        }

        return new CanonicalPairKey(pair.Parent2Id, pair.Parent2Gender, pair.Parent1Id, pair.Parent1Gender);
    }

    private readonly record struct CanonicalPairKey(
        string Parent1Id,
        BreedingGender Parent1Gender,
        string Parent2Id,
        BreedingGender Parent2Gender) : IEquatable<CanonicalPairKey>
    {
        public bool Equals(CanonicalPairKey other) =>
            string.Equals(Parent1Id, other.Parent1Id, StringComparison.OrdinalIgnoreCase) &&
            Parent1Gender == other.Parent1Gender &&
            string.Equals(Parent2Id, other.Parent2Id, StringComparison.OrdinalIgnoreCase) &&
            Parent2Gender == other.Parent2Gender;

        public override int GetHashCode() =>
            HashCode.Combine(
                StringComparer.OrdinalIgnoreCase.GetHashCode(Parent1Id),
                Parent1Gender,
                StringComparer.OrdinalIgnoreCase.GetHashCode(Parent2Id),
                Parent2Gender);
    }
}
