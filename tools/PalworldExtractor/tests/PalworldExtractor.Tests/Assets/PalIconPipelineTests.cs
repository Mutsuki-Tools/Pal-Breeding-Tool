using System.Text.Json;
using PalworldExtractor.Cli.Assets;
using PalworldExtractor.Cli.Extract;
using PalworldExtractor.Cli.Probe;
using PalworldExtractor.Cli.Validation;
using PalworldExtractor.Tests.Extract;
using SkiaSharp;

namespace PalworldExtractor.Tests.Assets;

public sealed class PalIconPipelineTests : IDisposable
{
    private readonly string _tempRoot;

    public PalIconPipelineTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"pal-icon-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempRoot);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    [Theory]
    [InlineData("GPL-3.0")]
    [InlineData("AGPL-3.0")]
    [InlineData("CC-BY-NC-4.0")]
    [InlineData("Proprietary")]
    [InlineData("")]
    public async Task ProcessAsync_RejectsNonCompliantAdr0001LicensesBeforeFetching(string badLicense)
    {
        var dataset = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract("25247047");
        var fetched = false;
        var provider = new StubIconProvider(
            providerId: "bad",
            sourceName: "NonCompliantSource",
            licenseId: badLicense,
            onFetch: _ =>
            {
                fetched = true;
                return new Dictionary<string, RawPalIconData>();
            });

        var ex = await Assert.ThrowsAsync<InvalidDataException>(() =>
            PalIconProcessor.ProcessAsync(provider, CreateContext(dataset)));

        Assert.Contains("ADR-0001", ex.Message);
        Assert.False(fetched);
    }

    [Fact]
    public async Task ProcessAsync_ConvertsPngAndRawRgbaToLightweightWebpAndRespectsMaxSizeWithoutUpscaling()
    {
        var dataset = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract("25247047");
        var png256 = CreateTestPng(256, 256, SKColors.CornflowerBlue);
        var png100 = CreateTestPng(100, 100, SKColors.Coral);
        var rawRgba64 = CreateTestRgba32(64, 64, 40, 180, 90, 255);

        var provider = new StubIconProvider(
            providerId: "test",
            sourceName: "Test MIT Icons",
            licenseId: "MIT",
            onFetch: ctx =>
            {
                var result = new Dictionary<string, RawPalIconData>(StringComparer.Ordinal);
                var idx = 0;
                foreach (var pal in ctx.Pals)
                {
                    result[pal.Id] = (idx % 3) switch
                    {
                        0 => new RawPalIconData(pal.Id, png256),
                        1 => new RawPalIconData(pal.Id, png100),
                        _ => new RawPalIconData(pal.Id, rawRgba64, Width: 64, Height: 64, IsRawRgba32: true),
                    };
                    idx++;
                }

                return result;
            });

        var bundle = await PalIconProcessor.ProcessAsync(provider, CreateContext(dataset), maxSize: 128);

        Assert.Equal("webp", bundle.Format);
        Assert.Equal(dataset.Pals.Count, bundle.Icons.Count);

        var first = bundle.Icons[dataset.Pals[0].Id];
        Assert.Equal(128, first.Width);
        Assert.Equal(128, first.Height);
        Assert.True(PalIconProcessor.IsValidWebp(first.WebpBytes));

        var second = bundle.Icons[dataset.Pals[1].Id];
        Assert.Equal(100, second.Width);
        Assert.Equal(100, second.Height);
        Assert.True(PalIconProcessor.IsValidWebp(second.WebpBytes));

        var third = bundle.Icons[dataset.Pals[2].Id];
        Assert.Equal(64, third.Width);
        Assert.Equal(64, third.Height);
        Assert.True(PalIconProcessor.IsValidWebp(third.WebpBytes));
    }

    [Fact]
    public async Task PalCalcIconSourceProvider_DeduplicatesSharedEnglishNamesAndUsesDiskCache()
    {
        var dataset = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract("25247047");
        // Add a second pal sharing the English name "Lamball" (simulating Gumoss / PlantSlime_Flower)
        var sheep = dataset.Pals.Single(p => p.Id == "SheepBall");
        var variantSheep = sheep with { Id = "SheepBall_Flower" };
        var palsWithDupEn = new List<PalRecord>(dataset.Pals) { variantSheep };
        var enDoc = dataset.Localizations["en"];
        var enPals = new Dictionary<string, LocalizedNameDesc>(enDoc.Pals, StringComparer.Ordinal)
        {
            ["SheepBall_Flower"] = enDoc.Pals["SheepBall"],
        };
        var locs = new Dictionary<string, LocalizationLocaleDocument>(dataset.Localizations, StringComparer.Ordinal)
        {
            ["en"] = enDoc with { Pals = enPals },
        };

        var png = CreateTestPng(100, 100, SKColors.MediumSeaGreen);
        var fetchUrls = new List<string>();
        var fetcher = new CountingFakeFetcher(url =>
        {
            lock (fetchUrls)
            {
                fetchUrls.Add(url);
            }

            return png;
        });

        var cacheDir = Path.Combine(_tempRoot, "icon-cache");
        var provider = new PalCalcIconSourceProvider(fetcher, cacheDir);
        var context = new PalIconLookupContext(palsWithDupEn, locs, new Dictionary<string, string>(StringComparer.Ordinal));

        var firstIcons = await provider.FetchIconsAsync(context);
        Assert.Equal(palsWithDupEn.Count, firstIcons.Count);
        Assert.True(firstIcons.ContainsKey("SheepBall"));
        Assert.True(firstIcons.ContainsKey("SheepBall_Flower"));
        // Deduplicated: 9 pals but 8 unique English names => only 8 HTTP fetches
        Assert.Equal(dataset.Pals.Count, fetchUrls.Count);

        // Second fetch without refresh uses disk cache => 0 additional HTTP fetches
        var secondIcons = await provider.FetchIconsAsync(context);
        Assert.Equal(palsWithDupEn.Count, secondIcons.Count);
        Assert.Equal(dataset.Pals.Count, fetchUrls.Count);
    }

    [Fact]
    public async Task LocalClientPalIconSourceProvider_DecodesUeTextureUsingOfficialIconTable()
    {
        var dataset = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract("25247047");
        // BGRA8 4x4 texture bytes
        var bgraBytes = new byte[4 * 4 * 4];
        for (var i = 0; i < bgraBytes.Length; i += 4)
        {
            bgraBytes[i] = 200;     // B
            bgraBytes[i + 1] = 100; // G
            bgraBytes[i + 2] = 50;  // R
            bgraBytes[i + 3] = 255; // A
        }

        var officialPaths = dataset.Pals.ToDictionary(
            p => p.Id,
            p => $"/Game/Pal/Texture/PalIcon/Normal/T_{p.Id}_icon_normal.T_{p.Id}_icon_normal",
            StringComparer.Ordinal);

        var requestedPaths = new List<string>();
        using var clientReader = new TextureStubArchiveReader(path =>
        {
            requestedPaths.Add(path);
            return new TextureDataReadResult(true, 4, 4, "PF_B8G8R8A8", bgraBytes, null);
        });

        var provider = new LocalClientPalIconSourceProvider(clientReader);
        var context = new PalIconLookupContext(dataset.Pals, dataset.Localizations, officialPaths);
        var bundle = await PalIconProcessor.ProcessAsync(provider, context, maxSize: 128);

        Assert.Equal("Official-Local-Client", bundle.LicenseId);
        Assert.Equal(dataset.Pals.Count, bundle.Icons.Count);
        Assert.Contains("Pal/Content/Pal/Texture/PalIcon/Normal/T_Anubis_icon_normal.uasset", requestedPaths);
        Assert.All(bundle.Icons.Values, icon => Assert.True(PalIconProcessor.IsValidWebp(icon.WebpBytes)));
    }

    [Fact]
    public async Task DirectoryPalIconSourceProvider_MatchesByPalIdAndEnglishName()
    {
        var dataset = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract("25247047");
        var iconDir = Path.Combine(_tempRoot, "manual-icons");
        Directory.CreateDirectory(iconDir);
        var png = CreateTestPng(100, 100, SKColors.Gold);

        foreach (var pal in dataset.Pals)
        {
            var fileName = pal.Id == "Anubis"
                ? "Anubis.png"
                : $"{dataset.Localizations["en"].Pals[pal.Id].Name}.png";
            await File.WriteAllBytesAsync(Path.Combine(iconDir, fileName), png);
        }

        var provider = new DirectoryPalIconSourceProvider(iconDir);
        var bundle = await PalIconProcessor.ProcessAsync(provider, CreateContext(dataset));

        Assert.Equal(dataset.Pals.Count, bundle.Icons.Count);
        Assert.All(bundle.Icons.Values, icon => Assert.True(PalIconProcessor.IsValidWebp(icon.WebpBytes)));
    }

    [Fact]
    public async Task AtomicDatasetPublisher_PublishesIconsAtomicallyAuditsCoverageAndPreservesExistingOnFailure()
    {
        var dataset = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract("100");
        var outputDir = Path.Combine(_tempRoot, "published");
        var publisher = new AtomicDatasetPublisher();

        var fullBundle = await BuildValidBundleAsync(dataset, SKColors.DodgerBlue);
        var firstPublish = publisher.Publish(dataset, outputDir, allowRegression: false, iconAssets: fullBundle);

        Assert.True(firstPublish.Succeeded, string.Join("; ", firstPublish.Errors));
        Assert.NotNull(firstPublish.Manifest?.Assets?.PalIcons);
        Assert.Equal(dataset.Pals.Count, firstPublish.Manifest!.Assets!.PalIcons!.Count);
        Assert.Equal(100.0, firstPublish.Manifest.Assets.PalIcons.CoveragePercent);
        Assert.Equal(dataset.Pals.Count, firstPublish.Manifest.Counts["palIcons"]);

        foreach (var pal in dataset.Pals)
        {
            var iconPath = Path.Combine(outputDir, "assets", "pals", $"{pal.Id}.webp");
            Assert.True(File.Exists(iconPath), $"Missing published icon: {iconPath}");
            Assert.True(PalIconProcessor.IsValidWebp(await File.ReadAllBytesAsync(iconPath)));
        }

        var originalManifest = await File.ReadAllTextAsync(Path.Combine(outputDir, "manifest.json"));
        var originalAnubisIcon = await File.ReadAllBytesAsync(Path.Combine(outputDir, "assets", "pals", "Anubis.webp"));

        // Incomplete icon bundle (missing Anubis) must fail validation gate and leave published JSON + icons untouched
        var incompleteBundle = fullBundle with
        {
            Icons = fullBundle.Icons
                .Where(kv => kv.Key != "Anubis")
                .ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.Ordinal),
        };

        var failed = publisher.Publish(dataset with { BuildId = "101" }, outputDir, allowRegression: false, iconAssets: incompleteBundle);
        Assert.False(failed.Succeeded);
        Assert.Contains(failed.Errors, e => e.Contains("Anubis") && e.Contains("頭像"));
        Assert.Equal(originalManifest, await File.ReadAllTextAsync(Path.Combine(outputDir, "manifest.json")));
        Assert.Equal(originalAnubisIcon, await File.ReadAllBytesAsync(Path.Combine(outputDir, "assets", "pals", "Anubis.webp")));

        // Corrupted WebP payload must also fail validation gate
        var corruptedBundle = fullBundle with
        {
            Icons = new Dictionary<string, ProcessedPalIcon>(fullBundle.Icons, StringComparer.Ordinal)
            {
                ["Anubis"] = fullBundle.Icons["Anubis"] with { WebpBytes = [1, 2, 3, 4] },
            },
        };
        var failedCorrupt = publisher.Publish(dataset with { BuildId = "102" }, outputDir, allowRegression: false, iconAssets: corruptedBundle);
        Assert.False(failedCorrupt.Succeeded);
        Assert.Contains(failedCorrupt.Errors, e => e.Contains("Anubis") && e.Contains("WebP"));
        Assert.Equal(originalAnubisIcon, await File.ReadAllBytesAsync(Path.Combine(outputDir, "assets", "pals", "Anubis.webp")));
    }

    [Fact]
    public void UeTextureDecoder_DecodesBc7AndDxt5BlocksToRgba32AndRejectsUnknownFormat()
    {
        // Minimal valid 4x4 BC3/DXT5 (16 bytes) and BC7 (16 bytes) single-block payloads
        var block16 = new byte[16];
        var dxt5Rgba = UeTextureDecoder.DecodeToRgba32(block16, 4, 4, "PF_DXT5");
        var bc7Rgba = UeTextureDecoder.DecodeToRgba32(block16, 4, 4, "PF_BC7");

        Assert.Equal(4 * 4 * 4, dxt5Rgba.Length);
        Assert.Equal(4 * 4 * 4, bc7Rgba.Length);

        Assert.Throws<InvalidDataException>(() => UeTextureDecoder.DecodeToRgba32(block16, 4, 4, "PF_Unknown"));
    }

    [Fact]
    public async Task AtomicDatasetPublisher_RemovesStaleIconsWhenRegressionAllowed()
    {
        var initial = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract("100");
        var outputDir = Path.Combine(_tempRoot, "published-stale");
        var publisher = new AtomicDatasetPublisher();

        var initialIcons = await BuildValidBundleAsync(initial, SKColors.Teal);
        Assert.True(publisher.Publish(initial, outputDir, allowRegression: false, iconAssets: initialIcons).Succeeded);
        Assert.True(File.Exists(Path.Combine(outputDir, "assets", "pals", "SheepBall.webp")));

        var removed = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "SheepBall", "Alpaca" };
        var shrunk = initial with
        {
            BuildId = "101",
            Pals = initial.Pals.Where(p => !removed.Contains(p.Id)).ToList(),
            ActiveSkills = initial.ActiveSkills with
            {
                Skills = initial.ActiveSkills.Skills
                    .Select(s => s with { LearnedByPalIds = s.LearnedByPalIds.Where(id => !removed.Contains(id)).ToList() })
                    .ToList(),
                PalLearnsets = initial.ActiveSkills.PalLearnsets
                    .Where(kv => !removed.Contains(kv.Key))
                    .ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.Ordinal),
            },
            PartnerSkills = initial.PartnerSkills.Where(ps => !removed.Contains(ps.PalId)).ToList(),
        };
        var shrunkIcons = await BuildValidBundleAsync(shrunk, SKColors.Teal);

        // Blocked by default due to pals & palIcons regression
        var blocked = publisher.Publish(shrunk, outputDir, allowRegression: false, iconAssets: shrunkIcons);
        Assert.False(blocked.Succeeded);
        Assert.Contains(blocked.Errors, e => e.Contains("palIcons"));
        Assert.True(File.Exists(Path.Combine(outputDir, "assets", "pals", "SheepBall.webp")));

        // Allowed with allowRegression: true -> stale SheepBall.webp removed
        var allowed = publisher.Publish(shrunk, outputDir, allowRegression: true, iconAssets: shrunkIcons);
        Assert.True(allowed.Succeeded, string.Join("; ", allowed.Errors));
        Assert.False(File.Exists(Path.Combine(outputDir, "assets", "pals", "SheepBall.webp")));
        Assert.True(File.Exists(Path.Combine(outputDir, "assets", "pals", "Anubis.webp")));
    }

    internal static async Task<PalIconAssetBundle> BuildValidBundleAsync(ExtractedCoreDataset dataset, SKColor color)
    {
        var png = CreateTestPng(100, 100, color);
        var provider = new StubIconProvider(
            providerId: "palcalc",
            sourceName: "tylercamp/palcalc (PalCalc.UI/Resources/Pals)",
            licenseId: "MIT",
            onFetch: ctx => ctx.Pals.ToDictionary(
                p => p.Id,
                p => new RawPalIconData(p.Id, png),
                StringComparer.Ordinal));

        return await PalIconProcessor.ProcessAsync(provider, CreateContext(dataset));
    }

    internal static byte[] CreateTestPng(int width, int height, SKColor color)
    {
        using var bitmap = new SKBitmap(width, height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(color);
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private static byte[] CreateTestRgba32(int width, int height, byte r, byte g, byte b, byte a)
    {
        var bytes = new byte[width * height * 4];
        for (var i = 0; i < bytes.Length; i += 4)
        {
            bytes[i] = r;
            bytes[i + 1] = g;
            bytes[i + 2] = b;
            bytes[i + 3] = a;
        }

        return bytes;
    }

    private static PalIconLookupContext CreateContext(ExtractedCoreDataset dataset) =>
        new(
            dataset.Pals,
            dataset.Localizations,
            dataset.PalIconAssetPaths ?? new Dictionary<string, string>(StringComparer.Ordinal));

    private sealed class StubIconProvider(
        string providerId,
        string sourceName,
        string licenseId,
        Func<PalIconLookupContext, IReadOnlyDictionary<string, RawPalIconData>> onFetch) : IPalIconSourceProvider
    {
        public string ProviderId => providerId;
        public string SourceName => sourceName;
        public string LicenseId => licenseId;

        public Task<IReadOnlyDictionary<string, RawPalIconData>> FetchIconsAsync(
            PalIconLookupContext context,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(onFetch(context));
    }

    private sealed class CountingFakeFetcher(Func<string, byte[]?> handler) : IHttpAssetFetcher
    {
        public Task<byte[]?> FetchBytesAsync(string url, CancellationToken cancellationToken = default) =>
            Task.FromResult(handler(url));
    }

    private sealed class TextureStubArchiveReader(Func<string, TextureDataReadResult> onReadTexture) : IAssetArchiveReader
    {
        public bool UsedUsmap => false;
        public string? UsmapPath => null;
        public IReadOnlyCollection<string> ListMountedFiles() => [];
        public TableReadResult ReadDataTable(string virtualPath) => TableReadResult.Fail("stub");
        public AssetExportsReadResult ReadAssetExports(string virtualPath) => AssetExportsReadResult.Fail("stub");
        public string? ReadTextFile(string virtualPath) => null;
        public TextureProbeInfo InspectTexture(string virtualPath) => new(false, 0, 0, null, 0, false, "stub");
        public TextureDataReadResult ReadTexture(string virtualPath) => onReadTexture(virtualPath);
        public LocresProbeInfo InspectLocres(string virtualPath) => new(false, 0, 0, [], "stub");
        public void Dispose() { }
    }
}
