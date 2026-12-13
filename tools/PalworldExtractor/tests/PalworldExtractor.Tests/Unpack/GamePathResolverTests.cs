using PalworldExtractor.Cli.Unpack;

namespace PalworldExtractor.Tests.Unpack;

public sealed class GamePathResolverTests : IDisposable
{
    private readonly string _root;

    public GamePathResolverTests()
    {
        _root = Path.Combine(Path.GetTempPath(), $"pal-gamepaths-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private string ConfigPath => Path.Combine(_root, "game-paths.local.json");

    private IReadOnlyDictionary<GameFolder, ResolvedGamePath> Resolve(
        Dictionary<string, string>? cli = null,
        Dictionary<string, string>? env = null) =>
        GamePathResolver.Resolve(
            cli ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase),
            name => env is not null && env.TryGetValue(name, out var v) ? v : null,
            ConfigPath,
            _root);

    [Fact]
    public void Resolve_NothingConfigured_UsesDotGameDefaultsUnderRepoRoot()
    {
        var paths = Resolve();

        Assert.Equal(Path.Combine(_root, ".game", "client", "Palworld"), paths[GameFolder.Palworld].Path);
        Assert.Equal(Path.Combine(_root, ".game", "server", "PalServer"), paths[GameFolder.PalServer].Path);
        Assert.Equal(Path.Combine(_root, ".game", "client", "PalworldModUploader"), paths[GameFolder.PalworldModUploader].Path);
        Assert.All(paths.Values, p => Assert.Equal(GamePathSource.Default, p.Source));
    }

    [Fact]
    public void Resolve_CliBeatsEnvBeatsConfigBeatsDefault_PerFolder()
    {
        File.WriteAllText(ConfigPath, """
            {
              "$comment": "x",
              "palworld": "/cfg/Palworld",
              "palServer": "/cfg/PalServer",
              "palworldModUploader": "/cfg/Uploader"
            }
            """);

        var paths = Resolve(
            cli: new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["--palworld-dir"] = "/cli/Palworld" },
            env: new Dictionary<string, string> { ["PALWORLD_DIR"] = "/env/Palworld", ["PALSERVER_DIR"] = "/env/PalServer" });

        Assert.Equal(Path.GetFullPath("/cli/Palworld"), paths[GameFolder.Palworld].Path);
        Assert.Equal(GamePathSource.CliOption, paths[GameFolder.Palworld].Source);
        Assert.Equal(Path.GetFullPath("/env/PalServer"), paths[GameFolder.PalServer].Path);
        Assert.Equal(GamePathSource.EnvironmentVariable, paths[GameFolder.PalServer].Source);
        Assert.Equal(Path.GetFullPath("/cfg/Uploader"), paths[GameFolder.PalworldModUploader].Path);
        Assert.Equal(GamePathSource.ConfigFile, paths[GameFolder.PalworldModUploader].Source);
    }

    [Fact]
    public void Resolve_RelativeConfigPath_IsResolvedAgainstRepoRoot()
    {
        File.WriteAllText(ConfigPath, """{ "palServer": "share/PalServer" }""");

        var paths = Resolve();

        Assert.Equal(Path.Combine(_root, "share", "PalServer"), paths[GameFolder.PalServer].Path);
    }

    [Fact]
    public void Resolve_EmptyEnvValue_IsIgnored()
    {
        var paths = Resolve(env: new Dictionary<string, string> { ["PALSERVER_DIR"] = "  " });

        Assert.Equal(GamePathSource.Default, paths[GameFolder.PalServer].Source);
    }

    [Fact]
    public void Resolve_BrokenConfigFile_ThrowsNamingTheFile()
    {
        File.WriteAllText(ConfigPath, "{ not json");

        var ex = Assert.Throws<GamePathException>(() => Resolve());

        Assert.Contains(ConfigPath, ex.Message);
    }

    [Fact]
    public void EnsureRequiredFiles_MissingPak_NamesFolderSourceAndHowToConfigure()
    {
        var serverDir = Path.Combine(_root, "srv");
        Directory.CreateDirectory(serverDir);
        var paths = Resolve(env: new Dictionary<string, string> { ["PALSERVER_DIR"] = serverDir });

        var ex = Assert.Throws<GamePathException>(() => GameInstallValidator.EnsureRequiredFiles(paths[GameFolder.PalServer], ConfigPath));

        Assert.Contains("palServer", ex.Message);
        Assert.Contains("Pal-WindowsServer.pak", ex.Message);
        Assert.Contains(serverDir, ex.Message);
        Assert.Contains("環境變數 PALSERVER_DIR", ex.Message);
        Assert.Contains("--palserver-dir", ex.Message);
        Assert.Contains(ConfigPath, ex.Message);
    }

    [Fact]
    public void EnsureRequiredFiles_MissingFolder_SaysFolderDoesNotExist()
    {
        var paths = Resolve();

        var ex = Assert.Throws<GamePathException>(() => GameInstallValidator.EnsureRequiredFiles(paths[GameFolder.Palworld], ConfigPath));

        Assert.Contains("資料夾不存在", ex.Message);
        Assert.Contains("預設值", ex.Message);
    }

    [Fact]
    public void EnsureRequiredFiles_FileNameCaseDiffers_StillFindsIt()
    {
        var serverDir = Path.Combine(_root, "srv");
        GameFixture.CreateServer(serverDir, pakName: "pal-windowsserver.PAK", exeDirName: "win64");
        var paths = Resolve(cli: new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["--palserver-dir"] = serverDir });

        var files = GameInstallValidator.EnsureRequiredFiles(paths[GameFolder.PalServer], ConfigPath);

        Assert.True(File.Exists(files.Pak));
        Assert.True(File.Exists(files.Executable));
    }
}

internal static class GameFixture
{
    public static (string Pak, string Exe) CreateServer(string root, string pakName = "Pal-WindowsServer.pak", string exeDirName = "Win64", string? nonUfsManifest = null)
    {
        var paks = Path.Combine(root, "Pal", "Content", "Paks");
        var bin = Path.Combine(root, "Pal", "Binaries", exeDirName);
        Directory.CreateDirectory(paks);
        Directory.CreateDirectory(bin);
        var pak = Path.Combine(paks, pakName);
        var exe = Path.Combine(bin, "PalServer-Win64-Shipping.exe");
        File.WriteAllText(pak, "server-pak-bytes");
        File.WriteAllText(exe, "server-exe-bytes");
        File.WriteAllText(Path.Combine(root, "Manifest_NonUFSFiles_Win64.txt"),
            nonUfsManifest ?? "Pal/Binaries/Win64/PalServer-Win64-Shipping-Cmd.exe\t2026-09-11T05:01:48.678Z\nPal/Binaries/Win64/PalServer-Win64-Shipping.exe\t2026-09-11T05:01:49.395Z\n");
        return (pak, exe);
    }

    public static (string Pak, string Exe) CreateClient(string root)
    {
        var paks = Path.Combine(root, "Pal", "Content", "Paks");
        var bin = Path.Combine(root, "Pal", "Binaries", "Win64");
        Directory.CreateDirectory(paks);
        Directory.CreateDirectory(bin);
        var pak = Path.Combine(paks, "Pal-Windows.pak");
        var exe = Path.Combine(bin, "Palworld-Win64-Shipping.exe");
        File.WriteAllText(pak, "client-pak-bytes");
        File.WriteAllText(exe, "client-exe-bytes");
        File.WriteAllText(Path.Combine(root, "Manifest_NonUFSFiles_Win64.txt"),
            "Pal/Binaries/Win64/Palworld-Win64-Shipping.exe\t2026-09-11T03:38:45.000Z\n");
        return (pak, exe);
    }
}
