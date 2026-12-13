using System.Text.Json;
using PalworldExtractor.Cli.Common;

namespace PalworldExtractor.Cli.Unpack;

/// <summary>輸入檔的指紋：大小＋修改時間＋pak 內的版本。指紋不變就沿用上次的 SHA-256 與步驟產出。</summary>
public sealed record FileFingerprint(long Size, string LastWriteTimeUtc, string Version)
{
    public static FileFingerprint Of(string path, string version)
    {
        var info = new FileInfo(path);
        return new FileFingerprint(info.Length, info.LastWriteTimeUtc.ToString("O"), version);
    }
}

public sealed record InputRecord(
    string Path,
    long Size,
    string LastWriteTimeUtc,
    string Version,
    string Sha256,
    string? BuildTimeUtc)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public FileFingerprint Fingerprint => new(Size, LastWriteTimeUtc, Version);
}

public sealed record GamePathRecord(string Path, string Source);

public sealed record StepRecord(
    string Status,
    string? CacheKey,
    string? OutputDirectory,
    IReadOnlyDictionary<string, int> Counts,
    IReadOnlyList<string> Warnings,
    IReadOnlyList<string> Failures,
    string? Message,
    double? DurationSeconds,
    string? CompletedAtUtc);

public static class StepStatus
{
    public const string Completed = "completed";
    public const string Cached = "cached";
    public const string Skipped = "skipped";
    public const string Failed = "failed";
}

public sealed record UnpackManifest(
    int SchemaVersion,
    string GeneratedAtUtc,
    string GameVersion,
    IReadOnlyDictionary<string, GamePathRecord> GamePaths,
    IReadOnlyDictionary<string, InputRecord> Inputs,
    string ListPath,
    string ListSha256,
    IReadOnlyDictionary<string, string?> Tools,
    IReadOnlyDictionary<string, StepRecord> Steps)
{
    public const int CurrentSchemaVersion = 1;
    public const string FileName = "manifest.json";

    public static UnpackManifest? TryRead(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            var manifest = JsonSerializer.Deserialize<UnpackManifest>(File.ReadAllText(path), JsonDefaults.PrettyUtf8);
            return manifest?.SchemaVersion == CurrentSchemaVersion ? manifest : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public void Write(string path)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(this, JsonDefaults.PrettyUtf8) + "\n");
        File.Move(temp, path, overwrite: true);
    }
}
