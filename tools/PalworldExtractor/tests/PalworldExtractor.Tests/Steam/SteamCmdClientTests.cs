using PalworldExtractor.Cli.Steam;

namespace PalworldExtractor.Tests.Steam;

public sealed class SteamCmdClientTests : IDisposable
{
    private readonly string _tempRoot;

    public SteamCmdClientTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"pal-steamclient-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempRoot);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    [Fact]
    public async Task QueryRemoteBuildInfoAsync_ParsesPublicBranchBuildIdAndTimestamp()
    {
        var sampleOutput = """
            Redirecting stderr to 'C:\cache\steamcmd\logs\stderr.txt'
            Logging directory: 'C:\cache\steamcmd\logs'
            [  0%] Checking for available updates...
            Steam Console Client (c) Valve Corporation
            Connecting anonymously to Steam Public...OK
            Waiting for client config...OK
            AppID : 2394010, change number : 30123456/0, last change : Tue Sep 15 00:00:00 2026
            "2394010"
            {
                "common"
                {
                    "name"        "Palworld Dedicated Server"
                }
                "depots"
                {
                    "2394012"
                    {
                        "config"
                        {
                            "oslist"    "linux"
                        }
                    }
                    "branches"
                    {
                        "public"
                        {
                            "buildid"        "25247047"
                            "timeupdated"    "1789430400"
                        }
                        "beta"
                        {
                            "buildid"        "25299999"
                            "timeupdated"    "1789500000"
                        }
                    }
                }
            }
            """;

        var runner = new FakeProcessRunner(new ProcessRunResult(0, sampleOutput, ""));
        var client = new SteamCmdClient(runner);

        var info = await client.QueryRemoteBuildInfoAsync("/fake/steamcmd", branch: "public");

        Assert.Equal("25247047", info.BuildId);
        Assert.Equal("public", info.Branch);
        Assert.Equal(1789430400L, info.TimeUpdatedUnix);
        Assert.Single(runner.Invocations);
        Assert.Contains("+login", runner.Invocations[0].Arguments);
        Assert.Contains("anonymous", runner.Invocations[0].Arguments);
        Assert.Contains("+app_info_print", runner.Invocations[0].Arguments);
        Assert.Contains("2394010", runner.Invocations[0].Arguments);
    }

    [Fact]
    public async Task QueryRemoteBuildInfoAsync_WhenBranchNotFound_ThrowsSteamCmdException()
    {
        var sampleOutput = """
            "2394010"
            {
                "depots"
                {
                    "branches"
                    {
                        "public"
                        {
                            "buildid"    "25247047"
                        }
                    }
                }
            }
            """;

        var runner = new FakeProcessRunner(new ProcessRunResult(0, sampleOutput, ""));
        var client = new SteamCmdClient(runner);

        var ex = await Assert.ThrowsAsync<SteamCmdException>(
            () => client.QueryRemoteBuildInfoAsync("/fake/steamcmd", branch: "nonexistent"));

        Assert.Contains("nonexistent", ex.Message);
    }

    [Fact]
    public async Task DownloadOrUpdateServerAsync_ForcesLinuxPlatformAndAnonymousLogin()
    {
        var serverDir = Path.Combine(_tempRoot, "palworld-server");
        var runner = new FakeProcessRunner(new ProcessRunResult(0, "Success! App '2394010' fully installed.", ""));
        var client = new SteamCmdClient(runner);

        await client.DownloadOrUpdateServerAsync("/fake/steamcmd", serverDir, validate: true);

        Assert.Single(runner.Invocations);
        var args = runner.Invocations[0].Arguments;
        Assert.Equal(
            [
                "+@sSteamCmdForcePlatformType", "linux",
                "+force_install_dir", Path.GetFullPath(serverDir),
                "+login", "anonymous",
                "+app_update", "2394010", "validate",
                "+quit",
            ],
            args);
    }

    [Fact]
    public async Task DownloadOrUpdateServerAsync_WhenValidateFalse_OmitsValidateFlag()
    {
        var serverDir = Path.Combine(_tempRoot, "palworld-server");
        var runner = new FakeProcessRunner(new ProcessRunResult(0, "Success!", ""));
        var client = new SteamCmdClient(runner);

        await client.DownloadOrUpdateServerAsync("/fake/steamcmd", serverDir, validate: false);

        Assert.DoesNotContain("validate", runner.Invocations[0].Arguments);
    }

    [Fact]
    public async Task DownloadOrUpdateServerAsync_WhenSteamCmdFails_ThrowsSteamCmdException()
    {
        var serverDir = Path.Combine(_tempRoot, "palworld-server");
        var runner = new FakeProcessRunner(new ProcessRunResult(8, "", "ERROR! Failed to install app '2394010'"));
        var client = new SteamCmdClient(runner);

        var ex = await Assert.ThrowsAsync<SteamCmdException>(
            () => client.DownloadOrUpdateServerAsync("/fake/steamcmd", serverDir));

        Assert.Contains("2394010", ex.Message);
    }

    [Fact]
    public async Task ReadLocalInstalledBuildId_ReadsBuildIdFromAppManifestAcf()
    {
        var serverDir = Path.Combine(_tempRoot, "palworld-server");
        var steamAppsDir = Path.Combine(serverDir, "steamapps");
        Directory.CreateDirectory(steamAppsDir);
        var manifestPath = Path.Combine(steamAppsDir, "appmanifest_2394010.acf");
        await File.WriteAllTextAsync(manifestPath, """
            "AppState"
            {
                "appid"        "2394010"
                "name"        "Palworld Dedicated Server"
                "buildid"        "25247047"
            }
            """);

        var buildId = SteamCmdClient.ReadLocalInstalledBuildId(serverDir);

        Assert.Equal("25247047", buildId);
    }

    [Fact]
    public void ReadLocalInstalledBuildId_WhenManifestMissing_ReturnsNull()
    {
        var serverDir = Path.Combine(_tempRoot, "missing-server");

        var buildId = SteamCmdClient.ReadLocalInstalledBuildId(serverDir);

        Assert.Null(buildId);
    }

    private sealed class FakeProcessRunner(ProcessRunResult result) : IProcessRunner
    {
        public List<(string FileName, IReadOnlyList<string> Arguments)> Invocations { get; } = [];

        public Task<ProcessRunResult> RunAsync(
            string fileName,
            IReadOnlyList<string> arguments,
            string? workingDirectory = null,
            Action<string>? onStdOutLine = null,
            CancellationToken cancellationToken = default)
        {
            Invocations.Add((fileName, arguments));
            return Task.FromResult(result);
        }
    }
}
