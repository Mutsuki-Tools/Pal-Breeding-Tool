using System.Diagnostics;
using System.Security.Cryptography;
using PalworldExtractor.Cli.Steam;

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

        var (args, env) = BuildCommand(request, Environment.GetEnvironmentVariable("PATH"));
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
