using System.Text;
using System.Text.Json;
using PalworldExtractor.Cli.Breeding;
using PalworldExtractor.Cli.Cli;
using PalworldExtractor.Cli.Common;
using PalworldExtractor.Cli.Extract;
using PalworldExtractor.Cli.Validation;
using PalworldExtractor.Tests.Extract;

namespace PalworldExtractor.Tests.Cli;

public sealed class CliAppTests : IDisposable
{
    private readonly string _tempRoot;

    public CliAppTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"pal-cli-tests-{Guid.NewGuid():N}");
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
    public async Task RunAsync_UnknownCommand_ReturnsExitCode2()
    {
        var stdOut = new StringWriter();
        var stdErr = new StringWriter();
        var app = CreateApp(stdOut: stdOut, stdErr: stdErr);

        var exitCode = await app.RunAsync(["unknown-cmd"]);

        Assert.Equal(2, exitCode);
        Assert.Contains("unknown-cmd", stdErr.ToString());
    }

    [Fact]
    public async Task RunAsync_VerifyBreeding_Returns0OnExactMatchAnd1OnMismatch()
    {
        var outputDir = Path.Combine(_tempRoot, "data-out");
        var dataset = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract();
        Assert.True(new AtomicDatasetPublisher().Publish(dataset, outputDir).Succeeded);

        // 以規則求出的全配對寫成黃金檔，只驗 CLI 的串接與結束碼（規則本身見 GoldenBreedingVerifierTests）
        var pairs = GoldenBreedingVerifier.CalculateAllPairs(PalworldMechanics.Data.PalworldDataset.Load(outputDir));

        var goldenPath = Path.Combine(_tempRoot, "golden-ok.json");
        var entries = pairs.Select(p =>
            $$"""{"Parent1InternalName":"{{p.Parent1Id}}","Parent1Gender":"{{(p.Parent1Gender == BreedingGender.Male ? "MALE" : p.Parent1Gender == BreedingGender.Female ? "FEMALE" : "WILDCARD")}}","Parent2InternalName":"{{p.Parent2Id}}","Parent2Gender":"{{(p.Parent2Gender == BreedingGender.Male ? "MALE" : p.Parent2Gender == BreedingGender.Female ? "FEMALE" : "WILDCARD")}}","ChildInternalName":"{{p.ChildId}}"}""");
        await File.WriteAllTextAsync(goldenPath, $$"""{"Breeding":[{{string.Join(",", entries)}}]}""");

        var stdOut = new StringWriter();
        var stdErr = new StringWriter();
        var verifyApp = CreateApp(stdOut: stdOut, stdErr: stdErr);

        var okCode = await verifyApp.RunAsync(["verify-breeding", "--data-dir", outputDir, "--golden", goldenPath]);
        Assert.Equal(0, okCode);
        Assert.Contains("PASS", stdOut.ToString());

        // Mismatched golden file returns exit code 1
        var badGoldenPath = Path.Combine(_tempRoot, "golden-bad.json");
        await File.WriteAllTextAsync(badGoldenPath, """{"Breeding":[{"Parent1InternalName":"SheepBall","Parent1Gender":"WILDCARD","Parent2InternalName":"SheepBall","Parent2Gender":"WILDCARD","ChildInternalName":"Anubis"}]}""");

        var failOut = new StringWriter();
        var failErr = new StringWriter();
        var failApp = CreateApp(stdOut: failOut, stdErr: failErr);
        var failCode = await failApp.RunAsync(["verify-breeding", "--data-dir", outputDir, "--golden", badGoldenPath]);
        Assert.Equal(1, failCode);
        Assert.Contains("FAIL", failOut.ToString());
    }

    [Fact]
    public async Task RunAsync_Interpret_ReadsCacheAndWritesDataUnderTheRepoRootByDefault()
    {
        var stdOut = new StringWriter();
        var stdErr = new StringWriter();
        var app = CreateApp(stdOut: stdOut, stdErr: stdErr);

        // .cache/ 尚未 unpack：指令應指向 <repo-root>/.cache 並且不寫任何東西
        var exitCode = await app.RunAsync(["interpret", "--repo-root", _tempRoot]);

        Assert.Equal(1, exitCode);
        Assert.Contains(Path.Combine(_tempRoot, ".cache"), stdErr.ToString());
        Assert.False(Directory.Exists(Path.Combine(_tempRoot, "data")));
    }

    [Fact]
    public async Task RunAsync_VerifyBreeding_RefusesDownloadedGoldenWithWrongSha256()
    {
        var outputDir = Path.Combine(_tempRoot, "data-out");
        var dataset = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract();
        Assert.True(new AtomicDatasetPublisher().Publish(dataset, outputDir).Succeeded);
        var cacheDir = Path.Combine(_tempRoot, "cache");
        var fetcher = new FakeFetcher(Encoding.UTF8.GetBytes("""{"Breeding":[]}"""));
        var stdOut = new StringWriter();
        var stdErr = new StringWriter();
        var app = new CliApp(_ => throw new InvalidOperationException("這些測試不掛載 pak。"), stdOut, stdErr, fetcher);

        var exitCode = await app.RunAsync(["verify-breeding", "--data-dir", outputDir, "--cache-dir", cacheDir]);

        Assert.NotEqual(0, exitCode);
        Assert.Equal([GoldenBreedingVerifier.PinnedPalCalcBreedingUrl], fetcher.RequestedUrls);
        Assert.Contains("SHA-256", stdErr.ToString());
        Assert.False(File.Exists(new CacheLayout(cacheDir).DefaultGoldenBreedingPath));
    }

    [Fact]
    public async Task RunAsync_VerifyBreeding_RefusesCachedGoldenWithWrongSha256()
    {
        var outputDir = Path.Combine(_tempRoot, "data-out");
        var dataset = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract();
        Assert.True(new AtomicDatasetPublisher().Publish(dataset, outputDir).Succeeded);
        var cacheDir = Path.Combine(_tempRoot, "cache");
        var cachedGolden = new CacheLayout(cacheDir).DefaultGoldenBreedingPath;
        Directory.CreateDirectory(Path.GetDirectoryName(cachedGolden)!);
        await File.WriteAllTextAsync(cachedGolden, """{"Breeding":[]}""");
        var fetcher = new FakeFetcher([]);
        var stdErr = new StringWriter();
        var app = new CliApp(_ => throw new InvalidOperationException("這些測試不掛載 pak。"), new StringWriter(), stdErr, fetcher);

        var exitCode = await app.RunAsync(["verify-breeding", "--data-dir", outputDir, "--cache-dir", cacheDir]);

        Assert.NotEqual(0, exitCode);
        Assert.Empty(fetcher.RequestedUrls);
        Assert.Contains("SHA-256", stdErr.ToString());
    }

    private static CliApp CreateApp(TextWriter stdOut, TextWriter stdErr) =>
        new(_ => throw new InvalidOperationException("這些測試不掛載 pak。"), stdOut, stdErr);

    private sealed class FakeFetcher(byte[] content) : IHttpAssetFetcher
    {
        public List<string> RequestedUrls { get; } = [];

        public Task<byte[]?> FetchBytesAsync(string url, CancellationToken cancellationToken = default)
        {
            RequestedUrls.Add(url);
            return Task.FromResult<byte[]?>(content);
        }
    }
}
