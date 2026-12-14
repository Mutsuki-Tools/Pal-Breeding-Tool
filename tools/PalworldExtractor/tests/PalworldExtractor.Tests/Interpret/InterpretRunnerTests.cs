using System.Text.Json;
using PalworldExtractor.Cli.Assets;
using PalworldExtractor.Cli.Common;
using PalworldExtractor.Cli.Extract;
using PalworldExtractor.Cli.Interpret;
using PalworldExtractor.Cli.Probe;
using PalworldExtractor.Cli.Unpack;
using PalworldExtractor.Cli.Validation;
using PalworldExtractor.Tests.Extract;
using SkiaSharp;

namespace PalworldExtractor.Tests.Interpret;

/// <summary>
/// 資料解讀指令（工單 03）：只讀 .cache/，產出完整 data/palworld/；
/// 來源記錄第一手版本（遊戲版本＋輸入檔 SHA-256），閘門沒過就不動既有資料。
/// </summary>
public sealed class InterpretRunnerTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"pal-interpret-{Guid.NewGuid():N}");
    private readonly StringWriter _out = new();
    private readonly StringWriter _err = new();

    public InterpretRunnerTests()
    {
        Directory.CreateDirectory(Path.Combine(_root, ".cache", "server-pak"));
        Directory.CreateDirectory(Path.Combine(_root, ".cache", "client-pak", "textures"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public void Run_PublishesTheDatasetWithIconsAndRecordsTheFirstHandSource()
    {
        WriteUnpackManifest(gameVersion: "1.0.5.102999");

        var exitCode = CreateRunner().Run(Options());

        Assert.Equal(0, exitCode);
        var output = Path.Combine(_root, "data", "palworld");
        var manifest = JsonSerializer.Deserialize<ManifestDocument>(File.ReadAllText(Path.Combine(output, "manifest.json")), JsonDefaults.PrettyUtf8)!;
        Assert.Equal("2.0.0", manifest.SchemaVersion);
        Assert.DoesNotContain("buildId", File.ReadAllText(Path.Combine(output, "manifest.json")));
        Assert.Equal("1.0.5.102999", manifest.GameVersion);
        Assert.Equal(CoreSchemaConstants.FirstHandSource, manifest.Source);
        Assert.Equal("1.0.5.102999", manifest.FirstHand!.GameVersion);
        Assert.Equal("aa11", manifest.FirstHand.Inputs["palServerPak"].Sha256);
        Assert.Equal(4, manifest.FirstHand.Inputs.Count);
        Assert.Equal(2, manifest.FirstHand.CacheFilesRead); // 夾具：一個資料表＋一張貼圖
        Assert.Equal(64, manifest.FirstHand.CacheFilesSha256.Length);
        Assert.True(File.Exists(Path.Combine(output, "assets", "ui", "lucky.webp")));
        Assert.True(File.Exists(Path.Combine(output, "l10n", "zh-Hant.json")));
        Assert.Contains("assets/elements", _out.ToString());
    }

    [Fact]
    public void Run_WithoutUnpackManifest_FailsWithoutWritingAnything()
    {
        var exitCode = CreateRunner().Run(Options());

        Assert.Equal(1, exitCode);
        Assert.Contains("unpack", _err.ToString());
        Assert.False(Directory.Exists(Path.Combine(_root, "data")));
    }

    [Fact]
    public void Run_WhenCachedGameVersionDiffersFromTheUnpackedTables_Fails()
    {
        WriteUnpackManifest(gameVersion: "1.0.6.0");

        var exitCode = CreateRunner().Run(Options());

        Assert.Equal(1, exitCode);
        Assert.Contains("1.0.6.0", _err.ToString());
        Assert.False(Directory.Exists(Path.Combine(_root, "data")));
    }

    [Fact]
    public void Run_WhenTheGateFails_LeavesExistingDataUntouched()
    {
        WriteUnpackManifest(gameVersion: "1.0.5.102999");
        Assert.Equal(0, CreateRunner().Run(Options()));
        var output = Path.Combine(_root, "data", "palworld");
        var before = Directory.EnumerateFiles(output, "*", SearchOption.AllDirectories)
            .ToDictionary(p => p, File.ReadAllBytes);

        var exitCode = CreateRunner(missingTexture: "T_icon_pal_rare").Run(Options());

        Assert.Equal(1, exitCode);
        Assert.Contains("lucky", _err.ToString());
        var after = Directory.EnumerateFiles(output, "*", SearchOption.AllDirectories).ToList();
        Assert.Equal(before.Keys.Order(), after.Order());
        Assert.All(after, p => Assert.Equal(before[p], File.ReadAllBytes(p)));
    }

    private InterpretOptions Options() => new(
        CacheDirectory: Path.Combine(_root, ".cache"),
        OutputDirectory: Path.Combine(_root, "data", "palworld"),
        AllowRegression: false);

    private InterpretRunner CreateRunner(string? missingTexture = null) => new(
        serverPakDirectory => new LoggedReader(WithIconTables(CoreDataExtractorTests.CreateFixtureReader())),
        texturesDirectory => new FakeTextures(missingTexture),
        _out,
        _err);

    private void WriteUnpackManifest(string gameVersion)
    {
        InputRecord Input(string sha) => new("/game/file", 1, "2026-01-01T00:00:00Z", gameVersion, sha, null);
        var manifest = new UnpackManifest(
            UnpackManifest.CurrentSchemaVersion,
            "2026-12-14T00:00:00Z",
            gameVersion,
            new Dictionary<string, GamePathRecord>(),
            new Dictionary<string, InputRecord>
            {
                ["palworldPak"] = Input("cc33"),
                ["palworldExecutable"] = Input("dd44"),
                ["palServerPak"] = Input("aa11"),
                ["palServerExecutable"] = Input("bb22"),
            },
            "unpack-list.json",
            "ee55",
            new Dictionary<string, string?>(),
            new Dictionary<string, StepRecord>());
        manifest.Write(Path.Combine(_root, ".cache", UnpackManifest.FileName));
    }

    private static IAssetArchiveReader WithIconTables(CoreDataExtractorTests.InMemoryArchiveReader fixture)
    {
        var dataset = new CoreDataExtractor(fixture).Extract();
        var palRows = dataset.Pals.ToDictionary(
            p => p.Id,
            p => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?> { ["Icon"] = $"/Game/Pal/Texture/PalIcon/Normal/T_{p.Id}_icon_normal.T_{p.Id}_icon_normal" });
        return new OverlayReader(fixture, new Dictionary<string, TableReadResult>(StringComparer.OrdinalIgnoreCase)
        {
            [GameIconCatalog.PalIconTablePath] = TableReadResult.Ok(palRows),
            [GameIconCatalog.ItemIconTablePath] = TableReadResult.Ok(new Dictionary<string, IReadOnlyDictionary<string, object?>>()),
        });
    }

    private sealed class OverlayReader(IAssetArchiveReader inner, IReadOnlyDictionary<string, TableReadResult> extra) : IAssetArchiveReader
    {
        public bool UsedUsmap => inner.UsedUsmap;
        public string? UsmapPath => inner.UsmapPath;
        public IReadOnlyCollection<string> ListMountedFiles() => inner.ListMountedFiles().Concat(extra.Keys).ToList();
        public TableReadResult ReadDataTable(string virtualPath) => extra.TryGetValue(virtualPath, out var t) ? t : inner.ReadDataTable(virtualPath);
        public AssetExportsReadResult ReadAssetExports(string virtualPath) => inner.ReadAssetExports(virtualPath);
        public string? ReadTextFile(string virtualPath) => inner.ReadTextFile(virtualPath);
        public TextureProbeInfo InspectTexture(string virtualPath) => inner.InspectTexture(virtualPath);
        public LocresProbeInfo InspectLocres(string virtualPath) => inner.InspectLocres(virtualPath);
        public void Dispose() => inner.Dispose();
    }

    /// <summary>夾具讀取器加上一筆第一手檔案存取紀錄，模擬 CachedPakJsonReader。</summary>
    private sealed class LoggedReader(IAssetArchiveReader inner) : IAssetArchiveReader, IFirstHandFileLog
    {
        public IEnumerable<FirstHandFileRecord> FirstHandFiles => [new("server-pak/Pal/Content/DT.json", new string('a', 64))];
        public bool UsedUsmap => inner.UsedUsmap;
        public string? UsmapPath => inner.UsmapPath;
        public IReadOnlyCollection<string> ListMountedFiles() => inner.ListMountedFiles();
        public TableReadResult ReadDataTable(string virtualPath) => inner.ReadDataTable(virtualPath);
        public AssetExportsReadResult ReadAssetExports(string virtualPath) => inner.ReadAssetExports(virtualPath);
        public string? ReadTextFile(string virtualPath) => inner.ReadTextFile(virtualPath);
        public TextureProbeInfo InspectTexture(string virtualPath) => inner.InspectTexture(virtualPath);
        public LocresProbeInfo InspectLocres(string virtualPath) => inner.InspectLocres(virtualPath);
        public void Dispose() => inner.Dispose();
    }

    private sealed class FakeTextures(string? missing) : ITextureSource, IFirstHandFileLog
    {
        private static readonly byte[] Png = CreatePng();

        public IEnumerable<FirstHandFileRecord> FirstHandFiles => [new("client-pak/textures/T.png", new string('b', 64))];

        public byte[]? TryReadPng(string texturePath) =>
            missing is not null && texturePath.EndsWith(missing, StringComparison.Ordinal) ? null : Png;

        private static byte[] CreatePng()
        {
            using var bitmap = new SKBitmap(64, 64);
            bitmap.Erase(SKColors.Teal);
            using var image = SKImage.FromBitmap(bitmap);
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            return data.ToArray();
        }
    }
}
