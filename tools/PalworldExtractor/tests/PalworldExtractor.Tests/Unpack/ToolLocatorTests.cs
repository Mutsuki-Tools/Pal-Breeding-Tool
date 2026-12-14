using System.Runtime.InteropServices;
using PalworldExtractor.Cli.Common;
using PalworldExtractor.Cli.Unpack;

namespace PalworldExtractor.Tests.Unpack;

public sealed class ToolLocatorTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"pal-tools-{Guid.NewGuid():N}");
    private static readonly PlatformInfo MacArm64 = new(OSPlatform.OSX, Architecture.Arm64, IsRosetta2Installed: true);
    private static readonly PlatformInfo WinX64 = new(OSPlatform.Windows, Architecture.X64, IsRosetta2Installed: true);

    public ToolLocatorTests() => Directory.CreateDirectory(_root);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string MakeJdk(string relative, string version)
    {
        var home = Path.Combine(_root, relative);
        Directory.CreateDirectory(Path.Combine(home, "bin"));
        File.WriteAllText(Path.Combine(home, "release"), $"IMPLEMENTOR=\"x\"\nJAVA_VERSION=\"{version}\"\n");
        return home;
    }

    private string MakeGhidra(string name, int javaMin = 25, params string[] decompilerOsDirs)
    {
        var root = Path.Combine(_root, "tools", name);
        Directory.CreateDirectory(Path.Combine(root, "support"));
        File.WriteAllText(Path.Combine(root, "support", "analyzeHeadless"), "#!/bin/sh");
        File.WriteAllText(Path.Combine(root, "support", "analyzeHeadless.bat"), "@echo off");
        Directory.CreateDirectory(Path.Combine(root, "Ghidra"));
        File.WriteAllText(Path.Combine(root, "Ghidra", "application.properties"), $"application.java.min={javaMin}\napplication.version={System.Text.RegularExpressions.Regex.Match(name, @"\d+\.\d+").Value}\n");
        foreach (var os in decompilerOsDirs)
        {
            var dir = Path.Combine(root, "Ghidra", "Features", "Decompiler", "os", os);
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, os.StartsWith("win") ? "decompile.exe" : "decompile"), "bin");
        }

        return root;
    }

    private static Func<string, string?> Env(Dictionary<string, string>? values = null) =>
        name => values is not null && values.TryGetValue(name, out var v) ? v : null;

    [Fact]
    public void Jdk_CliOptionWins_AndHomebrewKegLayoutIsNormalized()
    {
        var keg = Path.Combine(_root, "openjdk@25");
        var home = MakeJdk(Path.Combine("openjdk@25", "libexec", "openjdk.jdk", "Contents", "Home"), "25.0.5.1");
        var other = MakeJdk("env-jdk", "25.0.1");

        var jdk = JdkLocator.Resolve(keg, Env(new() { ["GHIDRA_JAVA_HOME"] = other }), MacArm64, minimumMajor: 25, platformCandidates: []);

        Assert.Equal(home, jdk.Home);
        Assert.Equal(25, jdk.MajorVersion);
        Assert.Contains("--java-home", jdk.Source);
    }

    [Fact]
    public void Jdk_TooOldJavaHomeIsSkipped_PlatformDefaultUsed()
    {
        var old = MakeJdk("jdk21", "21.0.2");
        var good = MakeJdk("jdk25", "25.0.5");

        var jdk = JdkLocator.Resolve(null, Env(new() { ["JAVA_HOME"] = old }), MacArm64, 25, platformCandidates: [good]);

        Assert.Equal(good, jdk.Home);
    }

    [Fact]
    public void Jdk_ExplicitChoiceTooOld_FailsInsteadOfFallingBack()
    {
        var old = MakeJdk("jdk21", "21.0.2");
        var good = MakeJdk("jdk25", "25.0.5");

        var ex = Assert.Throws<ToolNotFoundException>(() =>
            JdkLocator.Resolve(null, Env(new() { ["GHIDRA_JAVA_HOME"] = old }), MacArm64, 25, platformCandidates: [good]));

        Assert.Contains("GHIDRA_JAVA_HOME", ex.Message);
        Assert.Contains("21", ex.Message);
    }

    [Fact]
    public void Jdk_NothingFound_ListsWhatWasTriedAndHowToSet()
    {
        var ex = Assert.Throws<ToolNotFoundException>(() =>
            JdkLocator.Resolve(null, Env(), MacArm64, 25, platformCandidates: [Path.Combine(_root, "nope")]));

        Assert.Contains(Path.Combine(_root, "nope"), ex.Message);
        Assert.Contains("--java-home", ex.Message);
        Assert.Contains("GHIDRA_JAVA_HOME", ex.Message);
    }

    [Fact]
    public void Jdk_DefaultCandidates_DependOnPlatform()
    {
        Assert.Contains("/opt/homebrew/opt/openjdk@25", JdkLocator.DefaultCandidates(MacArm64, Env(), 25));
        Assert.Contains(JdkLocator.DefaultCandidates(WinX64, Env(new() { ["ProgramFiles"] = @"C:\Program Files" }), 25),
            c => c.Contains("Java", StringComparison.Ordinal));
    }

    [Fact]
    public void Ghidra_NewestInToolsDir_WithPlatformDecompilerAndHeadlessScript()
    {
        MakeGhidra("ghidra_11.4_PUBLIC", 21, "mac_arm_64");
        var newest = MakeGhidra("ghidra_12.2_PUBLIC", 25, "mac_arm_64", "win_x86_64");

        var ghidra = GhidraLocator.Resolve(null, Env(), Path.Combine(_root, "tools"), MacArm64);

        Assert.Equal(newest, ghidra.Root);
        Assert.Equal(25, ghidra.RequiredJavaMajor);
        Assert.Equal(Path.Combine(newest, "support", "analyzeHeadless"), ghidra.HeadlessLauncher);

        var onWindows = GhidraLocator.Resolve(null, Env(), Path.Combine(_root, "tools"), WinX64);
        Assert.EndsWith("analyzeHeadless.bat", onWindows.HeadlessLauncher);
    }

    [Fact]
    public void Ghidra_EnvironmentVariableBeatsToolsDir()
    {
        MakeGhidra("ghidra_12.2_PUBLIC", 25, "mac_arm_64");
        var custom = MakeGhidra("custom", 25, "mac_arm_64");

        var ghidra = GhidraLocator.Resolve(null, Env(new() { ["GHIDRA_INSTALL_DIR"] = custom }), Path.Combine(_root, "tools"), MacArm64);

        Assert.Equal(custom, ghidra.Root);
    }

    [Fact]
    public void Ghidra_MissingDecompilerForPlatform_ExplainsHowToBuildIt()
    {
        MakeGhidra("ghidra_12.2_PUBLIC", 25, "linux_x86_64", "win_x86_64");

        var ex = Assert.Throws<ToolNotFoundException>(() => GhidraLocator.Resolve(null, Env(), Path.Combine(_root, "tools"), MacArm64));

        Assert.Contains("mac_arm_64", ex.Message);
        Assert.Contains("make", ex.Message);
    }

    [Fact]
    public void Ghidra_NotInstalled_SaysWhereToPutIt()
    {
        var ex = Assert.Throws<ToolNotFoundException>(() => GhidraLocator.Resolve(null, Env(), Path.Combine(_root, "tools"), MacArm64));

        Assert.Contains("--ghidra-dir", ex.Message);
        Assert.Contains("GHIDRA_INSTALL_DIR", ex.Message);
    }
}

public sealed class GhidraHeadlessCommandTests
{
    private static GhidraRunRequest Request(bool import) => new(
        new GhidraInstall("/g", "/g/support/analyzeHeadless", 25, "12.2", "test"),
        new JdkInfo("/jdk", 25, "test"),
        "/cache/executables/server/PalServer-Win64-Shipping.exe",
        "/cache/ghidra/projects/server",
        "PalServer-Win64-Shipping",
        import,
        "/cache/ghidra/scripts",
        "DecompileSelected.java",
        "/cache/decompiled/server",
        ["0x142D1ACF0", "0x142D1BB40"],
        "/cache/ghidra",
        "8G",
        "/cache/ghidra/logs/server.log");

    [Fact]
    public void FirstRun_ImportsTheCopyWithoutAutoAnalysis()
    {
        var (args, _) = GhidraHeadlessRunner.BuildCommand(Request(import: true), "/usr/bin");

        Assert.Equal(["/cache/ghidra/projects/server", "PalServer-Win64-Shipping", "-import", "/cache/executables/server/PalServer-Win64-Shipping.exe", "-noanalysis"], args.Take(5));
        Assert.Equal(["-postScript", "DecompileSelected.java", "/cache/decompiled/server", "0x142D1ACF0", "0x142D1BB40"], args.Skip(7).Take(5));
    }

    [Fact]
    public void LaterRuns_ProcessTheExistingProgram()
    {
        var (args, _) = GhidraHeadlessRunner.BuildCommand(Request(import: false), "/usr/bin");

        Assert.Equal(["-process", "PalServer-Win64-Shipping.exe"], args.Skip(2).Take(2));
        Assert.DoesNotContain("-import", args);
    }

    [Fact]
    public void Environment_PutsJdkFirstAndGhidraDirsUnderCache()
    {
        var (_, env) = GhidraHeadlessRunner.BuildCommand(Request(import: true), "/usr/bin");

        Assert.Equal("/jdk", env["JAVA_HOME"]);
        Assert.StartsWith(Path.Combine("/jdk", "bin") + Path.PathSeparator, env["PATH"]);
        Assert.Equal("8G", env["GHIDRA_HEADLESS_MAXMEM"]);
        Assert.Contains($"-Dapplication.settingsdir={Path.Combine("/cache/ghidra", "settings")}", env["GHIDRA_HEADLESS_JAVA_OPTIONS"]);
    }
}

public sealed class GhidraProjectPathTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"pal-gpp-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public void PathWithoutDotElements_IsUsedAsIs()
    {
        var dir = Path.Combine(_root, "cache", "ghidra", "projects", "server");
        Directory.CreateDirectory(dir);

        Assert.Equal(dir, GhidraProjectPath.ForGhidra(dir, Path.Combine(_root, "tmp")));
    }

    [Fact]
    public void PathUnderDotCache_GetsADotFreeLinkToTheSameDirectory()
    {
        var dir = Path.Combine(_root, ".cache", "ghidra", "projects", "server");
        Directory.CreateDirectory(dir);

        var alias = GhidraProjectPath.ForGhidra(dir, Path.Combine(_root, "tmp"));
        var again = GhidraProjectPath.ForGhidra(dir, Path.Combine(_root, "tmp"));

        Assert.Equal(alias, again);
        Assert.DoesNotContain(alias.Split(Path.DirectorySeparatorChar), e => e.StartsWith('.'));
        File.WriteAllText(Path.Combine(alias, "probe.txt"), "x");
        Assert.True(File.Exists(Path.Combine(dir, "probe.txt")));
    }
}
