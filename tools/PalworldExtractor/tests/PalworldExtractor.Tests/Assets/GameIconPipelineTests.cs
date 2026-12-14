using PalworldExtractor.Cli.Assets;
using PalworldExtractor.Cli.Extract;
using PalworldExtractor.Cli.Probe;
using PalworldExtractor.Cli.Validation;
using PalworldExtractor.Tests.Extract;
using SkiaSharp;

namespace PalworldExtractor.Tests.Assets;

/// <summary>
/// 圖示管線（工單 03 分流定案）：五類圖示一律取自 .cache/ 的遊戲貼圖，覆蓋率 100%，
/// 唯一例外是花冠葉泥泥暫用葉泥泥頭像，且只能經由明確的例外清單。
/// </summary>
public sealed class GameIconPipelineTests : IDisposable
{
    private const string PalIconTable = "Pal/Content/Pal/DataTable/Character/DT_PalCharacterIconDataTable.uasset";
    private const string ItemIconTable = "Pal/Content/Pal/DataTable/Item/DT_ItemIconDataTable.uasset";

    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), $"pal-icons-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    [Fact]
    public void Build_ResolvesEveryCategoryFromGameTexturesAndRecordsTheSourceTexture()
    {
        var dataset = FixtureDatasetWithItemIcons();
        var textures = new FakeTextureSource();

        var icons = GameIconPipeline.Build(dataset, IconTables(dataset), textures);

        Assert.Empty(icons.ResolveErrors);
        Assert.Equal(dataset.Pals.Select(p => p.Id).Order(StringComparer.Ordinal), icons.Icons["pals"].Keys.Order(StringComparer.Ordinal));
        // 帕魯圖示表的列鍵與帕魯 ID 大小寫不同時仍要對上
        Assert.Equal("/Game/Pal/Texture/PalIcon/Normal/T_Alpaca_icon_normal", icons.Icons["pals"]["Alpaca"].SourceTexture);
        // 道具以不重複的 iconName 為鍵
        Assert.Equal(["PalEgg_Fire_01", "Stone"], icons.Icons["items"].Keys.Order(StringComparer.Ordinal));
        Assert.Equal("/Game/Others/InventoryItemIcon/Texture/T_itemicon_Material_Stone", icons.Icons["items"]["Stone"].SourceTexture);
        // 屬性圖示編號不照 EPalElementType 的順序（實機核對）
        Assert.Equal("/Game/Pal/Texture/UI/Main_Menu/T_Icon_element_03", icons.Icons["elements"]["Electricity"].SourceTexture);
        Assert.Equal("/Game/Pal/Texture/UI/Main_Menu/T_Icon_element_04", icons.Icons["elements"]["Leaf"].SourceTexture);
        Assert.Equal(9, icons.Icons["elements"].Count);
        Assert.Equal("/Game/Pal/Texture/UI/InGame/T_icon_palwork_08", icons.Icons["work"]["ProductMedicine"].SourceTexture);
        Assert.Equal(12, icons.Icons["work"].Count);
        Assert.Equal(
            ["alpha", "breeding_farm", "gender_female", "gender_male", "lucky", "mutation", "nocturnal"],
            icons.Icons["ui"].Keys.Order(StringComparer.Ordinal));

        var portrait = icons.Icons["pals"]["Anubis"];
        Assert.True(PalIconProcessor.IsValidWebp(portrait.WebpBytes));
        Assert.Equal(128, portrait.Width); // 256 px 原圖縮到最長邊 128
    }

    [Fact]
    public void Build_PlantSlimeFlowerFallsBackToPlantSlimeOnlyThroughTheExceptionList()
    {
        var dataset = WithExtraPals(FixtureDatasetWithItemIcons(), "PlantSlime", "PlantSlime_Flower", "NoIconPal");
        var tables = IconTables(dataset, omitPalRows: ["PlantSlime_Flower", "NoIconPal"]);

        var icons = GameIconPipeline.Build(dataset, tables, new FakeTextureSource());

        var flower = icons.Icons["pals"]["PlantSlime_Flower"];
        Assert.Equal("PlantSlime", flower.SubstituteOf);
        Assert.Equal(icons.Icons["pals"]["PlantSlime"].SourceTexture, flower.SourceTexture);
        Assert.DoesNotContain("NoIconPal", icons.Icons["pals"].Keys);
        Assert.Contains(icons.ResolveErrors, e => e.Contains("NoIconPal"));

        var report = DatasetValidator.Validate(dataset, previousManifest: null, allowRegression: false, gameIcons: icons);
        Assert.Contains(report.Errors, e => e.Contains("pals") && e.Contains("NoIconPal") && e.Contains("覆蓋率"));
        // 例外清單裡的借用不算錯（其餘錯誤來自臨時加入的帕魯缺少其他資料，與圖示無關）
        Assert.DoesNotContain(report.Errors, e => e.Contains("圖示") && e.Contains("PlantSlime_Flower"));
    }

    [Fact]
    public void Validate_RejectsSubstitutedIconsOutsideTheExceptionList()
    {
        var dataset = FixtureDatasetWithItemIcons();
        var icons = GameIconPipeline.Build(dataset, IconTables(dataset), new FakeTextureSource());
        var forged = icons.Icons["pals"]["Anubis"] with { SubstituteOf = "Alpaca" };
        var tampered = icons with
        {
            Icons = new Dictionary<string, IReadOnlyDictionary<string, GameIcon>>(icons.Icons)
            {
                ["pals"] = new Dictionary<string, GameIcon>(icons.Icons["pals"]) { ["Anubis"] = forged },
            },
        };

        var report = DatasetValidator.Validate(dataset, previousManifest: null, allowRegression: false, gameIcons: tampered);

        Assert.Contains(report.Errors, e => e.Contains("Anubis") && e.Contains("例外清單"));
    }

    [Fact]
    public void Publish_WritesEachCategoryReplacesOldFilesAndRecordsSourcesInManifest()
    {
        var dataset = FixtureDatasetWithItemIcons();
        var icons = GameIconPipeline.Build(dataset, IconTables(dataset), new FakeTextureSource());
        var output = Path.Combine(_tempDir, "palworld");
        Directory.CreateDirectory(Path.Combine(output, "assets", "pals"));
        File.WriteAllBytes(Path.Combine(output, "assets", "pals", "RemovedPal.webp"), [1, 2, 3]);

        var result = new AtomicDatasetPublisher().Publish(dataset, output, gameIcons: icons);

        Assert.True(result.Succeeded, string.Join("\n", result.Errors));
        Assert.False(File.Exists(Path.Combine(output, "assets", "pals", "RemovedPal.webp")));
        Assert.True(File.Exists(Path.Combine(output, "assets", "pals", "Anubis.webp")));
        Assert.True(File.Exists(Path.Combine(output, "assets", "items", "PalEgg_Fire_01.webp")));
        Assert.True(File.Exists(Path.Combine(output, "assets", "elements", "Leaf.webp")));
        Assert.True(File.Exists(Path.Combine(output, "assets", "work", "Watering.webp")));
        Assert.True(File.Exists(Path.Combine(output, "assets", "ui", "breeding_farm.webp")));

        var entry = result.Manifest!.Assets!.Icons!["elements"];
        Assert.Equal("assets/elements", entry.Directory);
        Assert.Equal(9, entry.Count);
        Assert.Equal(9, entry.ExpectedCount);
        Assert.Equal(100.0, entry.CoveragePercent);

        var sources = File.ReadAllText(Path.Combine(output, "assets", "sources.json"));
        Assert.Contains("/Game/Pal/Texture/UI/Main_Menu/T_Icon_element_04", sources);
    }

    [Fact]
    public void Publish_WhenIconCoverageFails_LeavesExistingOutputUntouched()
    {
        var dataset = FixtureDatasetWithItemIcons();
        var output = Path.Combine(_tempDir, "palworld");
        var good = GameIconPipeline.Build(dataset, IconTables(dataset), new FakeTextureSource());
        Assert.True(new AtomicDatasetPublisher().Publish(dataset, output, gameIcons: good).Succeeded);
        var before = SnapshotDirectory(output);

        var broken = GameIconPipeline.Build(dataset, IconTables(dataset), new FakeTextureSource(missing: "T_Icon_element_04"));
        var result = new AtomicDatasetPublisher().Publish(dataset, output, gameIcons: broken);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Errors, e => e.Contains("elements") && e.Contains("Leaf"));
        Assert.Equal(before, SnapshotDirectory(output));
    }

    private static ExtractedCoreDataset FixtureDatasetWithItemIcons()
    {
        var dataset = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract();
        var items = dataset.Items
            .Select((item, index) => item with { IconName = index % 3 == 0 ? "Stone" : index % 3 == 1 ? "PalEgg_Fire_01" : "stone" })
            .ToList();
        return dataset with { Items = items };
    }

    private static ExtractedCoreDataset WithExtraPals(ExtractedCoreDataset dataset, params string[] palIds)
    {
        var template = dataset.Pals[0];
        return dataset with { Pals = dataset.Pals.Concat(palIds.Select(id => template with { Id = id })).ToList() };
    }

    private static IAssetArchiveReader IconTables(ExtractedCoreDataset dataset, string[]? omitPalRows = null)
    {
        static IReadOnlyDictionary<string, object?> Row(string texture) =>
            new Dictionary<string, object?> { ["Icon"] = $"{texture}.{texture[(texture.LastIndexOf('/') + 1)..]}" };

        var palRows = dataset.Pals
            .Where(p => omitPalRows?.Contains(p.Id) != true)
            .ToDictionary(
                p => p.Id == "Alpaca" ? "ALPACA" : p.Id,
                p => Row($"/Game/Pal/Texture/PalIcon/Normal/T_{p.Id}_icon_normal"),
                StringComparer.Ordinal);
        var itemRows = new Dictionary<string, IReadOnlyDictionary<string, object?>>(StringComparer.Ordinal)
        {
            ["Stone"] = Row("/Game/Others/InventoryItemIcon/Texture/T_itemicon_Material_Stone"),
            ["PalEgg_Fire_01"] = Row("/Game/Others/InventoryItemIcon/Texture/T_itemicon_PalEgg_Fire_01"),
        };

        var tables = new Dictionary<string, TableReadResult>(StringComparer.OrdinalIgnoreCase)
        {
            [PalIconTable] = TableReadResult.Ok(palRows),
            [ItemIconTable] = TableReadResult.Ok(itemRows),
        };
        return new CoreDataExtractorTests.InMemoryArchiveReader(tables.Keys.ToList(), tables, new Dictionary<string, AssetExportsReadResult>());
    }

    private static Dictionary<string, string> SnapshotDirectory(string root) =>
        Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .ToDictionary(
                path => Path.GetRelativePath(root, path),
                path => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path))));

    /// <summary>任何貼圖路徑都回傳一張 256×256 的 PNG；可指定一張貼圖不存在。</summary>
    private sealed class FakeTextureSource(string? missing = null) : ITextureSource
    {
        private static readonly byte[] Png = CreatePng();

        public byte[]? TryReadPng(string texturePath) =>
            missing is not null && texturePath.EndsWith(missing, StringComparison.Ordinal) ? null : Png;

        private static byte[] CreatePng()
        {
            using var bitmap = new SKBitmap(256, 256);
            bitmap.Erase(SKColors.Orange);
            using var image = SKImage.FromBitmap(bitmap);
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            return data.ToArray();
        }
    }
}
