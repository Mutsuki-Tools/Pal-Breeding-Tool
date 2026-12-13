using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PalworldExtractor.Cli.Common;
using PalworldExtractor.Cli.Probe;

namespace PalworldExtractor.Cli.Unpack;

public sealed record UnpackOptions(
    string RepoRoot,
    string CacheDirectory,
    string ToolsDirectory,
    string ListPath,
    string GamePathsConfigPath,
    IReadOnlyDictionary<string, string> CliOptions,
    string Ue4ssDirectory,
    string? GhidraDirectory,
    string? JavaHome,
    string GhidraMaxMemory,
    bool Force);

/// <summary>前置檢查失敗（路徑、清單、版本、寫入防護）：整個指令停止，不寫清單檔。</summary>
public sealed class UnpackAbortException(string stage, string message) : Exception(message)
{
    public string Stage { get; } = stage;
}

/// <summary>
/// 工單 02 的第一手檔案拆包：讀設定的遊戲路徑（唯讀），依匯出清單把資料表、文字表、貼圖與指定函式的虛擬碼輸出到 <c>.cache/</c>，
/// 並寫清單檔記錄版本、輸入檔雜湊與各類數量。每個步驟以「輸入指紋＋清單內容」為快取鍵，沒變就沿用上次產出。
/// </summary>
public sealed class UnpackRunner(
    Func<ArchiveOpenOptions, IAssetArchiveReader> archiveReaderFactory,
    UnpackServices services,
    TextWriter stdOut,
    TextWriter stdErr)
{
    private const string DefaultGameIni = "Pal/Config/DefaultGame.ini";
    private const string StepVersion = "1";

    public const string ServerPakStep = "serverPak";
    public const string ClientTexturesStep = "clientTextures";
    public const string ClientPackagesStep = "clientPackages";
    public const string DecompileStep = "decompile";
    public const string Ue4ssStep = "ue4ss";

    public int Run(UnpackOptions options)
    {
        var started = Stopwatch.StartNew();
        try
        {
            return RunCore(options, started);
        }
        catch (UnpackAbortException ex)
        {
            stdErr.WriteLine($"錯誤：[{ex.Stage}] {ex.Message}");
            return 1;
        }
    }

    private int RunCore(UnpackOptions options, Stopwatch started)
    {
        stdOut.WriteLine("[1/6] 解析遊戲路徑");
        var (paths, client, server) = ResolveGamePaths(options);

        stdOut.WriteLine("[2/6] 讀取匯出清單");
        var list = Wrap("清單", () => UnpackListParser.Load(options.ListPath));
        var listSha = Sha256Text(File.ReadAllText(options.ListPath));
        stdOut.WriteLine($"  {options.ListPath}");

        var manifestPath = Path.Combine(options.CacheDirectory, UnpackManifest.FileName);
        var previous = UnpackManifest.TryRead(manifestPath);
        var nativeDir = Path.Combine(options.ToolsDirectory, "native");
        var usmapPath = Path.Combine(options.Ue4ssDirectory, "Mappings.usmap");
        var headersDir = Path.Combine(options.Ue4ssDirectory, "CXXHeaderDump");
        var hasUsmap = File.Exists(usmapPath);

        stdOut.WriteLine("[3/6] 掛載 pak 並檢查版本");
        using var serverReader = Wrap("掛載伺服器 pak", () => archiveReaderFactory(new ArchiveOpenOptions(Path.GetDirectoryName(server.Pak)!, null, nativeDir)));
        using var clientReader = Wrap("掛載用戶端 pak", () => archiveReaderFactory(new ArchiveOpenOptions(Path.GetDirectoryName(client.Pak)!, hasUsmap ? usmapPath : null, nativeDir)));
        var serverVersion = ReadProjectVersion(serverReader, "palServer", server.Pak);
        var clientVersion = ReadProjectVersion(clientReader, "palworld", client.Pak);
        if (!string.Equals(serverVersion, clientVersion, StringComparison.Ordinal))
        {
            throw new UnpackAbortException("版本檢查",
                $"用戶端與伺服器版本不一致，拒絕執行：palworld（{client.Pak}）ProjectVersion={clientVersion}，" +
                $"palServer（{server.Pak}）ProjectVersion={serverVersion}。請把兩者更新到同一版本後再執行。");
        }

        stdOut.WriteLine($"  遊戲版本：{serverVersion}（用戶端與伺服器一致）");

        stdOut.WriteLine("[4/6] 輸入檔指紋與 SHA-256");
        var inputs = new Dictionary<string, InputRecord>(StringComparer.Ordinal)
        {
            ["palworldPak"] = Fingerprint(client.Pak, clientVersion, null, previous, "palworldPak"),
            ["palworldExecutable"] = Fingerprint(client.Executable, clientVersion, ReadBuildTime(client), previous, "palworldExecutable"),
            ["palServerPak"] = Fingerprint(server.Pak, serverVersion, null, previous, "palServerPak"),
            ["palServerExecutable"] = Fingerprint(server.Executable, serverVersion, ReadBuildTime(server), previous, "palServerExecutable"),
        };

        stdOut.WriteLine("[5/6] 從 pak 匯出");
        var steps = new Dictionary<string, StepRecord>(StringComparer.Ordinal);
        var context = new StepContext(options, previous, steps);

        RunStep(context, ServerPakStep, "伺服器 pak：資料表、文字表與原始檔",
            Key(inputs["palServerPak"].Fingerprint, list.Server),
            Path.Combine(options.CacheDirectory, "server-pak"),
            list.Server.Packages.Count + list.Server.RawFiles.Count == 0 ? "清單沒有列出伺服器 pak 的路徑。" : null,
            output => ExportServer(serverReader, list.Server, output));

        RunStep(context, ClientTexturesStep, "用戶端 pak：貼圖（固定結構解析，不需 usmap）",
            Key(inputs["palworldPak"].Fingerprint, list.Client.Textures),
            Path.Combine(options.CacheDirectory, "client-pak", "textures"),
            list.Client.Textures.Count == 0 ? "清單沒有列出用戶端貼圖。" : null,
            output => ExportTextures(clientReader, list.Client.Textures, output));

        var usmapGuidance =
            $"缺少結構對照檔 {usmapPath}。這一步需要維護者在 Windows 上以 UE4SS 匯出 usmap（可行性報告 §7.3），" +
            $"再把 Mappings.usmap 放到上述位置後重新執行；其他步驟不受影響。";
        RunStep(context, ClientPackagesStep, "用戶端 pak：需 usmap 的套件",
            Key(inputs["palworldPak"].Fingerprint, list.Client.PackagesWithUsmap, hasUsmap ? FileFingerprint.Of(usmapPath, "usmap") : null),
            Path.Combine(options.CacheDirectory, "client-pak", "packages"),
            list.Client.PackagesWithUsmap.Count == 0 ? "清單沒有列出需 usmap 的用戶端套件。" : !hasUsmap ? usmapGuidance : null,
            output => ExportPackages(clientReader, list.Client.PackagesWithUsmap, output, "packages"));

        stdOut.WriteLine("[6/6] 反組譯指定函式（Ghidra 無介面模式）");
        RunDecompileStep(context, list.Decompile, inputs, serverVersion, client, server);

        steps[Ue4ssStep] = CheckUe4ss(usmapPath, headersDir);
        PrintStepLine(Ue4ssStep, steps[Ue4ssStep]);

        var manifest = new UnpackManifest(
            UnpackManifest.CurrentSchemaVersion,
            services.Clock().UtcDateTime.ToString("O"),
            serverVersion,
            paths.ToDictionary(kv => kv.Value.Spec.ConfigKey, kv => new GamePathRecord(kv.Value.Path, SourceName(kv.Value.Source))),
            inputs,
            options.ListPath,
            listSha,
            new Dictionary<string, string?>
            {
                ["ghidra"] = context.GhidraDescription,
                ["jdk"] = context.JdkDescription,
                ["usmap"] = hasUsmap ? usmapPath : null,
            },
            steps);
        manifest.Write(manifestPath);

        var failed = steps.Where(kv => kv.Value.Status == StepStatus.Failed).ToList();
        stdOut.WriteLine();
        stdOut.WriteLine($"清單檔：{manifestPath}");
        stdOut.WriteLine($"總耗時：{started.Elapsed.TotalSeconds:F1} 秒");
        foreach (var (name, step) in failed)
        {
            stdErr.WriteLine($"錯誤：[步驟 {name}] {step.Message}");
        }

        return failed.Count == 0 ? 0 : 1;
    }

    private (IReadOnlyDictionary<GameFolder, ResolvedGamePath> Paths, GameInstallFiles Client, GameInstallFiles Server) ResolveGamePaths(UnpackOptions options)
    {
        var paths = Wrap("遊戲路徑", () => GamePathResolver.Resolve(options.CliOptions, services.Environment, options.GamePathsConfigPath, options.RepoRoot));
        foreach (var resolved in paths.Values)
        {
            stdOut.WriteLine($"  {resolved.Spec.ConfigKey}: {resolved.Path}（{resolved.DescribeSource()}）");
        }

        var client = Wrap("遊戲路徑", () => GameInstallValidator.EnsureRequiredFiles(paths[GameFolder.Palworld], options.GamePathsConfigPath));
        var server = Wrap("遊戲路徑", () => GameInstallValidator.EnsureRequiredFiles(paths[GameFolder.PalServer], options.GamePathsConfigPath));

        var cache = Path.GetFullPath(options.CacheDirectory);
        foreach (var resolved in paths.Values)
        {
            if (IsSameOrUnder(cache, Path.GetFullPath(resolved.Path)))
            {
                throw new UnpackAbortException("寫入防護",
                    $"輸出目錄 {cache} 位於遊戲資料夾 {resolved.Spec.ConfigKey}（{resolved.Path}）之內。遊戲路徑一律唯讀，請改用其他 --cache-dir。");
            }
        }

        return (paths, client, server);
    }

    private static T Wrap<T>(string stage, Func<T> action)
    {
        try
        {
            return action();
        }
        catch (Exception ex) when (ex is GamePathException or UnpackListException or IOException or UnauthorizedAccessException
                                       or NativeLibraryVerificationException or HttpRequestException or InvalidDataException)
        {
            throw new UnpackAbortException(stage, ex.Message);
        }
    }

    private static string ReadProjectVersion(IAssetArchiveReader reader, string folder, string pak)
    {
        var path = reader.ListMountedFiles().FirstOrDefault(p =>
                       p.Equals(DefaultGameIni, StringComparison.OrdinalIgnoreCase) ||
                       p.EndsWith("/" + DefaultGameIni, StringComparison.OrdinalIgnoreCase))
                   ?? DefaultGameIni;
        var bytes = reader.ReadRawFile(path);
        var version = bytes is null
            ? null
            : Encoding.UTF8.GetString(bytes)
                .Split('\n')
                .Select(l => l.Trim())
                .Where(l => l.StartsWith("ProjectVersion=", StringComparison.OrdinalIgnoreCase))
                .Select(l => l["ProjectVersion=".Length..].Trim())
                .FirstOrDefault(v => v.Length > 0);
        return version ?? throw new UnpackAbortException("版本檢查",
            $"讀不到 {folder} 的版本：{pak} 中的 {DefaultGameIni} 沒有 ProjectVersion。無法確認用戶端與伺服器版本一致，拒絕執行。");
    }

    private InputRecord Fingerprint(string path, string version, string? buildTime, UnpackManifest? previous, string key)
    {
        var fingerprint = FileFingerprint.Of(path, version);
        if (previous?.Inputs.TryGetValue(key, out var old) == true &&
            old.Fingerprint == fingerprint &&
            string.Equals(old.Path, path, StringComparison.Ordinal) &&
            old.Sha256.Length == 64)
        {
            stdOut.WriteLine($"  {key}: 指紋未變，沿用 SHA-256 {old.Sha256[..16]}…");
            return old with { BuildTimeUtc = buildTime };
        }

        stdOut.WriteLine($"  {key}: 計算 SHA-256（{fingerprint.Size / 1024.0 / 1024.0:N0} MiB，網路共享上可能需要數分鐘）：{path}");
        var timer = Stopwatch.StartNew();
        var sha = services.Hasher.Sha256(path);
        stdOut.WriteLine($"    {sha}（{timer.Elapsed.TotalSeconds:F0} 秒）");
        return new InputRecord(path, fingerprint.Size, fingerprint.LastWriteTimeUtc, version, sha, buildTime);
    }

    private static string? ReadBuildTime(GameInstallFiles install)
    {
        var manifest = CaseInsensitivePath.Find(install.Root, ["Manifest_NonUFSFiles_Win64.txt"]);
        if (manifest is null)
        {
            return null;
        }

        var exeName = Path.GetFileName(install.Executable);
        foreach (var line in File.ReadLines(manifest))
        {
            var parts = line.Split('\t');
            if (parts.Length >= 2 && parts[0].Trim().Replace('\\', '/').EndsWith("/" + exeName, StringComparison.OrdinalIgnoreCase))
            {
                return parts[1].Trim();
            }
        }

        return null;
    }

    // ---- 步驟執行與快取 ----

    private sealed class StepContext(UnpackOptions options, UnpackManifest? previous, Dictionary<string, StepRecord> steps)
    {
        public UnpackOptions Options { get; } = options;
        public UnpackManifest? Previous { get; } = previous;
        public Dictionary<string, StepRecord> Steps { get; } = steps;
        public string? GhidraDescription { get; set; }
        public string? JdkDescription { get; set; }
    }

    private sealed record StepOutcome(Dictionary<string, int> Counts, List<string> Warnings, List<string> Failures, string? FailureMessage = null);

    private void RunStep(StepContext context, string name, string title, string cacheKey, string outputDir, string? skipReason, Func<string, StepOutcome> body)
    {
        stdOut.WriteLine($"  [{name}] {title}");
        if (skipReason is not null)
        {
            context.Steps[name] = new StepRecord(StepStatus.Skipped, null, null, new Dictionary<string, int>(), [], [], skipReason, null, null);
            PrintStepLine(name, context.Steps[name]);
            return;
        }

        if (TryReuse(context, name, cacheKey, outputDir) is { } cached)
        {
            context.Steps[name] = cached;
            PrintStepLine(name, cached);
            return;
        }

        var timer = Stopwatch.StartNew();
        StepOutcome outcome;
        try
        {
            ResetDirectory(context.Options.CacheDirectory, outputDir);
            outcome = body(outputDir);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or ToolNotFoundException or NativeLibraryVerificationException)
        {
            outcome = new StepOutcome(new(), [], [], ex.Message);
        }

        context.Steps[name] = Finish(outcome, cacheKey, outputDir, timer.Elapsed);
        PrintStepLine(name, context.Steps[name]);
    }

    private StepRecord Finish(StepOutcome outcome, string cacheKey, string outputDir, TimeSpan elapsed)
    {
        var failed = outcome.FailureMessage is not null;
        return new StepRecord(
            failed ? StepStatus.Failed : StepStatus.Completed,
            failed ? null : cacheKey,
            outputDir,
            outcome.Counts,
            outcome.Warnings,
            outcome.Failures,
            outcome.FailureMessage,
            Math.Round(elapsed.TotalSeconds, 1),
            services.Clock().UtcDateTime.ToString("O"));
    }

    private static StepRecord? TryReuse(StepContext context, string name, string cacheKey, string outputDir)
    {
        if (context.Options.Force ||
            context.Previous?.Steps.TryGetValue(name, out var old) != true ||
            old is null ||
            old.Status is not (StepStatus.Completed or StepStatus.Cached) ||
            old.CacheKey != cacheKey ||
            !Directory.Exists(outputDir))
        {
            return null;
        }

        return old with { Status = StepStatus.Cached };
    }

    private void PrintStepLine(string name, StepRecord step)
    {
        var counts = string.Join("、", step.Counts.Select(kv => $"{kv.Key} {kv.Value:N0}"));
        var text = step.Status switch
        {
            StepStatus.Cached => $"沿用快取（輸入與清單未變）：{counts}",
            StepStatus.Completed => $"完成（{step.DurationSeconds:F1} 秒）：{counts}",
            StepStatus.Skipped => $"略過：{step.Message}",
            _ => $"失敗：{step.Message}",
        };
        stdOut.WriteLine($"    → {text}");
        foreach (var warning in step.Warnings)
        {
            stdOut.WriteLine($"    警告：{warning}");
        }

        if (step.Failures.Count > 0)
        {
            stdOut.WriteLine($"    {step.Failures.Count} 筆失敗，前幾筆：");
            foreach (var failure in step.Failures.Take(5))
            {
                stdOut.WriteLine($"      {failure}");
            }
        }
    }

    private static void ResetDirectory(string cacheRoot, string dir)
    {
        var root = Path.GetFullPath(cacheRoot);
        var full = Path.GetFullPath(dir);
        if (!IsSameOrUnder(full, root) || full == root)
        {
            throw new IOException($"拒絕清除快取目錄之外的路徑：{full}");
        }

        if (Directory.Exists(full))
        {
            Directory.Delete(full, recursive: true);
        }

        Directory.CreateDirectory(full);
    }

    // ---- 各步驟的內容 ----

    private static IReadOnlyList<string> PackagePaths(IAssetArchiveReader reader) =>
        reader.ListMountedFiles()
            .Where(p => p.EndsWith(".uasset", StringComparison.OrdinalIgnoreCase) || p.EndsWith(".umap", StringComparison.OrdinalIgnoreCase))
            .Select(p => p[..p.LastIndexOf('.')])
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static List<string> Match(IReadOnlyList<string> candidates, IReadOnlyList<string> patterns, List<string> warnings)
    {
        var matched = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<string>();
        foreach (var raw in patterns)
        {
            var pattern = new PathPattern(raw);
            var hits = candidates.Where(pattern.IsMatch).ToList();
            if (hits.Count == 0)
            {
                warnings.Add($"清單項目沒有對應的檔案：{raw}");
            }

            foreach (var hit in hits.Where(matched.Add))
            {
                result.Add(hit);
            }
        }

        return result;
    }

    private static string OutputPath(string outputDir, string virtualPath, string extension)
    {
        var segments = virtualPath.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Where(s => s is not ("." or ".."))
            .ToArray();
        var path = Path.Combine([outputDir, .. segments]) + extension;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        return path;
    }

    private static StepOutcome ExportServer(IAssetArchiveReader reader, ServerSection section, string outputDir)
    {
        var outcome = ExportPackages(reader, section.Packages, outputDir, "packages");
        var files = reader.ListMountedFiles().ToList();
        var rawCount = 0;
        foreach (var path in Match(files, section.RawFiles, outcome.Warnings))
        {
            var bytes = reader.ReadRawFile(path);
            if (bytes is null)
            {
                outcome.Failures.Add($"{path}：讀不到檔案內容");
                continue;
            }

            File.WriteAllBytes(OutputPath(outputDir, path, string.Empty), bytes);
            rawCount++;
        }

        outcome.Counts["rawFiles"] = rawCount;
        return outcome;
    }

    private static StepOutcome ExportPackages(IAssetArchiveReader reader, IReadOnlyList<string> patterns, string outputDir, string countKey)
    {
        var warnings = new List<string>();
        var failures = new List<string>();
        var count = 0;
        foreach (var package in Match(PackagePaths(reader), patterns, warnings))
        {
            var result = reader.ExportPackageJson(package);
            if (!result.Succeeded || result.Json is null)
            {
                failures.Add($"{package}：{result.Error}");
                continue;
            }

            File.WriteAllText(OutputPath(outputDir, package, ".json"), result.Json, new UTF8Encoding(false));
            count++;
        }

        return new StepOutcome(new Dictionary<string, int> { [countKey] = count, ["failed"] = failures.Count }, warnings, failures);
    }

    private static StepOutcome ExportTextures(IAssetArchiveReader reader, IReadOnlyList<string> patterns, string outputDir)
    {
        var warnings = new List<string>();
        var failures = new List<string>();
        var textures = 0;
        var notTextures = 0;
        var formats = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var package in Match(PackagePaths(reader), patterns, warnings))
        {
            var uexp = reader.ReadRawFile(package + ".uexp");
            if (uexp is null)
            {
                failures.Add($"{package}：找不到 .uexp");
                continue;
            }

            try
            {
                var decoded = FixedLayoutTexture.Decode(uexp, () => reader.ReadRawFile(package + ".ubulk"));
                if (!decoded.IsTexture)
                {
                    notTextures++;
                    continue;
                }

                File.WriteAllBytes(OutputPath(outputDir, package, ".png"), decoded.Png);
                textures++;
                formats[decoded.Format!] = formats.GetValueOrDefault(decoded.Format!) + 1;
            }
            catch (InvalidDataException ex)
            {
                failures.Add($"{package}：{ex.Message}");
            }
        }

        var counts = new Dictionary<string, int> { ["textures"] = textures, ["notTextures"] = notTextures, ["failed"] = failures.Count };
        foreach (var (format, n) in formats.OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            counts[format] = n;
        }

        return new StepOutcome(counts, warnings, failures);
    }

    private void RunDecompileStep(
        StepContext context,
        DecompileSection section,
        IReadOnlyDictionary<string, InputRecord> inputs,
        string gameVersion,
        GameInstallFiles client,
        GameInstallFiles server)
    {
        var options = context.Options;
        string? skip = null;
        if (section.Functions.Count == 0)
        {
            skip = "清單沒有列出要反組譯的函式。";
        }
        else if (section.GameVersion is not null && !string.Equals(section.GameVersion, gameVersion, StringComparison.Ordinal))
        {
            skip = $"清單的函式位址是遊戲版本 {section.GameVersion} 的，目前遊戲是 {gameVersion}；位址可能已變。" +
                   "請依可行性報告 §5.2 的方法重新定位後更新清單的 decompile.functions 與 decompile.gameVersion。";
        }

        var script = ReadEmbeddedScript();
        var targets = section.Functions.GroupBy(f => f.Executable).OrderBy(g => g.Key).ToList();
        var keyParts = targets.Select(g => (object)new
        {
            target = g.Key.ToString(),
            exe = inputs[g.Key == UnpackExecutable.Server ? "palServerExecutable" : "palworldExecutable"].Fingerprint,
            functions = g.Select(f => f.Address).ToList(),
        }).ToList();

        GhidraInstall? ghidra = null;
        JdkInfo? jdk = null;
        string? toolError = null;
        if (skip is null)
        {
            try
            {
                ghidra = GhidraLocator.Resolve(options.GhidraDirectory, services.Environment, options.ToolsDirectory, services.Platform);
                jdk = JdkLocator.Resolve(options.JavaHome, services.Environment, services.Platform, ghidra.RequiredJavaMajor);
                context.GhidraDescription = $"{ghidra.Version}（{ghidra.Root}；{ghidra.Source}）";
                context.JdkDescription = $"{jdk.MajorVersion}（{jdk.Home}；{jdk.Source}）";
            }
            catch (ToolNotFoundException ex)
            {
                toolError = ex.Message;
            }
        }

        var cacheKey = Key(keyParts, Sha256Text(script), ghidra?.Version, section.Functions.Select(f => f.Name).ToList());
        var outputRoot = Path.Combine(options.CacheDirectory, "decompiled");

        RunStep(context, DecompileStep, "反組譯指定函式", cacheKey, outputRoot, skip, output =>
        {
            if (toolError is not null)
            {
                return new StepOutcome(new(), [], [], toolError);
            }

            var scriptDir = Path.Combine(options.CacheDirectory, "ghidra", "scripts");
            Directory.CreateDirectory(scriptDir);
            File.WriteAllText(Path.Combine(scriptDir, "DecompileSelected.java"), script, new UTF8Encoding(false));

            var counts = new Dictionary<string, int>();
            var failures = new List<string>();
            var total = 0;
            foreach (var group in targets)
            {
                var targetName = group.Key == UnpackExecutable.Server ? "server" : "client";
                var install = group.Key == UnpackExecutable.Server ? server : client;
                var input = inputs[group.Key == UnpackExecutable.Server ? "palServerExecutable" : "palworldExecutable"];
                var exeCopy = CopyExecutable(options.CacheDirectory, targetName, install.Executable, input.Sha256);

                var projectDir = Path.Combine(options.CacheDirectory, "ghidra", "projects", targetName);
                var marker = projectDir + ".imported-sha256";
                var import = !Directory.Exists(projectDir) || !File.Exists(marker) || File.ReadAllText(marker).Trim() != input.Sha256;
                if (import && Directory.Exists(projectDir))
                {
                    Directory.Delete(projectDir, recursive: true);
                }

                var outDir = Path.Combine(output, targetName);
                var addresses = group.Select(f => f.Address).ToList();
                stdOut.WriteLine($"    {targetName}：{(import ? "匯入執行檔並" : "沿用已匯入的專案，")}反組譯 {addresses.Count} 個函式（第一次匯入約需 1–2 分鐘）");
                var result = services.Ghidra.Run(new GhidraRunRequest(
                    ghidra!,
                    jdk!,
                    exeCopy,
                    projectDir,
                    Path.GetFileNameWithoutExtension(exeCopy),
                    import,
                    scriptDir,
                    "DecompileSelected.java",
                    outDir,
                    addresses,
                    Path.Combine(options.CacheDirectory, "ghidra"),
                    options.GhidraMaxMemory,
                    Path.Combine(options.CacheDirectory, "ghidra", "logs", $"{targetName}.log")));
                if (result.ExitCode != 0)
                {
                    return new StepOutcome(counts, [], failures,
                        $"Ghidra 對 {targetName} 執行失敗（結束碼 {result.ExitCode}）。記錄檔：{Path.Combine(options.CacheDirectory, "ghidra", "logs")}。最後輸出：\n{result.OutputTail}");
                }

                File.WriteAllText(marker, input.Sha256);
                var index = new List<object>();
                foreach (var function in group)
                {
                    var file = Path.Combine(outDir, function.Address + ".c");
                    if (File.Exists(file))
                    {
                        total++;
                        index.Add(new { function.Address, function.Name, file = Path.GetFileName(file) });
                    }
                    else
                    {
                        failures.Add($"{targetName} {function.Address}（{function.Name}）：沒有產出虛擬碼");
                    }
                }

                File.WriteAllText(Path.Combine(outDir, "index.json"), JsonSerializer.Serialize(index, JsonDefaults.PrettyUtf8) + "\n");
                counts[targetName] = group.Count() - failures.Count(f => f.StartsWith(targetName + " ", StringComparison.Ordinal));
            }

            counts["functions"] = total;
            counts["failed"] = failures.Count;
            return new StepOutcome(counts, [], failures,
                failures.Count > 0 ? $"{failures.Count} 個函式沒有產出虛擬碼，詳見 Ghidra 腳本記錄 {Path.Combine(options.CacheDirectory, "ghidra", "logs")}。" : null);
        });
    }

    private static string CopyExecutable(string cacheDir, string target, string source, string sha)
    {
        var dir = Path.Combine(cacheDir, "executables", target);
        Directory.CreateDirectory(dir);
        var destination = Path.Combine(dir, Path.GetFileName(source));
        var marker = destination + ".sha256";
        if (File.Exists(destination) && File.Exists(marker) && File.ReadAllText(marker).Trim() == sha)
        {
            return destination;
        }

        using (var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read, 4 * 1024 * 1024, FileOptions.SequentialScan))
        using (var output = File.Create(destination))
        {
            input.CopyTo(output, 4 * 1024 * 1024);
        }

        File.WriteAllText(marker, sha);
        return destination;
    }

    private static StepRecord CheckUe4ss(string usmapPath, string headersDir)
    {
        var counts = new Dictionary<string, int>
        {
            ["usmap"] = File.Exists(usmapPath) ? 1 : 0,
            ["headerFiles"] = Directory.Exists(headersDir) ? Directory.EnumerateFiles(headersDir, "*", SearchOption.AllDirectories).Count() : 0,
        };
        var missing = new List<string>();
        if (counts["usmap"] == 0)
        {
            missing.Add($"結構對照檔 {usmapPath}");
        }

        if (counts["headerFiles"] == 0)
        {
            missing.Add($"反射標頭檔資料夾 {headersDir}");
        }

        return missing.Count == 0
            ? new StepRecord(StepStatus.Completed, null, Path.GetDirectoryName(usmapPath), counts, [], [], "UE4SS 產出已就位（只讀取，不由本指令產生）。", null, null)
            : new StepRecord(StepStatus.Skipped, null, null, counts, [], [],
                $"尚未放入 UE4SS 產出：{string.Join("、", missing)}。需由維護者在 Windows 上以官方模組載入器啟用 UE4SS 匯出（可行性報告 §7.3），" +
                "再放到上述位置。缺少時只略過需要它們的步驟。", null, null);
    }

    private static string ReadEmbeddedScript()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("DecompileSelected.java")
            ?? throw new InvalidOperationException("找不到內嵌的 DecompileSelected.java。");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    // ---- 小工具 ----

    private static string Key(params object?[] parts) =>
        Sha256Text(StepVersion + JsonSerializer.Serialize(parts, JsonDefaults.PrettyUtf8));

    private static string Sha256Text(string text) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    private static bool IsSameOrUnder(string path, string root)
    {
        var comparison = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var normalizedRoot = Path.TrimEndingDirectorySeparator(root);
        var normalizedPath = Path.TrimEndingDirectorySeparator(path);
        return normalizedPath.Equals(normalizedRoot, comparison) ||
               normalizedPath.StartsWith(normalizedRoot + Path.DirectorySeparatorChar, comparison);
    }

    private static string SourceName(GamePathSource source) => source switch
    {
        GamePathSource.CliOption => "cliOption",
        GamePathSource.EnvironmentVariable => "environmentVariable",
        GamePathSource.ConfigFile => "configFile",
        _ => "default",
    };
}
