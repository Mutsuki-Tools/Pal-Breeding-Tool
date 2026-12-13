using System.Text;
using System.Text.Json;
using PalworldExtractor.Cli.Cli;
using PalworldExtractor.Cli.Common;
using PalworldExtractor.Cli.Probe;
using PalworldExtractor.Cli.Steam;
using PalworldExtractor.Cli.Unpack;

namespace PalworldExtractor.Tests.Unpack;

/// <summary>以 CLI 指令 <c>unpack</c> 為接縫的離線夾具測試：遊戲資料夾是假檔案，pak 內容由假讀取器提供，Ghidra 由假執行器代替。</summary>
public sealed class UnpackCliTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"pal-unpack-{Guid.NewGuid():N}");
    private readonly string _serverDir;
    private readonly string _clientDir;
    private readonly string _cacheDir;
    private readonly string _listPath;
    private readonly string _ghidraDir;
    private readonly string _jdkDir;
    private readonly FakePak _serverPak = new("1.0.5.102999");
    private readonly FakePak _clientPak = new("1.0.5.102999");
    private readonly CountingHasher _hasher = new();
    private readonly FakeGhidra _ghidra = new();

    private const string List = """
        {
          "server": {
            "packages": ["Pal/Content/Pal/DataTable/**/DT_PalMonsterParameter", "Pal/Content/L10N/*/Pal/DataTable/Text/DT_PalNameText_Common"],
            "rawFiles": ["Pal/Config/DefaultGame.ini"]
          },
          "client": {
            "textures": ["Pal/Content/Pal/Texture/PalIcon/Normal/*"],
            "packagesWithUsmap": ["Pal/Content/Pal/DataTable/Character/DT_PalMonsterParameter"]
          },
          "decompile": {
            "gameVersion": "1.0.5.102999",
            "functions": [
              { "executable": "server", "address": "0x142D1ACF0", "name": "UPalCombiMonsterParameter::FindChildCharacterID" },
              { "executable": "server", "address": "0x142D1BB40", "name": "UPalDatabaseCharacterParameter::FindNearestCombiRank" }
            ]
          }
        }
        """;

    public UnpackCliTests()
    {
        Directory.CreateDirectory(_root);
        _serverDir = Path.Combine(_root, "share", "PalServer");
        _clientDir = Path.Combine(_root, "share", "Palworld");
        GameFixture.CreateServer(_serverDir);
        GameFixture.CreateClient(_clientDir);
        _cacheDir = Path.Combine(_root, "repo", ".cache");
        _listPath = Path.Combine(_root, "unpack-list.json");
        File.WriteAllText(_listPath, List);

        _serverPak.Packages["Pal/Content/Pal/DataTable/Character/DT_PalMonsterParameter"] = """[{"Type":"DataTable","Name":"DT_PalMonsterParameter"}]""";
        _serverPak.Packages["Pal/Content/Pal/DataTable/Character/DT_PalMonsterParameter_Unrelated"] = "[]";
        _serverPak.Packages["Pal/Content/L10N/zh-Hant/Pal/DataTable/Text/DT_PalNameText_Common"] = """[{"Name":"zh"}]""";
        _serverPak.Packages["Pal/Content/L10N/en/Pal/DataTable/Text/DT_PalNameText_Common"] = """[{"Name":"en"}]""";

        var pixels = new byte[] { 0, 0, 255, 255, 0, 255, 0, 255, 255, 0, 0, 255, 255, 255, 255, 255 };
        _clientPak.Files["Pal/Content/Pal/Texture/PalIcon/Normal/T_SheepBall_icon_normal.uasset"] = [1];
        _clientPak.Files["Pal/Content/Pal/Texture/PalIcon/Normal/T_SheepBall_icon_normal.uexp"] =
            FixedLayoutTextureTests.BuildUexp("PF_B8G8R8A8", 2, 2, 0x40, pixels, pixels.Length, 0);
        _clientPak.Files["Pal/Content/Pal/Texture/PalIcon/Normal/T_Kitsunebi_icon_normal.uasset"] = [1];
        _clientPak.Files["Pal/Content/Pal/Texture/PalIcon/Normal/T_Kitsunebi_icon_normal.uexp"] =
            FixedLayoutTextureTests.BuildUexp("PF_B8G8R8A8", 2, 2, 0x100, [], pixels.Length, 4);
        _clientPak.Files["Pal/Content/Pal/Texture/PalIcon/Normal/T_Kitsunebi_icon_normal.ubulk"] = [9, 9, 9, 9, .. pixels];
        _clientPak.Files["Pal/Content/Pal/Texture/PalIcon/Normal/MI_NotATexture.uasset"] = [1];
        _clientPak.Files["Pal/Content/Pal/Texture/PalIcon/Normal/MI_NotATexture.uexp"] = Encoding.ASCII.GetBytes("material");
        _clientPak.Packages["Pal/Content/Pal/DataTable/Character/DT_PalMonsterParameter"] = """[{"Name":"client"}]""";

        _ghidraDir = MakeGhidra();
        _jdkDir = Path.Combine(_root, "jdk25");
        Directory.CreateDirectory(_jdkDir);
        File.WriteAllText(Path.Combine(_jdkDir, "release"), "JAVA_VERSION=\"25.0.5\"\n");
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private string MakeGhidra()
    {
        var root = Path.Combine(_root, "ghidra_12.2_PUBLIC");
        Directory.CreateDirectory(Path.Combine(root, "support"));
        File.WriteAllText(Path.Combine(root, "support", "analyzeHeadless"), "");
        File.WriteAllText(Path.Combine(root, "support", "analyzeHeadless.bat"), "");
        Directory.CreateDirectory(Path.Combine(root, "Ghidra"));
        File.WriteAllText(Path.Combine(root, "Ghidra", "application.properties"), "application.java.min=25\napplication.version=12.2\n");
        var platform = PlatformInfo.DetectCurrent();
        var os = Path.Combine(root, "Ghidra", "Features", "Decompiler", "os", GhidraLocator.DecompilerOsDirectory(platform));
        Directory.CreateDirectory(os);
        File.WriteAllText(Path.Combine(os, platform.IsWindows ? "decompile.exe" : "decompile"), "");
        return root;
    }

    private string Usmap => Path.Combine(_cacheDir, "ue4ss", "Mappings.usmap");

    private void PlaceUsmapAndHeaders()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Usmap)!);
        File.WriteAllText(Usmap, "usmap");
        var headers = Path.Combine(_cacheDir, "ue4ss", "CXXHeaderDump");
        Directory.CreateDirectory(headers);
        File.WriteAllText(Path.Combine(headers, "Pal.hpp"), "class UPalGameSetting;");
    }

    private (CliApp App, StringWriter Out, StringWriter Err) CreateApp(Dictionary<string, string>? env = null)
    {
        var stdOut = new StringWriter();
        var stdErr = new StringWriter();
        var services = new UnpackServices(
            _hasher,
            _ghidra,
            name => env is not null && env.TryGetValue(name, out var v) ? v : null,
            PlatformInfo.DetectCurrent(),
            () => new DateTimeOffset(2026, 12, 14, 0, 0, 0, TimeSpan.Zero));
        var app = new CliApp(
            null!,
            null!,
            options =>
            {
                if (options.PakDirectory.StartsWith(_serverDir, StringComparison.Ordinal))
                {
                    return _serverPak.Open(options);
                }

                return _clientPak.Open(options);
            },
            stdOut,
            stdErr,
            unpackServices: services);
        return (app, stdOut, stdErr);
    }

    private string[] Args(params string[] extra) =>
    [
        "unpack",
        "--repo-root", Path.Combine(_root, "repo"),
        "--palserver-dir", _serverDir,
        "--palworld-dir", _clientDir,
        "--list", _listPath,
        "--ghidra-dir", _ghidraDir,
        "--java-home", _jdkDir,
        .. extra,
    ];

    private JsonElement ReadManifest()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(_cacheDir, "manifest.json")));
        return doc.RootElement.Clone();
    }

    private static string Status(JsonElement manifest, string step) =>
        manifest.GetProperty("steps").GetProperty(step).GetProperty("status").GetString()!;

    private static int Count(JsonElement manifest, string step, string key) =>
        manifest.GetProperty("steps").GetProperty(step).GetProperty("counts").GetProperty(key).GetInt32();

    [Fact]
    public async Task FirstRun_ExportsListedPathsAndRecordsVersionHashesAndCounts()
    {
        PlaceUsmapAndHeaders();
        var (app, stdOut, stdErr) = CreateApp();

        var exit = await app.RunAsync(Args());

        Assert.True(exit == 0, stdErr.ToString() + stdOut);
        Assert.True(File.Exists(Path.Combine(_cacheDir, "server-pak", "Pal", "Content", "Pal", "DataTable", "Character", "DT_PalMonsterParameter.json")));
        Assert.False(File.Exists(Path.Combine(_cacheDir, "server-pak", "Pal", "Content", "Pal", "DataTable", "Character", "DT_PalMonsterParameter_Unrelated.json")));
        Assert.True(File.Exists(Path.Combine(_cacheDir, "server-pak", "Pal", "Content", "L10N", "en", "Pal", "DataTable", "Text", "DT_PalNameText_Common.json")));
        Assert.Equal("[Paths]\nProjectVersion=1.0.5.102999\n", File.ReadAllText(Path.Combine(_cacheDir, "server-pak", "Pal", "Config", "DefaultGame.ini")));
        Assert.True(File.Exists(Path.Combine(_cacheDir, "client-pak", "textures", "Pal", "Content", "Pal", "Texture", "PalIcon", "Normal", "T_SheepBall_icon_normal.png")));
        Assert.True(File.Exists(Path.Combine(_cacheDir, "client-pak", "textures", "Pal", "Content", "Pal", "Texture", "PalIcon", "Normal", "T_Kitsunebi_icon_normal.png")));
        Assert.True(File.Exists(Path.Combine(_cacheDir, "client-pak", "packages", "Pal", "Content", "Pal", "DataTable", "Character", "DT_PalMonsterParameter.json")));
        Assert.True(File.Exists(Path.Combine(_cacheDir, "decompiled", "server", "0x142D1ACF0.c")));

        var manifest = ReadManifest();
        Assert.Equal("1.0.5.102999", manifest.GetProperty("gameVersion").GetString());
        var serverPak = manifest.GetProperty("inputs").GetProperty("palServerPak");
        Assert.Equal(64, serverPak.GetProperty("sha256").GetString()!.Length);
        Assert.Equal("1.0.5.102999", serverPak.GetProperty("version").GetString());
        Assert.Equal("2026-09-11T05:01:49.395Z", manifest.GetProperty("inputs").GetProperty("palServerExecutable").GetProperty("buildTimeUtc").GetString());
        Assert.Equal(4, manifest.GetProperty("inputs").EnumerateObject().Count());
        Assert.Equal(3, Count(manifest, "serverPak", "packages"));
        Assert.Equal(1, Count(manifest, "serverPak", "rawFiles"));
        Assert.Equal(2, Count(manifest, "clientTextures", "textures"));
        Assert.Equal(1, Count(manifest, "clientTextures", "notTextures"));
        Assert.Equal(1, Count(manifest, "clientPackages", "packages"));
        Assert.Equal(2, Count(manifest, "decompile", "functions"));
        Assert.Equal("completed", Status(manifest, "ue4ss"));
        Assert.Equal(4, _hasher.Calls.Count);
        Assert.Single(_ghidra.Requests);
        Assert.True(_ghidra.Requests[0].Import);
        Assert.StartsWith(_cacheDir, _ghidra.Requests[0].ExecutablePath);
    }

    [Fact]
    public async Task SecondRun_FingerprintUnchanged_SkipsHashingExportsAndDecompile()
    {
        await CreateApp().App.RunAsync(Args());
        _hasher.Calls.Clear();
        _serverPak.ExportCalls = 0;
        _clientPak.RawReads = 0;
        _ghidra.Requests.Clear();

        var (app, stdOut, _) = CreateApp();
        var exit = await app.RunAsync(Args());

        Assert.Equal(0, exit);
        Assert.Empty(_hasher.Calls);
        Assert.Equal(0, _serverPak.ExportCalls);
        Assert.Equal(0, _clientPak.RawReads);
        Assert.Empty(_ghidra.Requests);
        var manifest = ReadManifest();
        Assert.Equal("cached", Status(manifest, "serverPak"));
        Assert.Equal("cached", Status(manifest, "clientTextures"));
        Assert.Equal("cached", Status(manifest, "decompile"));
        Assert.Equal(3, Count(manifest, "serverPak", "packages"));
        Assert.Contains("沿用快取", stdOut.ToString());
    }

    [Fact]
    public async Task SecondRun_ServerPakModified_RehashesOnlyItAndRerunsItsExport()
    {
        await CreateApp().App.RunAsync(Args());
        _hasher.Calls.Clear();
        _serverPak.ExportCalls = 0;
        _clientPak.RawReads = 0;
        var pak = Path.Combine(_serverDir, "Pal", "Content", "Paks", "Pal-WindowsServer.pak");
        File.SetLastWriteTimeUtc(pak, File.GetLastWriteTimeUtc(pak).AddMinutes(5));

        var exit = await CreateApp().App.RunAsync(Args());

        Assert.Equal(0, exit);
        Assert.Equal([pak], _hasher.Calls);
        Assert.True(_serverPak.ExportCalls > 0);
        Assert.Equal(0, _clientPak.RawReads);
        var manifest = ReadManifest();
        Assert.Equal("completed", Status(manifest, "serverPak"));
        Assert.Equal("cached", Status(manifest, "clientTextures"));
    }

    [Fact]
    public async Task Force_IgnoresStepCacheButStillReusesUnchangedHashes()
    {
        await CreateApp().App.RunAsync(Args());
        _hasher.Calls.Clear();
        _ghidra.Requests.Clear();

        var exit = await CreateApp().App.RunAsync(Args("--force"));

        Assert.Equal(0, exit);
        Assert.Empty(_hasher.Calls);
        Assert.Single(_ghidra.Requests);
        Assert.False(_ghidra.Requests[0].Import);
        Assert.Equal("completed", Status(ReadManifest(), "serverPak"));
    }

    [Fact]
    public async Task VersionMismatch_RefusesBeforeHashingOrWriting()
    {
        _clientPak.Version = "1.0.6.103500";
        var (app, _, stdErr) = CreateApp();

        var exit = await app.RunAsync(Args());

        Assert.NotEqual(0, exit);
        Assert.Contains("1.0.5.102999", stdErr.ToString());
        Assert.Contains("1.0.6.103500", stdErr.ToString());
        Assert.Empty(_hasher.Calls);
        Assert.False(File.Exists(Path.Combine(_cacheDir, "manifest.json")));
        Assert.False(Directory.Exists(Path.Combine(_cacheDir, "server-pak")));
    }

    [Fact]
    public async Task UnreadableVersion_Refuses()
    {
        _serverPak.Version = null;
        var (app, _, stdErr) = CreateApp();

        var exit = await app.RunAsync(Args());

        Assert.NotEqual(0, exit);
        Assert.Contains("ProjectVersion", stdErr.ToString());
    }

    [Fact]
    public async Task MissingUsmapAndHeaders_SkipsOnlyThoseStepsWithGuidance()
    {
        var (app, stdOut, _) = CreateApp();

        var exit = await app.RunAsync(Args());

        Assert.Equal(0, exit);
        var manifest = ReadManifest();
        Assert.Equal("skipped", Status(manifest, "clientPackages"));
        Assert.Equal("skipped", Status(manifest, "ue4ss"));
        Assert.Equal("completed", Status(manifest, "clientTextures"));
        Assert.Contains(Usmap, stdOut.ToString());
        Assert.Contains("UE4SS", manifest.GetProperty("steps").GetProperty("clientPackages").GetProperty("message").GetString());
    }

    [Fact]
    public async Task UsmapPlacedLater_RerunsTheUsmapStep()
    {
        await CreateApp().App.RunAsync(Args());
        PlaceUsmapAndHeaders();

        await CreateApp().App.RunAsync(Args());

        var manifest = ReadManifest();
        Assert.Equal("completed", Status(manifest, "clientPackages"));
        Assert.Equal("cached", Status(manifest, "serverPak"));
    }

    [Fact]
    public async Task MissingGamePath_FailsNamingFolderSourceAndFix()
    {
        var (app, _, stdErr) = CreateApp(new Dictionary<string, string> { ["PALSERVER_DIR"] = "/nowhere/PalServer" });

        var exit = await app.RunAsync([
            "unpack", "--repo-root", Path.Combine(_root, "repo"), "--palworld-dir", _clientDir, "--list", _listPath]);

        Assert.NotEqual(0, exit);
        var err = stdErr.ToString();
        Assert.Contains("palServer", err);
        Assert.Contains("環境變數 PALSERVER_DIR", err);
        Assert.Contains("--palserver-dir", err);
        Assert.Contains("game-paths.local.json", err);
    }

    [Fact]
    public async Task GamePathsFromConfigFile_AreUsedWhenNoCliOrEnv()
    {
        var repo = Path.Combine(_root, "repo");
        Directory.CreateDirectory(repo);
        File.WriteAllText(Path.Combine(repo, "game-paths.local.json"),
            JsonSerializer.Serialize(new { palworld = _clientDir, palServer = _serverDir }));
        var (app, _, stdErr) = CreateApp();

        var exit = await app.RunAsync([
            "unpack", "--repo-root", repo, "--list", _listPath, "--ghidra-dir", _ghidraDir, "--java-home", _jdkDir]);

        Assert.True(exit == 0, stdErr.ToString());
        var paths = ReadManifest().GetProperty("gamePaths");
        Assert.Equal("configFile", paths.GetProperty("palServer").GetProperty("source").GetString());
    }

    [Fact]
    public async Task CacheDirInsideGameFolder_IsRefused()
    {
        var (app, _, stdErr) = CreateApp();

        var exit = await app.RunAsync(Args("--cache-dir", Path.Combine(_serverDir, "cache")));

        Assert.NotEqual(0, exit);
        Assert.Contains("唯讀", stdErr.ToString());
        Assert.False(Directory.Exists(Path.Combine(_serverDir, "cache")));
    }

    [Fact]
    public async Task Run_NeverWritesIntoGameFolders()
    {
        PlaceUsmapAndHeaders();
        var before = Snapshot(Path.Combine(_root, "share"));

        await CreateApp().App.RunAsync(Args());
        await CreateApp().App.RunAsync(Args("--force"));

        Assert.Equal(before, Snapshot(Path.Combine(_root, "share")));
    }

    [Fact]
    public async Task PatternMatchingNothing_IsReportedAsWarning()
    {
        File.WriteAllText(_listPath, """{ "server": { "packages": ["Pal/Content/Nope/*"] } }""");
        var (app, stdOut, _) = CreateApp();

        var exit = await app.RunAsync(Args());

        Assert.Equal(0, exit);
        var warnings = ReadManifest().GetProperty("steps").GetProperty("serverPak").GetProperty("warnings");
        Assert.Contains(warnings.EnumerateArray(), w => w.GetString()!.Contains("Pal/Content/Nope/*"));
        Assert.Contains("Pal/Content/Nope/*", stdOut.ToString());
    }

    [Fact]
    public async Task EmptySection_MarksStepSkipped()
    {
        File.WriteAllText(_listPath, """{ "server": { "packages": ["Pal/Content/Pal/DataTable/**/DT_PalMonsterParameter"] } }""");

        var exit = await CreateApp().App.RunAsync(Args());

        Assert.Equal(0, exit);
        Assert.Equal("skipped", Status(ReadManifest(), "decompile"));
        Assert.Equal("skipped", Status(ReadManifest(), "clientTextures"));
    }

    [Fact]
    public async Task DecompileFails_ExitNonZeroNamingTheStep_OtherStepsStillRecorded()
    {
        _ghidra.FailWith = "analyzeHeadless exited with 1";
        var (app, stdOut, stdErr) = CreateApp();

        var exit = await app.RunAsync(Args());

        Assert.Equal(1, exit);
        Assert.Contains("decompile", stdErr.ToString());
        Assert.Contains("analyzeHeadless exited with 1", stdErr.ToString());
        var manifest = ReadManifest();
        Assert.Equal("failed", Status(manifest, "decompile"));
        Assert.Equal("completed", Status(manifest, "serverPak"));

        _ghidra.FailWith = null;
        await CreateApp().App.RunAsync(Args());
        Assert.Equal("completed", Status(ReadManifest(), "decompile"));
    }

    [Fact]
    public async Task DecompileListForAnotherGameVersion_IsSkippedWithGuidance()
    {
        File.WriteAllText(_listPath, List.Replace("\"gameVersion\": \"1.0.5.102999\"", "\"gameVersion\": \"1.0.4.0\""));

        var exit = await CreateApp().App.RunAsync(Args());

        Assert.Equal(0, exit);
        var step = ReadManifest().GetProperty("steps").GetProperty("decompile");
        Assert.Equal("skipped", step.GetProperty("status").GetString());
        Assert.Contains("1.0.4.0", step.GetProperty("message").GetString());
        Assert.Empty(_ghidra.Requests);
    }

    [Fact]
    public async Task MissingJdk_FailsDecompileStepWithLocatorMessage()
    {
        var (app, _, stdErr) = CreateApp();

        var exit = await app.RunAsync(Args("--java-home", Path.Combine(_root, "no-jdk")));

        Assert.Equal(1, exit);
        Assert.Contains("--java-home", stdErr.ToString());
        Assert.Equal("failed", Status(ReadManifest(), "decompile"));
    }

    private static string Snapshot(string dir) =>
        string.Join("\n", Directory.EnumerateFileSystemEntries(dir, "*", SearchOption.AllDirectories)
            .OrderBy(p => p, StringComparer.Ordinal)
            .Select(p => $"{p}|{(File.Exists(p) ? new FileInfo(p).Length : -1)}|{File.GetLastWriteTimeUtc(p):O}"));

    private sealed class CountingHasher : IFileHasher
    {
        public List<string> Calls { get; } = [];

        public string Sha256(string path)
        {
            Calls.Add(path);
            return new FileSha256Hasher().Sha256(path);
        }
    }

    private sealed class FakeGhidra : IGhidraRunner
    {
        public List<GhidraRunRequest> Requests { get; } = [];
        public string? FailWith { get; set; }

        public GhidraRunResult Run(GhidraRunRequest request)
        {
            Requests.Add(request);
            if (FailWith is not null)
            {
                return new GhidraRunResult(1, FailWith);
            }

            Directory.CreateDirectory(request.OutputDirectory);
            foreach (var address in request.Addresses)
            {
                File.WriteAllText(Path.Combine(request.OutputDirectory, address + ".c"), $"void fn_{address}(void) {{}}\n");
            }

            Directory.CreateDirectory(request.ProjectDirectory);
            return new GhidraRunResult(0, "ok");
        }
    }

    private sealed class FakePak(string? version)
    {
        public string? Version { get; set; } = version;
        public Dictionary<string, byte[]> Files { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> Packages { get; } = new(StringComparer.OrdinalIgnoreCase);
        public int ExportCalls { get; set; }
        public int RawReads { get; set; }

        public IAssetArchiveReader Open(ArchiveOpenOptions options) => new Reader(this, options.UsmapPath);

        private sealed class Reader(FakePak pak, string? usmap) : IAssetArchiveReader
        {
            public bool UsedUsmap => usmap is not null;
            public string? UsmapPath => usmap;

            public IReadOnlyCollection<string> ListMountedFiles() =>
                pak.Files.Keys
                    .Concat(pak.Packages.Keys.Select(k => k + ".uasset"))
                    .Append("Pal/Config/DefaultGame.ini")
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

            public byte[]? ReadRawFile(string virtualPath)
            {
                if (virtualPath.Equals("Pal/Config/DefaultGame.ini", StringComparison.OrdinalIgnoreCase))
                {
                    return pak.Version is null ? null : Encoding.UTF8.GetBytes($"[Paths]\nProjectVersion={pak.Version}\n");
                }

                pak.RawReads++;
                return pak.Files.TryGetValue(virtualPath, out var bytes) ? bytes : null;
            }

            public string? ReadTextFile(string virtualPath) =>
                ReadRawFile(virtualPath) is { } b ? Encoding.UTF8.GetString(b) : null;

            public PackageJsonResult ExportPackageJson(string virtualPath)
            {
                pak.ExportCalls++;
                return pak.Packages.TryGetValue(virtualPath, out var json)
                    ? new PackageJsonResult(true, json, null)
                    : new PackageJsonResult(false, null, "missing");
            }

            public TableReadResult ReadDataTable(string virtualPath) => TableReadResult.Fail("n/a");
            public AssetExportsReadResult ReadAssetExports(string virtualPath) => AssetExportsReadResult.Fail("n/a");
            public TextureProbeInfo InspectTexture(string virtualPath) => new(false, 0, 0, null, 0, false, "n/a");
            public LocresProbeInfo InspectLocres(string virtualPath) => new(false, 0, 0, [], "n/a");
            public void Dispose() { }
        }
    }
}
