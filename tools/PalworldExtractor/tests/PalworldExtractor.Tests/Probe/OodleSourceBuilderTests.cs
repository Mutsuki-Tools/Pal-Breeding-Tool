using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using PalworldExtractor.Cli.Probe;
using PalworldExtractor.Cli.Common;

namespace PalworldExtractor.Tests.Probe;

public sealed class OodleSourceBuilderTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), $"oodle-src-{Guid.NewGuid():N}");
    private static readonly PlatformInfo MacArm64 = new(OSPlatform.OSX, Architecture.Arm64, IsRosetta2Installed: true);
    private static readonly PlatformInfo MacX64 = new(OSPlatform.OSX, Architecture.X64, IsRosetta2Installed: true);
    private static readonly PlatformInfo WinX64 = new(OSPlatform.Windows, Architecture.X64, IsRosetta2Installed: true);
    private static readonly PlatformInfo LinuxX64 = new(OSPlatform.Linux, Architecture.X64, IsRosetta2Installed: true);

    private readonly byte[] _zip = MakeSourceZip();
    private readonly byte[] _patch = Encoding.UTF8.GetBytes("--- a/core/b.c\n+++ b/core/b.c\n");
    private readonly FakeRunner _runner = new();
    private readonly List<string> _downloads = [];

    public void Dispose()
    {
        if (Directory.Exists(_dir))
        {
            Directory.Delete(_dir, recursive: true);
        }
    }

    private static byte[] MakeSourceZip()
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var name in new[] { "oodle2/base/a.cpp", "oodle2/core/b.c", "oodle2/core/templates/t.cpp", "oodle2/core/x.a64.S", "oodle2/core/h.h" })
            {
                using var w = new StreamWriter(zip.CreateEntry(name).Open());
                w.Write("// " + name);
            }
        }

        return ms.ToArray();
    }

    private static string Sha(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    private OodleSourceBuilder CreateBuilder(Dictionary<string, string>? pinned = null) => new(
        url =>
        {
            _downloads.Add(url);
            return url.EndsWith(".zip", StringComparison.Ordinal) ? _zip : _patch;
        },
        _runner,
        pinned ?? new Dictionary<string, string>
        {
            [OodleSourceBuilder.SourceZipName] = Sha(_zip),
            [OodleSourceBuilder.PatchName] = Sha(_patch),
        });

    [Fact]
    public void PinnedHashes_AreTheReviewedSourceFilesFromTheApprovedTag()
    {
        Assert.Equal("2026-06-04-1357", OodleSourceBuilder.Tag);
        Assert.Equal("5991f37962082f8d716dfd81b94d44e12813ba5ee288e07b6537fcd15196e0d4", OodleSourceBuilder.PinnedSha256["oodle2_src_for_unreal_data_2.9.16.zip"]);
        Assert.Equal("b36804effdeb4ed2c7d033f377efbc448dd8a11a064563aa4c0838eebad0f4ff", OodleSourceBuilder.PinnedSha256["data.patch"]);
        Assert.All(OodleSourceBuilder.SourceUrls.Values, url =>
            Assert.StartsWith("https://raw.githubusercontent.com/WorkingRobot/OodleUE/2026-06-04-1357/", url));
    }

    [Fact]
    public void PlanFor_MacOs_PicksArchitectureFlags_OtherPlatformsUseReleaseBinaries()
    {
        Assert.Equal(["-arch", "arm64", "-march=armv8.3-a+dotprod"], OodleSourceBuilder.PlanFor(MacArm64)!.ArchitectureFlags);
        Assert.Equal("liboodle-data-shared.dylib", OodleSourceBuilder.PlanFor(MacArm64)!.LibraryFileName);
        Assert.Contains("x86_64", OodleSourceBuilder.PlanFor(MacX64)!.ArchitectureFlags);
        Assert.Null(OodleSourceBuilder.PlanFor(WinX64));
        Assert.Null(OodleSourceBuilder.PlanFor(LinuxX64));
    }

    [Fact]
    public void Ensure_VerifiedSources_PatchesCompilesTopLevelSourcesAndLinks()
    {
        var path = CreateBuilder().Ensure(_dir, MacArm64);

        Assert.Equal(Path.Combine(_dir, "liboodle-data-shared.dylib"), path);
        Assert.True(File.Exists(path));
        Assert.True(File.Exists(path + ".verified.json"));
        Assert.Contains(_runner.Commands, c => c.File == "git" && c.Args.Contains("apply"));
        var compiled = _runner.Commands.Where(c => c.Args.Contains("-c")).Select(c => Path.GetFileName(c.Args[c.Args.IndexOf("-c") + 1])).Order().ToList();
        Assert.Equal(["a.cpp", "b.c"], compiled);
        Assert.All(_runner.Commands.Where(c => c.Args.Contains("-c")), c => Assert.Contains("arm64", c.Args));
        var link = Assert.Single(_runner.Commands, c => c.Args.Contains("-dynamiclib"));
        Assert.Contains("arm64", link.Args);
    }

    [Fact]
    public void Ensure_SourceHashMismatch_RefusesBeforeBuilding()
    {
        var builder = CreateBuilder(new Dictionary<string, string>
        {
            [OodleSourceBuilder.SourceZipName] = new string('a', 64),
            [OodleSourceBuilder.PatchName] = Sha(_patch),
        });

        var ex = Assert.Throws<NativeLibraryVerificationException>(() => builder.Ensure(_dir, MacArm64));

        Assert.Contains(OodleSourceBuilder.SourceZipName, ex.Message);
        Assert.Contains(new string('a', 64), ex.Message);
        Assert.Contains(Sha(_zip), ex.Message);
        Assert.Empty(_runner.Commands);
        Assert.False(File.Exists(Path.Combine(_dir, "liboodle-data-shared.dylib")));
    }

    [Fact]
    public void Ensure_AlreadyBuiltAndVerified_DoesNotDownloadOrBuildAgain()
    {
        CreateBuilder().Ensure(_dir, MacArm64);
        _downloads.Clear();
        _runner.Commands.Clear();

        CreateBuilder().Ensure(_dir, MacArm64);

        Assert.Empty(_downloads);
        Assert.Empty(_runner.Commands);
    }

    [Fact]
    public void Ensure_LibraryChangedAfterBuild_IsRebuilt()
    {
        var path = CreateBuilder().Ensure(_dir, MacArm64);
        File.WriteAllText(path, "tampered");
        _runner.Commands.Clear();

        CreateBuilder().Ensure(_dir, MacArm64);

        Assert.Contains(_runner.Commands, c => c.Args.Contains("-dynamiclib"));
    }

    [Fact]
    public void Ensure_CompileFails_NamesTheFileAndCompilerOutput()
    {
        _runner.FailWhen = c => c.Args.Any(a => a.EndsWith("b.c", StringComparison.Ordinal));

        var ex = Assert.Throws<NativeLibraryVerificationException>(() => CreateBuilder().Ensure(_dir, MacArm64));

        Assert.Contains("b.c", ex.Message);
        Assert.Contains("boom", ex.Message);
        Assert.False(File.Exists(Path.Combine(_dir, "liboodle-data-shared.dylib")));
    }

    [Fact]
    public void ReleaseInstaller_OnMacOs_PointsToTheSourceBuild()
    {
        var installer = new OodleLibraryInstaller(_ => throw new InvalidOperationException("不應下載"));

        var ex = Assert.Throws<NativeLibraryVerificationException>(() => installer.Ensure(_dir, MacArm64));

        Assert.Contains("原始碼", ex.Message);
    }

    private sealed class FakeRunner : ICommandRunner
    {
        public List<(string File, List<string> Args)> Commands { get; } = [];
        public Func<(string File, List<string> Args), bool>? FailWhen { get; set; }

        public CommandResult Run(string fileName, IReadOnlyList<string> arguments, string workingDirectory)
        {
            var command = (fileName, arguments.ToList());
            lock (Commands)
            {
                Commands.Add(command);
            }

            if (FailWhen?.Invoke(command) == true)
            {
                return new CommandResult(1, "error: boom");
            }

            var output = arguments.ToList().IndexOf("-o");
            if (output >= 0)
            {
                File.WriteAllText(arguments[output + 1], "binary");
            }

            return new CommandResult(0, "");
        }
    }
}
