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

        // Build matching golden json from extracted files
        var pals = JsonSerializer.Deserialize<List<PalRecord>>(await File.ReadAllTextAsync(Path.Combine(outputDir, "pals.json")), JsonDefaults.PrettyUtf8)!;
        var breeding = JsonSerializer.Deserialize<BreedingDocument>(await File.ReadAllTextAsync(Path.Combine(outputDir, "breeding.json")), JsonDefaults.PrettyUtf8)!;
        var pairs = new BreedingSolver(pals, breeding.UniqueCombos).GenerateAllPairs();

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

    private static CliApp CreateApp(TextWriter stdOut, TextWriter stdErr) =>
        new(_ => throw new InvalidOperationException("這些測試不掛載 pak。"), stdOut, stdErr);
}
