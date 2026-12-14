using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using PalworldExtractor.Cli.Common;

namespace PalworldExtractor.Cli.Unpack;

public sealed class ToolNotFoundException(string message) : Exception(message);

public sealed record JdkInfo(string Home, int MajorVersion, string Source);

/// <summary>
/// 找 Ghidra 用的 JDK：CLI 選項 <c>--java-home</c> &gt; 環境變數 <c>GHIDRA_JAVA_HOME</c> &gt; <c>JAVA_HOME</c> &gt; 平台預設位置。
/// 以 JDK 的 <c>release</c> 檔判斷主版本；明確指定（前兩者）卻不合格時直接失敗，不默默改用別的。
/// </summary>
public static class JdkLocator
{
    public const string CliOption = "--java-home";
    public const string EnvironmentVariable = "GHIDRA_JAVA_HOME";

    public static JdkInfo Resolve(
        string? cliJavaHome,
        Func<string, string?> environment,
        PlatformInfo platform,
        int minimumMajor,
        IEnumerable<string>? platformCandidates = null)
    {
        var tried = new List<string>();

        foreach (var (value, source, explicitChoice) in new[]
                 {
                     (cliJavaHome, $"CLI 選項 {CliOption}", true),
                     (environment(EnvironmentVariable), $"環境變數 {EnvironmentVariable}", true),
                     (environment("JAVA_HOME"), "環境變數 JAVA_HOME", false),
                 })
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            var result = Inspect(value, source, minimumMajor, out var problem);
            if (result is not null)
            {
                return result;
            }

            if (explicitChoice)
            {
                throw new ToolNotFoundException($"{source} 指定的 JDK 不能用：{problem}（Ghidra 需要 JDK {minimumMajor} 以上）。");
            }

            tried.Add($"{value}（{source}）：{problem}");
        }

        foreach (var candidate in platformCandidates ?? DefaultCandidates(platform, environment, minimumMajor))
        {
            var result = Inspect(candidate, "平台預設位置", minimumMajor, out var problem);
            if (result is not null)
            {
                return result;
            }

            tried.Add($"{candidate}：{problem}");
        }

        throw new ToolNotFoundException(
            $"找不到 JDK {minimumMajor} 以上（Ghidra 需要）。已嘗試：\n  " + string.Join("\n  ", tried.DefaultIfEmpty("(無)")) +
            $"\n請以 CLI 選項 {CliOption} <dir> 或環境變數 {EnvironmentVariable} 指定 JDK 根目錄。");
    }

    public static IReadOnlyList<string> DefaultCandidates(PlatformInfo platform, Func<string, string?> environment, int minimumMajor)
    {
        var candidates = new List<string>();
        if (platform.IsMacOs)
        {
            candidates.Add($"/opt/homebrew/opt/openjdk@{minimumMajor}");
            candidates.Add($"/usr/local/opt/openjdk@{minimumMajor}");
            candidates.Add("/opt/homebrew/opt/openjdk");
            candidates.Add("/usr/local/opt/openjdk");
            candidates.AddRange(SubdirectoriesNewestFirst("/Library/Java/JavaVirtualMachines"));
        }
        else if (platform.IsWindows)
        {
            var programFiles = environment("ProgramFiles") ?? @"C:\Program Files";
            foreach (var vendor in new[] { "Java", "Eclipse Adoptium", "Microsoft", "Zulu" })
            {
                var dir = Path.Combine(programFiles, vendor);
                candidates.Add(dir);
                candidates.AddRange(SubdirectoriesNewestFirst(dir));
            }
        }
        else
        {
            candidates.AddRange(SubdirectoriesNewestFirst("/usr/lib/jvm"));
        }

        return candidates;
    }

    private static IEnumerable<string> SubdirectoriesNewestFirst(string dir) =>
        Directory.Exists(dir)
            ? Directory.EnumerateDirectories(dir).OrderByDescending(d => d, StringComparer.OrdinalIgnoreCase)
            : [];

    private static JdkInfo? Inspect(string path, string source, int minimumMajor, out string problem)
    {
        foreach (var home in new[]
                 {
                     path,
                     Path.Combine(path, "Contents", "Home"),
                     Path.Combine(path, "libexec", "openjdk.jdk", "Contents", "Home"),
                 })
        {
            var release = Path.Combine(home, "release");
            if (!File.Exists(release))
            {
                continue;
            }

            var major = ReadMajorVersion(release);
            if (major is null)
            {
                problem = $"{release} 沒有 JAVA_VERSION";
                return null;
            }

            if (major < minimumMajor)
            {
                problem = $"版本 {major} 太舊";
                return null;
            }

            problem = string.Empty;
            return new JdkInfo(Path.GetFullPath(home), major.Value, source);
        }

        problem = Directory.Exists(path) ? "不是 JDK 根目錄（找不到 release 檔）" : "資料夾不存在";
        return null;
    }

    private static int? ReadMajorVersion(string releaseFile)
    {
        foreach (var line in File.ReadLines(releaseFile))
        {
            var match = Regex.Match(line, "^JAVA_VERSION=\"?(\\d+)(?:\\.(\\d+))?");
            if (match.Success)
            {
                var first = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
                // 舊式「1.8.0」寫法的主版本在第二段
                return first == 1 && match.Groups[2].Success ? int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture) : first;
            }
        }

        return null;
    }
}

public sealed record GhidraInstall(string Root, string HeadlessLauncher, int RequiredJavaMajor, string Version, string Source);

/// <summary>
/// 找 Ghidra：CLI 選項 <c>--ghidra-dir</c> &gt; 環境變數 <c>GHIDRA_INSTALL_DIR</c> &gt; 工具目錄（預設 <c>.extractor/</c>）中版本最新的 <c>ghidra_*</c>。
/// 並確認目前平台的反組譯器原生檔存在（官方發行包沒有 macOS 的版本，需自行編譯）。
/// </summary>
public static class GhidraLocator
{
    public const string CliOption = "--ghidra-dir";
    public const string EnvironmentVariable = "GHIDRA_INSTALL_DIR";

    public static GhidraInstall Resolve(string? cliDir, Func<string, string?> environment, string toolsDir, PlatformInfo platform)
    {
        string root;
        string source;
        if (!string.IsNullOrWhiteSpace(cliDir))
        {
            (root, source) = (Path.GetFullPath(cliDir), $"CLI 選項 {CliOption}");
        }
        else if (environment(EnvironmentVariable) is { } envDir && !string.IsNullOrWhiteSpace(envDir))
        {
            (root, source) = (Path.GetFullPath(envDir), $"環境變數 {EnvironmentVariable}");
        }
        else
        {
            var found = Directory.Exists(toolsDir)
                ? Directory.EnumerateDirectories(toolsDir, "ghidra_*")
                    .Where(d => File.Exists(Path.Combine(d, "Ghidra", "application.properties")))
                    .OrderByDescending(d => ParseVersion(ReadProperty(d, "application.version")))
                    .FirstOrDefault()
                : null;
            if (found is null)
            {
                throw new ToolNotFoundException(
                    $"找不到 Ghidra：{toolsDir} 底下沒有 ghidra_* 安裝目錄。請把官方 Ghidra 解壓到該處，或以 CLI 選項 {CliOption} <dir>、環境變數 {EnvironmentVariable} 指定。");
            }

            (root, source) = (found, $"工具目錄 {toolsDir}");
        }

        var launcher = Path.Combine(root, "support", platform.IsWindows ? "analyzeHeadless.bat" : "analyzeHeadless");
        if (!File.Exists(launcher))
        {
            throw new ToolNotFoundException($"{source} 指向的 {root} 不是 Ghidra 安裝目錄（找不到 {launcher}）。");
        }

        var javaMin = int.TryParse(ReadProperty(root, "application.java.min"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var m) ? m : 21;
        var osDir = DecompilerOsDirectory(platform);
        var decompiler = Path.Combine(root, "Ghidra", "Features", "Decompiler", "os", osDir, platform.IsWindows ? "decompile.exe" : "decompile");
        if (!File.Exists(decompiler))
        {
            throw new ToolNotFoundException(
                $"Ghidra 缺少本平台的反組譯器原生檔：{decompiler}。官方發行包只附 linux_x86_64 與 win_x86_64。" +
                $"macOS 可用 Xcode 命令列工具從 Ghidra 附帶的原始碼編譯（不需下載）：" +
                $"複製 Ghidra/Features/Decompiler/src/decompile/cpp 到暫存資料夾，執行 make ghidra_opt 'ARCH_TYPE=-arch {(platform.ProcessArchitecture == Architecture.Arm64 ? "arm64" : "x86_64")}'，" +
                $"再把產出的 ghidra_opt 複製成 {decompiler}（詳見 tools/PalworldExtractor/README.md）。");
        }

        return new GhidraInstall(root, launcher, javaMin, ReadProperty(root, "application.version") ?? "?", source);
    }

    public static string DecompilerOsDirectory(PlatformInfo platform)
    {
        var arm = platform.ProcessArchitecture == Architecture.Arm64;
        if (platform.IsMacOs)
        {
            return arm ? "mac_arm_64" : "mac_x86_64";
        }

        if (platform.IsWindows)
        {
            return arm ? "win_arm_64" : "win_x86_64";
        }

        return arm ? "linux_arm_64" : "linux_x86_64";
    }

    private static string? ReadProperty(string root, string key)
    {
        var file = Path.Combine(root, "Ghidra", "application.properties");
        if (!File.Exists(file))
        {
            return null;
        }

        return File.ReadLines(file)
            .Select(l => l.Split('=', 2))
            .Where(p => p.Length == 2 && p[0].Trim() == key)
            .Select(p => p[1].Trim())
            .FirstOrDefault();
    }

    private static Version ParseVersion(string? text) =>
        Version.TryParse(text, out var v) ? v : new Version(0, 0);
}
