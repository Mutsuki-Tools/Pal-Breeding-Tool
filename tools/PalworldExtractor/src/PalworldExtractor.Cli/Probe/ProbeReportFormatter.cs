using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace PalworldExtractor.Cli.Probe;

public static class ProbeReportFormatter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static string FormatJson(ProbeReport report) =>
        JsonSerializer.Serialize(report, JsonOptions);

    public static string FormatTextSummary(ProbeReport report)
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== Palworld Dedicated Server 探測報告 ===");
        sb.AppendLine($"探測時間 (UTC): {report.ProbedAtUtc:O}");
        sb.AppendLine($"封裝檔目錄: {report.PakDirectory}");
        sb.AppendLine($"Steam Build ID: {report.BuildId ?? "(未指定)"}");
        sb.AppendLine($"使用外部 .usmap: {(report.UsedUsmap ? $"是 ({report.UsmapPath})" : "否（無 .usmap 裸讀驗證）")}");
        sb.AppendLine($"掛載檔案總數: {report.TotalMountedFiles}");
        sb.AppendLine($"探索到的 DataTable 數量: {report.DiscoveredDataTablePaths.Count}");
        sb.AppendLine();

        sb.AppendLine("--- 1. 目標資料表盤點 ---");
        foreach (var table in report.TargetTables)
        {
            var status = !table.Exists
                ? "缺少"
                : table.DeserializationSucceeded
                    ? (table.DeserializedWithoutUsmap ? "成功（無 .usmap）" : "成功（含 .usmap）")
                    : $"解析失敗: {table.Error}";
            sb.AppendLine($"- {table.TableName} [{table.Category}]: {status} | 筆數={table.RowCount} | 欄位數={table.Columns.Count}");
            if (table.Exists && table.VirtualPath is not null)
            {
                sb.AppendLine($"  路徑: {table.VirtualPath}");
            }
        }

        sb.AppendLine();
        sb.AppendLine("--- 2. 怪物參數表（DT_PalMonsterParameter）分類與旗標分布 ---");
        if (report.MonsterAnalysis is null)
        {
            sb.AppendLine("無法解析 DT_PalMonsterParameter，略過物種分類統計。");
        }
        else
        {
            sb.AppendLine($"總筆數: {report.MonsterAnalysis.TotalRows}");
            foreach (var (category, summary) in report.MonsterAnalysis.Categories)
            {
                var sampleKeys = string.Join(", ", summary.Samples.Take(5).Select(s => s.RowKey));
                sb.AppendLine($"- {category}: {summary.Count} 筆 | 樣本: {sampleKeys}");
            }

            sb.AppendLine("候選過濾條件統計:");
            foreach (var (filterName, count) in report.MonsterAnalysis.CandidateFilterCounts)
            {
                sb.AppendLine($"  * {filterName}: {count}");
            }
        }

        sb.AppendLine();
        sb.AppendLine("--- 3. 三語本地化資源盤點（zh-Hant / en / ja） ---");
        sb.AppendLine($"伺服器內 .locres 總數: {report.Localization.AllDiscoveredLocresPaths.Count}");
        sb.AppendLine($"文字類 DataTable 數量: {report.Localization.TextDataTablePaths.Count}");
        foreach (var (locale, summary) in report.Localization.Locales)
        {
            var palSamples = summary.PalNameSamples.Count > 0
                ? string.Join(", ", summary.PalNameSamples.Take(4))
                : "(無)";
            sb.AppendLine($"- {locale}: .locres={(summary.HasLocres ? "有" : "無")} (Game.locres={summary.GameLocresEntryCount}) | L10N資產={(summary.HasL10nAssets ? "有" : "無")} | 帕魯名稱表={summary.PalNameTableRowCount} 筆 | 樣本: {palSamples}");
        }

        sb.AppendLine();
        sb.AppendLine("--- 4. 帕魯頭像貼圖資產盤點 ---");
        sb.AppendLine($"頭像貼圖存在: {(report.IconAssets.HasPalIconTextures ? "是" : "否")} (數量={report.IconAssets.IconTextureCount} | 含實際像素資料={(report.IconAssets.IconTexturesContainPixelData ? "是" : "否（僅伺服器空殼）")})");
        foreach (var tex in report.IconAssets.SampleTextureInspections.Take(3))
        {
            sb.AppendLine($"  * {Path.GetFileName(tex.VirtualPath)}: {tex.SizeX}x{tex.SizeY} {tex.Format} Mips={tex.MipCount} HasPixels={tex.HasPixelData}");
        }
        sb.AppendLine($"DT_PalCharacterIconDataTable 存在: {(report.IconAssets.IconDataTableExists ? "是" : "否")} (筆數={report.IconAssets.IconDataTableRowCount})");

        return sb.ToString();
    }
}
