using System.Text;
using System.Text.Json;
using PalworldExtractor.Cli.Assets;
using PalworldExtractor.Cli.Breeding;
using PalworldExtractor.Cli.Common;
using PalworldExtractor.Cli.Extract;
using PalworldExtractor.Cli.Interpret;
using PalworldExtractor.Cli.Probe;
using PalworldExtractor.Cli.Unpack;
using PalworldExtractor.Cli.Validation;

namespace PalworldExtractor.Cli.Cli;

public sealed class CliApp(
    Func<ArchiveOpenOptions, IAssetArchiveReader> archiveReaderFactory,
    TextWriter stdOut,
    TextWriter stdErr,
    IHttpAssetFetcher? assetFetcher = null,
    UnpackServices? unpackServices = null,
    InterpretRunner? interpretRunner = null)
{
    private readonly IHttpAssetFetcher _assetFetcher = assetFetcher ?? new HttpAssetFetcher();

    public async Task<int> RunAsync(string[] args, CancellationToken cancellationToken = default)
    {
        if (args.Length == 0 || IsHelpFlag(args[0]))
        {
            PrintUsage();
            return 0;
        }

        var command = args[0].ToLowerInvariant();
        if (!TryParseOptions(args.Skip(1).ToArray(), out var options, out var flags, out var parseError))
        {
            stdErr.WriteLine($"參數錯誤：{parseError}");
            PrintUsage();
            return 2;
        }

        if (flags.Contains("--help") || flags.Contains("-h"))
        {
            PrintUsage();
            return 0;
        }

        try
        {
            return command switch
            {
                "unpack" => RunUnpack(options, flags),
                "interpret" => RunInterpret(options, flags),
                "verify-breeding" => await RunVerifyBreedingAsync(options, flags, cancellationToken),
                _ => UnknownCommand(command),
            };
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException or ArgumentException or InvalidDataException or HttpRequestException)
        {
            stdErr.WriteLine($"錯誤：{ex.Message}");
            return 1;
        }
    }

    private int RunInterpret(Dictionary<string, string> options, HashSet<string> flags)
    {
        var repoRoot = options.TryGetValue("--repo-root", out var explicitRoot)
            ? Path.GetFullPath(explicitRoot)
            : FindGitRoot(Environment.CurrentDirectory) ?? Environment.CurrentDirectory;
        var interpretOptions = new InterpretOptions(
            CacheDirectory: options.TryGetValue("--cache-dir", out var cache) ? Path.GetFullPath(cache) : Path.Combine(repoRoot, ".cache"),
            OutputDirectory: options.TryGetValue("--output-dir", out var output) ? Path.GetFullPath(output) : Path.Combine(repoRoot, "data", "palworld"),
            AllowRegression: flags.Contains("--allow-regression"));
        return (interpretRunner ?? InterpretRunner.CreateDefault(stdOut, stdErr)).Run(interpretOptions);
    }

    private int RunUnpack(Dictionary<string, string> options, HashSet<string> flags)
    {
        var repoRoot = options.TryGetValue("--repo-root", out var explicitRoot)
            ? Path.GetFullPath(explicitRoot)
            : FindGitRoot(Environment.CurrentDirectory) ?? Environment.CurrentDirectory;
        var cacheDir = options.TryGetValue("--cache-dir", out var cache) ? Path.GetFullPath(cache) : Path.Combine(repoRoot, ".cache");
        var unpackOptions = new UnpackOptions(
            RepoRoot: repoRoot,
            CacheDirectory: cacheDir,
            ToolsDirectory: options.TryGetValue("--tools-dir", out var tools) ? Path.GetFullPath(tools) : Path.Combine(repoRoot, ".extractor"),
            ListPath: options.TryGetValue("--list", out var list) ? Path.GetFullPath(list) : Path.Combine(repoRoot, "tools", "PalworldExtractor", "unpack-list.json"),
            GamePathsConfigPath: options.TryGetValue("--game-paths", out var gamePaths) ? Path.GetFullPath(gamePaths) : Path.Combine(repoRoot, "game-paths.local.json"),
            CliOptions: options,
            Ue4ssDirectory: options.TryGetValue("--ue4ss-dir", out var ue4ss) ? Path.GetFullPath(ue4ss) : Path.Combine(cacheDir, "ue4ss"),
            GhidraDirectory: options.GetValueOrDefault(GhidraLocator.CliOption),
            JavaHome: options.GetValueOrDefault(JdkLocator.CliOption),
            GhidraMaxMemory: options.GetValueOrDefault("--ghidra-max-mem", "8G"),
            Force: flags.Contains("--force"));

        var runner = new UnpackRunner(archiveReaderFactory, unpackServices ?? UnpackServices.CreateDefault(), stdOut, stdErr);
        return runner.Run(unpackOptions);
    }

    private async Task<int> RunVerifyBreedingAsync(
        Dictionary<string, string> options,
        HashSet<string> flags,
        CancellationToken cancellationToken)
    {
        var cache = ResolveCacheLayout(options);
        var dataDir = ResolveDataDirectory(options, "--data-dir");
        var palsPath = Path.Combine(dataDir, AtomicDatasetPublisher.PalsFileName);
        var breedingPath = Path.Combine(dataDir, AtomicDatasetPublisher.BreedingFileName);

        if (!File.Exists(palsPath))
        {
            throw new FileNotFoundException($"找不到帕魯資料檔：{palsPath}（請先執行 interpret 命令）", palsPath);
        }

        if (!File.Exists(breedingPath))
        {
            throw new FileNotFoundException($"找不到配種規則檔：{breedingPath}（請先執行 interpret 命令）", breedingPath);
        }

        var pals = JsonSerializer.Deserialize<List<PalRecord>>(
            await File.ReadAllTextAsync(palsPath, Encoding.UTF8, cancellationToken),
            JsonDefaults.PrettyUtf8)
            ?? throw new InvalidDataException($"無法反序列化 {palsPath}");

        var breeding = JsonSerializer.Deserialize<BreedingDocument>(
            await File.ReadAllTextAsync(breedingPath, Encoding.UTF8, cancellationToken),
            JsonDefaults.PrettyUtf8)
            ?? throw new InvalidDataException($"無法反序列化 {breedingPath}");

        var goldenPath = await ResolveGoldenBreedingPathAsync(cache, options, flags, flags.Contains("--json"), cancellationToken);
        var goldenJson = await File.ReadAllTextAsync(goldenPath, Encoding.UTF8, cancellationToken);

        var report = GoldenBreedingVerifier.Verify(pals, breeding, goldenJson);

        if (flags.Contains("--json"))
        {
            stdOut.WriteLine(GoldenBreedingVerifier.FormatJson(report));
        }
        else
        {
            stdOut.WriteLine(GoldenBreedingVerifier.FormatTextSummary(report));
        }

        if (options.TryGetValue("--output", out var outputPath))
        {
            var fullOutput = Path.GetFullPath(outputPath);
            var outDir = Path.GetDirectoryName(fullOutput);
            if (!string.IsNullOrEmpty(outDir))
            {
                Directory.CreateDirectory(outDir);
            }

            await File.WriteAllTextAsync(
                fullOutput,
                GoldenBreedingVerifier.FormatJson(report),
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
                cancellationToken);
            stdOut.WriteLine($"驗證報告 JSON 已寫入：{fullOutput}");
        }

        return report.IsExactMatch ? 0 : 1;
    }

    private async Task<string> ResolveGoldenBreedingPathAsync(
        CacheLayout cache,
        Dictionary<string, string> options,
        HashSet<string> flags,
        bool jsonOutput,
        CancellationToken cancellationToken)
    {
        if (options.TryGetValue("--golden", out var explicitGolden))
        {
            var fullPath = Path.GetFullPath(explicitGolden);
            if (!File.Exists(fullPath))
            {
                throw new FileNotFoundException($"找不到指定的黃金基準檔案：{fullPath}", fullPath);
            }

            return fullPath;
        }

        var cachedPath = cache.DefaultGoldenBreedingPath;
        var shouldDownload = flags.Contains("--refresh-golden") || !File.Exists(cachedPath);
        if (shouldDownload)
        {
            var goldenUrl = options.GetValueOrDefault("--golden-url", GoldenBreedingVerifier.DefaultPalCalcBreedingUrl);
            var dir = Path.GetDirectoryName(cachedPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            if (!jsonOutput)
            {
                stdOut.WriteLine($"下載 PalCalc 黃金配種基準：{goldenUrl}");
            }

            var bytes = await _assetFetcher.FetchBytesAsync(goldenUrl, cancellationToken);
            if (bytes is not { Length: > 0 })
            {
                throw new InvalidDataException($"無法下載 PalCalc 黃金配種基準：{goldenUrl}");
            }

            var tempPath = $"{cachedPath}.{Guid.NewGuid():N}.tmp";
            await File.WriteAllBytesAsync(tempPath, bytes, cancellationToken);
            File.Move(tempPath, cachedPath, overwrite: true);
        }

        return cachedPath;
    }

    private static string ResolveDataDirectory(Dictionary<string, string> options, string optionName)
    {
        if (options.TryGetValue(optionName, out var explicitDir))
        {
            return Path.GetFullPath(explicitDir);
        }

        var root = FindGitRoot(Environment.CurrentDirectory) ?? Environment.CurrentDirectory;
        return Path.Combine(root, "data", "palworld");
    }

    private int UnknownCommand(string command)
    {
        stdErr.WriteLine($"未知命令：{command}");
        PrintUsage();
        return 2;
    }

    private void PrintUsage()
    {
        stdOut.WriteLine("""
            Palworld 第一手拆包與資料解讀 CLI (.NET 9)

            用法：
              dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- <command> [options]

            命令：
              unpack           從維護者持有的遊戲本體與專用伺服器拆包，產出 .cache/（第一手 JSON、貼圖、反組譯）
              interpret        只讀 .cache/，解讀全部資料與圖示，驗證閘門通過後原子發布到 data/palworld/（不連網路）
              verify-breeding  以內建配種公式求解全配對，並與 PalCalc 黃金基準交叉驗證（工單 04 前的過渡工具）

            常用參數：
              --repo-root <dir>       專案根目錄（預設由目前目錄往上找 .git）
              --cache-dir <dir>       第一手快取目錄（預設 <repo-root>/.cache）
              --output-dir <dir>      interpret：輸出目錄（預設 <repo-root>/data/palworld）
              --allow-regression      interpret：明確允許模組筆數相對前版 manifest 縮減
              --force                 unpack：忽略快取，全部重做
              --tools-dir <dir>       unpack：第三方拆包工具目錄（預設 <repo-root>/.extractor）
              --list <file>           unpack：拆包清單（預設 tools/PalworldExtractor/unpack-list.json）
              --game-paths <file>     unpack：遊戲路徑設定檔（預設 <repo-root>/game-paths.local.json）
              --data-dir <dir>        verify-breeding：已發布資料目錄（預設 <repo-root>/data/palworld）
              --golden <file>         verify-breeding：本地 PalCalc breeding.json（省略時下載並快取）
              --refresh-golden        verify-breeding：強制重新下載黃金基準
              --output <file>         verify-breeding：JSON 報告輸出路徑
              --json                  verify-breeding：以 JSON 格式輸出結果
            """);
    }

    private static CacheLayout ResolveCacheLayout(Dictionary<string, string> options)
    {
        if (options.TryGetValue("--cache-dir", out var explicitCacheDir))
        {
            return new CacheLayout(Path.GetFullPath(explicitCacheDir));
        }

        var root = FindGitRoot(Environment.CurrentDirectory) ?? Environment.CurrentDirectory;
        return new CacheLayout(Path.Combine(root, ".cache"));
    }

    private static string? FindGitRoot(string startDirectory)
    {
        var current = new DirectoryInfo(startDirectory);
        while (current is not null)
        {
            if (Directory.Exists(Path.Combine(current.FullName, ".git")) ||
                File.Exists(Path.Combine(current.FullName, ".git")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        return null;
    }

    private static bool IsHelpFlag(string arg) =>
        arg is "--help" or "-h" or "help";

    private static bool TryParseOptions(
        string[] args,
        out Dictionary<string, string> options,
        out HashSet<string> flags,
        out string? error)
    {
        options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        flags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        error = null;

        HashSet<string> booleanFlags = new(StringComparer.OrdinalIgnoreCase)
        {
            "--json",
            "--force",
            "--allow-regression",
            "--refresh-golden",
            "--help",
            "-h",
        };

        for (var i = 0; i < args.Length; i++)
        {
            var token = args[i];
            if (!token.StartsWith('-'))
            {
                error = $"無法識別的位置參數：{token}";
                return false;
            }

            if (booleanFlags.Contains(token))
            {
                flags.Add(token);
                continue;
            }

            if (i + 1 >= args.Length || args[i + 1].StartsWith("--"))
            {
                error = $"參數 {token} 缺少對應的值。";
                return false;
            }

            options[token] = args[++i];
        }

        return true;
    }
}
