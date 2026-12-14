using System.Diagnostics;
using System.Security.Cryptography;
using PalworldExtractor.Cli.Common;

namespace PalworldExtractor.Cli.Unpack;

public interface IFileHasher
{
    string Sha256(string path);
}

/// <summary>以唯讀、循序方式串流計算 SHA-256；遊戲檔案可能在網路共享上，只在指紋改變時呼叫。</summary>
public sealed class FileSha256Hasher : IFileHasher
{
    public string Sha256(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4 * 1024 * 1024, FileOptions.SequentialScan);
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }
}

public sealed record GhidraRunRequest(
    GhidraInstall Ghidra,
    JdkInfo Jdk,
    string ExecutablePath,
    string ProjectDirectory,
    string ProjectName,
    bool Import,
    string ScriptDirectory,
    string ScriptName,
    string OutputDirectory,
    IReadOnlyList<string> Addresses,
    string WorkDirectory,
    string MaxMemory,
    string LogPath);

public sealed record GhidraRunResult(int ExitCode, string OutputTail);

public interface IGhidraRunner
{
    GhidraRunResult Run(GhidraRunRequest request);
}

/// <summary>
/// Ghidra 的專案位置不接受以「.」開頭的路徑元素（macOS 實測：<c>Path element starting with '.' is not permitted</c>），
/// 而專案要放在 <c>.cache/</c>。遇到這種路徑時，在系統暫存區建一個不含「.」元素的符號連結指向它，專案實體仍在 <c>.cache/</c>。
/// </summary>
public static class GhidraProjectPath
{
    public static string ForGhidra(string projectDirectory, string tempRoot)
    {
        var full = Path.GetFullPath(projectDirectory);
        if (!HasDotElement(full))
        {
            return full;
        }

        var aliasRoot = Path.Combine(Path.GetFullPath(tempRoot), "palworld-extractor-ghidra");
        if (HasDotElement(aliasRoot))
        {
            throw new IOException($"Ghidra 專案路徑 {full} 含有以「.」開頭的資料夾，暫存區 {aliasRoot} 也是，無法建立替代路徑。");
        }

        Directory.CreateDirectory(aliasRoot);
        var alias = Path.Combine(aliasRoot, Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(full)))[..16]);
        var info = new DirectoryInfo(alias);
        if (info.LinkTarget is { } target && Path.GetFullPath(target) == full)
        {
            return alias;
        }

        if (info.Exists || info.LinkTarget is not null)
        {
            info.Delete();
        }

        Directory.CreateSymbolicLink(alias, full);
        return alias;
    }

    private static bool HasDotElement(string path) =>
        path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .Any(e => e.StartsWith('.') && e is not ("." or ".."));
}

/// <summary>以 Ghidra 無介面模式（analyzeHeadless）只反組譯指定函式，不跑自動分析（可行性報告 §6.2）。</summary>
public sealed class GhidraHeadlessRunner : IGhidraRunner
{
    public static (IReadOnlyList<string> Arguments, IReadOnlyDictionary<string, string> Environment) BuildCommand(GhidraRunRequest request, string? currentPath)
    {
        var args = new List<string> { request.ProjectDirectory, request.ProjectName };
        if (request.Import)
        {
            args.AddRange(["-import", request.ExecutablePath]);
        }
        else
        {
            args.AddRange(["-process", Path.GetFileName(request.ExecutablePath)]);
        }

        args.AddRange(["-noanalysis", "-scriptPath", request.ScriptDirectory, "-postScript", request.ScriptName, request.OutputDirectory]);
        args.AddRange(request.Addresses);
        args.AddRange(["-log", request.LogPath, "-scriptlog", Path.ChangeExtension(request.LogPath, ".script.log")]);

        var settings = Path.Combine(request.WorkDirectory, "settings");
        var cache = Path.Combine(request.WorkDirectory, "cache");
        var temp = Path.Combine(request.WorkDirectory, "temp");
        var env = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["JAVA_HOME"] = request.Jdk.Home,
            ["PATH"] = Path.Combine(request.Jdk.Home, "bin") + Path.PathSeparator + (currentPath ?? string.Empty),
            ["GHIDRA_HEADLESS_MAXMEM"] = request.MaxMemory,
            // 把 Ghidra 的設定、快取、暫存都放在 .cache/ghidra/ 底下（報告 §6.4 第 1 項）
            ["GHIDRA_HEADLESS_JAVA_OPTIONS"] = $"-Dapplication.settingsdir={settings} -Dapplication.cachedir={cache} -Dapplication.tempdir={temp}",
        };
        return (args, env);
    }

    public GhidraRunResult Run(GhidraRunRequest request)
    {
        foreach (var sub in new[] { "settings", "cache", "temp" })
        {
            Directory.CreateDirectory(Path.Combine(request.WorkDirectory, sub));
        }

        Directory.CreateDirectory(request.ProjectDirectory);
        Directory.CreateDirectory(request.OutputDirectory);
        Directory.CreateDirectory(Path.GetDirectoryName(request.LogPath)!);

        var projectAlias = GhidraProjectPath.ForGhidra(request.ProjectDirectory, Path.GetTempPath());
        var (args, env) = BuildCommand(request with { ProjectDirectory = projectAlias }, Environment.GetEnvironmentVariable("PATH"));
        var psi = new ProcessStartInfo(request.Ghidra.HeadlessLauncher)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            UseShellExecute = false,
            WorkingDirectory = request.WorkDirectory,
        };
        foreach (var arg in args)
        {
            psi.ArgumentList.Add(arg);
        }

        foreach (var (key, value) in env)
        {
            psi.Environment[key] = value;
        }

        var tail = new Queue<string>();
        void Collect(string? line)
        {
            if (line is null)
            {
                return;
            }

            lock (tail)
            {
                tail.Enqueue(line);
                while (tail.Count > 40)
                {
                    tail.Dequeue();
                }
            }
        }

        using var process = new Process { StartInfo = psi };
        process.OutputDataReceived += (_, e) => Collect(e.Data);
        process.ErrorDataReceived += (_, e) => Collect(e.Data);
        process.Start();
        process.StandardInput.Close();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        process.WaitForExit();
        lock (tail)
        {
            return new GhidraRunResult(process.ExitCode, string.Join("\n", tail));
        }
    }
}

/// <summary><c>unpack</c> 指令的外部依賴；測試以假實作替換，不需遊戲檔案、網路或 Ghidra。</summary>
public sealed record UnpackServices(
    IFileHasher Hasher,
    IGhidraRunner Ghidra,
    Func<string, string?> Environment,
    PlatformInfo Platform,
    Func<DateTimeOffset> Clock)
{
    public static UnpackServices CreateDefault() => new(
        new FileSha256Hasher(),
        new GhidraHeadlessRunner(),
        System.Environment.GetEnvironmentVariable,
        PlatformInfo.DetectCurrent(),
        () => DateTimeOffset.UtcNow);
}
