using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using PalworldExtractor.Cli.Common;
using PalworldExtractor.Cli.Steam;

namespace PalworldExtractor.Cli.Probe;

public sealed record CommandResult(int ExitCode, string Output);

public interface ICommandRunner
{
    CommandResult Run(string fileName, IReadOnlyList<string> arguments, string workingDirectory);
}

public sealed class ProcessCommandRunner : ICommandRunner
{
    public CommandResult Run(string fileName, IReadOnlyList<string> arguments, string workingDirectory)
    {
        var psi = new ProcessStartInfo(fileName)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            WorkingDirectory = workingDirectory,
        };
        foreach (var arg in arguments)
        {
            psi.ArgumentList.Add(arg);
        }

        using var process = Process.Start(psi) ?? throw new InvalidOperationException($"無法啟動 {fileName}");
        var stderr = process.StandardError.ReadToEndAsync();
        var stdout = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return new CommandResult(process.ExitCode, (stdout + stderr.GetAwaiter().GetResult()).Trim());
    }
}

public sealed record OodleBuildPlan(IReadOnlyList<string> ArchitectureFlags, string LibraryFileName);

/// <summary>
/// macOS 用的 Oodle：WorkingRobot/OodleUE 的發布版沒有 macOS 建置（clang-* 是 Linux ELF），
/// 維護者 2026-12-14 決定改為在本機從原始碼編譯。只從核准的 tag 下載兩個原始碼檔（Oodle Data 原始碼 zip 與倉庫附的修補檔），
/// 核對寫死的 SHA-256 後，以 Xcode 命令列工具的 clang 編成 dylib。不下載任何可執行檔，也不用上游的 CMake（它會另外 clone smake）。
/// 編譯參數照上游 build/data/Build.cmake：base/、core/ 頂層的 .c／.cpp，C++20，OODLE_BUILDING_DLL、OODLE_BUILDING_DATA。
/// </summary>
public sealed class OodleSourceBuilder(Func<string, byte[]> download, ICommandRunner runner, IReadOnlyDictionary<string, string>? pinnedSha256 = null)
{
    public const string Tag = "2026-06-04-1357";
    public const string OodleVersion = "2.9.16";
    public const string SourceZipName = "oodle2_src_for_unreal_data_2.9.16.zip";
    public const string PatchName = "data.patch";
    private const string RawBaseUrl = "https://raw.githubusercontent.com/WorkingRobot/OodleUE/" + Tag;

    public static IReadOnlyDictionary<string, string> SourceUrls { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [SourceZipName] = $"{RawBaseUrl}/Engine/Source/Runtime/OodleDataCompression/Sdks/{OodleVersion}/src/{SourceZipName}",
        [PatchName] = $"{RawBaseUrl}/build/{PatchName}",
    };

    public static IReadOnlyDictionary<string, string> PinnedSha256 { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [SourceZipName] = "5991f37962082f8d716dfd81b94d44e12813ba5ee288e07b6537fcd15196e0d4",
        [PatchName] = "b36804effdeb4ed2c7d033f377efbc448dd8a11a064563aa4c0838eebad0f4ff",
    };

    private readonly IReadOnlyDictionary<string, string> _pinned = pinnedSha256 ?? PinnedSha256;

    private sealed record VerificationRecord(string Origin, string Tag, IReadOnlyDictionary<string, string> SourceSha256, string LibrarySha256, IReadOnlyList<string> ArchitectureFlags);

    public static OodleBuildPlan? PlanFor(PlatformInfo platform)
    {
        if (!platform.IsMacOs)
        {
            return null;
        }

        return platform.ProcessArchitecture == Architecture.Arm64
            ? new OodleBuildPlan(["-arch", "arm64", "-march=armv8.3-a+dotprod"], "liboodle-data-shared.dylib")
            : new OodleBuildPlan(["-arch", "x86_64", "-mavx2"], "liboodle-data-shared.dylib");
    }

    public string Ensure(string nativeLibDir, PlatformInfo platform)
    {
        var plan = PlanFor(platform) ?? throw new PlatformNotSupportedException("只有 macOS 從原始碼建置 Oodle；其他平台使用發布版二進位。");
        var libraryPath = Path.Combine(nativeLibDir, plan.LibraryFileName);
        var recordPath = libraryPath + ".verified.json";
        if (IsVerified(libraryPath, recordPath, plan))
        {
            return libraryPath;
        }

        // 1. 下載並核對兩個原始碼檔；任何一個不符就停，不寫入也不建置。
        var sources = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (var (name, url) in SourceUrls)
        {
            var bytes = download(url);
            var actual = Convert.ToHexStringLower(SHA256.HashData(bytes));
            if (!_pinned.TryGetValue(name, out var expected) || !string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase))
            {
                throw new NativeLibraryVerificationException(
                    $"Oodle 原始碼檔 {name} 的 SHA-256 不符，拒絕建置：{url}\n  預期：{expected ?? "(未固定)"}\n  實際：{actual}\n" +
                    "  可能是下載損毀或倉庫內容被改動。請先確認來源，再決定是否更新程式中的固定雜湊。");
            }

            sources[name] = bytes;
        }

        // 2. 解壓、套用修補檔。
        var workRoot = Path.Combine(nativeLibDir, "oodle-src", Tag);
        if (Directory.Exists(workRoot))
        {
            Directory.Delete(workRoot, recursive: true);
        }

        var extractDir = Path.Combine(workRoot, "src");
        Directory.CreateDirectory(extractDir);
        File.WriteAllBytes(Path.Combine(workRoot, SourceZipName), sources[SourceZipName]);
        File.WriteAllBytes(Path.Combine(workRoot, PatchName), sources[PatchName]);
        ZipFile.ExtractToDirectory(Path.Combine(workRoot, SourceZipName), extractDir);
        var oodleRoot = Path.Combine(extractDir, "oodle2");
        if (!Directory.Exists(Path.Combine(oodleRoot, "core")))
        {
            throw new NativeLibraryVerificationException($"{SourceZipName} 中找不到 oodle2/core，原始碼不完整。");
        }

        Check(runner.Run("git", ["apply", "--no-index", "--ignore-space-change", "--whitespace=fix", Path.Combine(workRoot, PatchName)], oodleRoot),
            $"套用 {PatchName}");

        // 3. 編譯 base/、core/ 頂層的 .c／.cpp（子資料夾的檔案由頂層檔案 #include）。
        var objDir = Path.Combine(workRoot, "obj");
        Directory.CreateDirectory(objDir);
        var common = new List<string>(plan.ArchitectureFlags)
        {
            "-O2", "-fPIC", "-fvisibility=hidden", "-w", "-DNDEBUG",
            "-DOODLE_BUILDING_DLL", "-DOODLE_BUILDING_DATA",
            "-I" + Path.Combine(oodleRoot, "core"),
            "-I" + Path.Combine(oodleRoot, "core", "public"),
            "-I" + Path.Combine(oodleRoot, "base"),
        };
        var sourcesToCompile = new[] { "base", "core" }
            .SelectMany(d => Directory.EnumerateFiles(Path.Combine(oodleRoot, d)))
            .Where(f => f.EndsWith(".cpp", StringComparison.Ordinal) || f.EndsWith(".c", StringComparison.Ordinal))
            .OrderBy(f => f, StringComparer.Ordinal)
            .ToList();
        var objects = new string[sourcesToCompile.Count];
        var errors = new System.Collections.Concurrent.ConcurrentBag<string>();
        Parallel.For(0, sourcesToCompile.Count, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, i =>
        {
            var source = sourcesToCompile[i];
            var isC = source.EndsWith(".c", StringComparison.Ordinal);
            var obj = Path.Combine(objDir, Path.GetRelativePath(oodleRoot, source).Replace(Path.DirectorySeparatorChar, '_') + ".o");
            var args = new List<string> { isC ? "-std=c11" : "-std=c++20" };
            args.AddRange(common);
            args.AddRange(["-c", source, "-o", obj]);
            var result = runner.Run(isC ? "clang" : "clang++", args, oodleRoot);
            if (result.ExitCode != 0)
            {
                errors.Add($"{Path.GetRelativePath(oodleRoot, source)}：{Tail(result.Output)}");
            }

            objects[i] = obj;
        });
        if (!errors.IsEmpty)
        {
            throw new NativeLibraryVerificationException("編譯 Oodle 原始碼失敗：\n  " + string.Join("\n  ", errors.Order()));
        }

        // 4. 連結成動態函式庫，寫驗證紀錄。
        var tempLibrary = Path.Combine(workRoot, plan.LibraryFileName);
        var linkArgs = new List<string>(plan.ArchitectureFlags.Where(f => !f.StartsWith("-m", StringComparison.Ordinal)))
        {
            "-dynamiclib", "-install_name", "@rpath/" + plan.LibraryFileName, "-o", tempLibrary,
        };
        linkArgs.AddRange(objects);
        Check(runner.Run("clang++", linkArgs, workRoot), "連結 Oodle 動態函式庫");

        Directory.CreateDirectory(nativeLibDir);
        File.Copy(tempLibrary, libraryPath, overwrite: true);
        var record = new VerificationRecord(
            "built-from-source",
            Tag,
            sources.ToDictionary(kv => kv.Key, kv => Convert.ToHexStringLower(SHA256.HashData(kv.Value))),
            HashFile(libraryPath),
            plan.ArchitectureFlags);
        File.WriteAllText(recordPath, JsonSerializer.Serialize(record, JsonDefaults.PrettyUtf8));
        return libraryPath;
    }

    private bool IsVerified(string libraryPath, string recordPath, OodleBuildPlan plan)
    {
        if (!File.Exists(libraryPath) || !File.Exists(recordPath))
        {
            return false;
        }

        try
        {
            var record = JsonSerializer.Deserialize<VerificationRecord>(File.ReadAllText(recordPath), JsonDefaults.PrettyUtf8);
            return record is not null &&
                   record.Origin == "built-from-source" &&
                   record.Tag == Tag &&
                   record.ArchitectureFlags.SequenceEqual(plan.ArchitectureFlags) &&
                   _pinned.All(kv => record.SourceSha256.TryGetValue(kv.Key, out var v) && string.Equals(v, kv.Value, StringComparison.OrdinalIgnoreCase)) &&
                   string.Equals(record.LibrarySha256, HashFile(libraryPath), StringComparison.OrdinalIgnoreCase);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static void Check(CommandResult result, string step)
    {
        if (result.ExitCode != 0)
        {
            throw new NativeLibraryVerificationException($"{step}失敗（結束碼 {result.ExitCode}）：{Tail(result.Output)}");
        }
    }

    private static string Tail(string output) =>
        output.Length <= 800 ? output : "…" + output[^800..];

    private static string HashFile(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }
}
