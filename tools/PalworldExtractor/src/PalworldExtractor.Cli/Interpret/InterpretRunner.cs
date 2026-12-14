using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using PalworldExtractor.Cli.Assets;
using PalworldExtractor.Cli.Extract;
using PalworldExtractor.Cli.Probe;
using PalworldExtractor.Cli.Unpack;
using PalworldExtractor.Cli.Validation;

namespace PalworldExtractor.Cli.Interpret;

public sealed record InterpretOptions(
    string CacheDirectory,
    string OutputDirectory,
    bool AllowRegression);

/// <summary>
/// 資料解讀指令（工單 03）：只讀 `.cache/`（unpack 的第一手產出），解讀出 `data/palworld/` 全部資料與圖示。
/// 不連網路；驗證閘門全部通過才以原子方式替換輸出，否則既有資料不動。
/// </summary>
public sealed class InterpretRunner(
    Func<string, IAssetArchiveReader> serverReaderFactory,
    Func<string, ITextureSource> textureSourceFactory,
    TextWriter stdOut,
    TextWriter stdErr)
{
    public static InterpretRunner CreateDefault(TextWriter stdOut, TextWriter stdErr) => new(
        directory => new CachedPakJsonReader(directory),
        directory => new CachedTextureSource(directory),
        stdOut,
        stdErr);

    public int Run(InterpretOptions options)
    {
        var stopwatch = Stopwatch.StartNew();
        var unpackManifest = UnpackManifest.TryRead(Path.Combine(options.CacheDirectory, UnpackManifest.FileName));
        if (unpackManifest is null)
        {
            stdErr.WriteLine($"錯誤：{options.CacheDirectory} 沒有可用的 {UnpackManifest.FileName}，請先執行 unpack。");
            return 1;
        }

        var serverPak = Path.Combine(options.CacheDirectory, "server-pak");
        var textures = Path.Combine(options.CacheDirectory, "client-pak", "textures");

        using var reader = serverReaderFactory(serverPak);
        stdOut.WriteLine($"[1/3] 解讀 {serverPak} 的資料表...");
        var dataset = new CoreDataExtractor(reader).Extract(buildId: null);
        if (!string.Equals(dataset.GameVersion, unpackManifest.GameVersion, StringComparison.Ordinal))
        {
            stdErr.WriteLine($"錯誤：資料表的遊戲版本 {dataset.GameVersion ?? "(未知)"} 與 unpack 記錄的 {unpackManifest.GameVersion} 不一致，請重新執行 unpack。");
            return 1;
        }

        stdOut.WriteLine($"[2/3] 由 {textures} 的遊戲貼圖產生圖示...");
        var textureSource = textureSourceFactory(textures);
        var icons = GameIconPipeline.Build(dataset, reader, textureSource);

        var firstHand = BuildFirstHand(unpackManifest, reader, textureSource);
        stdOut.WriteLine($"[3/3] 驗證並發布到 {options.OutputDirectory}...");
        var result = new AtomicDatasetPublisher().Publish(
            dataset,
            options.OutputDirectory,
            options.AllowRegression,
            gameIcons: icons,
            firstHand: firstHand);

        foreach (var warning in result.Warnings)
        {
            stdOut.WriteLine($"警告：{warning}");
        }

        if (!result.Succeeded)
        {
            foreach (var error in icons.ResolveErrors.Concat(result.Errors).Distinct(StringComparer.Ordinal))
            {
                stdErr.WriteLine($"錯誤：{error}");
            }

            stdErr.WriteLine("驗證閘門未通過，既有輸出未變更。");
            return 1;
        }

        var manifest = result.Manifest!;
        stdOut.WriteLine($"完成（{stopwatch.Elapsed.TotalSeconds:F1} 秒），遊戲版本 {manifest.GameVersion}，讀取 .cache/ 檔案 {firstHand.CacheFilesRead} 個。");
        foreach (var (key, module) in manifest.Modules.OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            stdOut.WriteLine($"  {module.File}: {module.Count}");
        }

        foreach (var (_, entry) in manifest.Assets!.Icons!.OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            stdOut.WriteLine($"  {entry.Directory}: {entry.Count}/{entry.ExpectedCount}（{entry.TotalBytes:N0} bytes）");
        }

        return 0;
    }

    private static FirstHandManifest BuildFirstHand(UnpackManifest unpack, IAssetArchiveReader reader, ITextureSource textures)
    {
        var files = new[] { reader as IFirstHandFileLog, textures as IFirstHandFileLog }
            .Where(log => log is not null)
            .SelectMany(log => log!.FirstHandFiles)
            .DistinctBy(f => f.Path, StringComparer.Ordinal)
            .OrderBy(f => f.Path, StringComparer.Ordinal)
            .ToList();

        var fingerprint = new StringBuilder();
        foreach (var file in files)
        {
            fingerprint.Append(file.Path).Append(':').Append(file.Sha256).Append('\n');
        }

        return new FirstHandManifest(
            GameVersion: unpack.GameVersion,
            Inputs: unpack.Inputs.ToDictionary(
                kv => kv.Key,
                kv => new FirstHandInput(kv.Value.Version, kv.Value.Size, kv.Value.Sha256),
                StringComparer.Ordinal),
            CacheFilesRead: files.Count,
            CacheFilesSha256: Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(fingerprint.ToString()))));
    }
}
