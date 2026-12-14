namespace PalworldExtractor.Cli.Interpret;

/// <summary>讀過的一個 `.cache/` 檔案：相對於 `.cache/` 的路徑與內容的 SHA-256。</summary>
public sealed record FirstHandFileRecord(string Path, string Sha256);

/// <summary>記錄本次讀過哪些 `.cache/` 第一手檔案，用來在 manifest 裡留下可重現的輸入指紋。</summary>
public interface IFirstHandFileLog
{
    IEnumerable<FirstHandFileRecord> FirstHandFiles { get; }
}
