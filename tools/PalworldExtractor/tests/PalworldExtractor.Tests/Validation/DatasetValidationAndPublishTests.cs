using System.Text.Json;
using PalworldExtractor.Cli.Extract;
using PalworldExtractor.Cli.Validation;
using PalworldExtractor.Tests.Extract;

namespace PalworldExtractor.Tests.Validation;

public sealed class DatasetValidationAndPublishTests : IDisposable
{
    private readonly string _tempRoot;

    public DatasetValidationAndPublishTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"pal-publish-tests-{Guid.NewGuid():N}");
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
    public void Publish_ValidDataset_WritesManifestPalsAndBreedingWithStableKeysAndHashes()
    {
        var dataset = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract("25247047");
        var outputDir = Path.Combine(_tempRoot, "published");

        var result = new AtomicDatasetPublisher().Publish(dataset, outputDir, allowRegression: false);

        Assert.True(result.Succeeded, string.Join("; ", result.Errors));
        Assert.NotNull(result.Manifest);
        Assert.True(File.Exists(Path.Combine(outputDir, "manifest.json")));
        Assert.True(File.Exists(Path.Combine(outputDir, "pals.json")));
        Assert.True(File.Exists(Path.Combine(outputDir, "breeding.json")));

        var manifestRaw = File.ReadAllText(Path.Combine(outputDir, "manifest.json"));
        var palsRaw = File.ReadAllText(Path.Combine(outputDir, "pals.json"));
        var breedingRaw = File.ReadAllText(Path.Combine(outputDir, "breeding.json"));

        // Ensure pure LF line endings across all platforms for clean Git diffs and identical SHA-256 hashes
        Assert.DoesNotContain("\r\n", manifestRaw);
        Assert.DoesNotContain("\r\n", palsRaw);
        Assert.DoesNotContain("\r\n", breedingRaw);

        using var manifestDoc = JsonDocument.Parse(manifestRaw);
        Assert.Equal("25247047", manifestDoc.RootElement.GetProperty("buildId").GetString());
        Assert.Equal("1.0.5.102999", manifestDoc.RootElement.GetProperty("gameVersion").GetString());
        Assert.Equal(8, manifestDoc.RootElement.GetProperty("counts").GetProperty("pals").GetInt32());
        Assert.Equal(3, manifestDoc.RootElement.GetProperty("counts").GetProperty("uniqueCombos").GetInt32());
        Assert.Equal(5, manifestDoc.RootElement.GetProperty("counts").GetProperty("cakes").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(manifestDoc.RootElement.GetProperty("modules").GetProperty("pals").GetProperty("sha256").GetString()));
    }

    [Fact]
    public void Validate_DetectsMissingRequiredFieldsDuplicatePrimaryKeysAndBrokenReferences()
    {
        var valid = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract("25247047");

        // Introduce duplicate PK, invalid element, broken combo reference, missing Cake05
        var badPal = valid.Pals[0] with { Elements = [], FoodAmount = 0 };
        var brokenDataset = valid with
        {
            Pals = [badPal, valid.Pals[0], .. valid.Pals.Skip(1)],
            Breeding = valid.Breeding with
            {
                Cakes = valid.Breeding.Cakes.Where(c => c.Id != "Cake05").ToList(),
                UniqueCombos = [.. valid.Breeding.UniqueCombos, new UniqueBreedingCombo("MissingParent", "SheepBall", "any", "any", "Anubis")],
            },
        };

        var report = DatasetValidator.Validate(brokenDataset, previousManifest: null, allowRegression: false);

        Assert.False(report.IsValid);
        Assert.Contains(report.Errors, e => e.Contains("重複主鍵") || e.Contains("duplicate", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(report.Errors, e => e.Contains("Elements") || e.Contains("屬性"));
        Assert.Contains(report.Errors, e => e.Contains("Cake05"));
        Assert.Contains(report.Errors, e => e.Contains("MissingParent"));
    }

    [Fact]
    public void Publish_WhenValidationFails_PreservesExistingPublishedFilesUntouched()
    {
        var initial = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract("100");
        var outputDir = Path.Combine(_tempRoot, "published");
        var publisher = new AtomicDatasetPublisher();

        var first = publisher.Publish(initial, outputDir, allowRegression: false);
        Assert.True(first.Succeeded);

        var originalManifestText = File.ReadAllText(Path.Combine(outputDir, "manifest.json"));
        var originalPalsText = File.ReadAllText(Path.Combine(outputDir, "pals.json"));

        // Attempt to publish a broken dataset with duplicate PK
        var broken = initial with
        {
            BuildId = "101",
            Pals = [initial.Pals[0], .. initial.Pals],
        };
        var second = publisher.Publish(broken, outputDir, allowRegression: false);

        Assert.False(second.Succeeded);
        Assert.Equal(originalManifestText, File.ReadAllText(Path.Combine(outputDir, "manifest.json")));
        Assert.Equal(originalPalsText, File.ReadAllText(Path.Combine(outputDir, "pals.json")));
        Assert.Empty(Directory.GetDirectories(_tempRoot, "*.staging-*"));
    }

    [Fact]
    public void Publish_WhenCountsDropRelativeToPreviousManifest_BlocksByDefaultAndSucceedsWithAllowRegression()
    {
        var initial = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract("100");
        var outputDir = Path.Combine(_tempRoot, "published");
        var publisher = new AtomicDatasetPublisher();

        Assert.True(publisher.Publish(initial, outputDir, allowRegression: false).Succeeded);
        var originalManifestText = File.ReadAllText(Path.Combine(outputDir, "manifest.json"));

        // Shrink pals from 8 to 6 (keeping all uniqueCombo parents/children valid by removing SheepBall and Alpaca)
        var shrunk = initial with
        {
            BuildId = "101",
            Pals = initial.Pals.Where(p => p.Id is not ("SheepBall" or "Alpaca")).ToList(),
        };

        // Blocked by default
        var blocked = publisher.Publish(shrunk, outputDir, allowRegression: false);
        Assert.False(blocked.Succeeded);
        Assert.Contains(blocked.Errors, e => e.Contains("pals") && e.Contains("8") && e.Contains("6"));
        Assert.Equal(originalManifestText, File.ReadAllText(Path.Combine(outputDir, "manifest.json")));

        // Allowed when explicit flag is passed
        var allowed = publisher.Publish(shrunk, outputDir, allowRegression: true);
        Assert.True(allowed.Succeeded, string.Join("; ", allowed.Errors));
        Assert.Equal("101", allowed.Manifest!.BuildId);
        Assert.Equal(6, allowed.Manifest.Counts["pals"]);
    }
}
